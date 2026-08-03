using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Bom;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class BomService : IBomService
{
    private static readonly ProductType[] AllowedParentTypes =
        [ProductType.SemiFinished, ProductType.Finished];

    private static readonly ProductType[] AllowedComponentTypes =
        [ProductType.RawMaterial, ProductType.SemiFinished, ProductType.Consumable];

    private readonly IBomRepository _bomRepository;
    private readonly IProductRepository _productRepository;
    private readonly IOperationRepository _operationRepository;
    private readonly IWorkCenterRepository _workCenterRepository;
    private readonly IUnitOfWork _unitOfWork;

    public BomService(
        IBomRepository bomRepository,
        IProductRepository productRepository,
        IOperationRepository operationRepository,
        IWorkCenterRepository workCenterRepository,
        IUnitOfWork unitOfWork)
    {
        _bomRepository = bomRepository;
        _productRepository = productRepository;
        _operationRepository = operationRepository;
        _workCenterRepository = workCenterRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<BomDto?> GetByProductIdAsync(Guid productId)
    {
        var bom = await _bomRepository.GetByProductIdAsync(productId);
        return bom == null ? null : MapToDto(bom);
    }

    public async Task<BomDto> UpsertAsync(Guid productId, UpsertBomDto dto)
    {
        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
            throw new NotFoundException("Ürün bulunamadı.");

        if (!AllowedParentTypes.Contains(product.ProductType))
            throw new BusinessRuleException("Reçete yalnızca yarı mamül veya mamül için tanımlanabilir.");

        if (dto.Lines == null || dto.Lines.Count == 0)
            throw new BusinessRuleException("Reçete en az bir bileşen içermelidir.");

        var distinctIds = dto.Lines.Select(l => l.ComponentProductId).ToList();
        if (distinctIds.Count != distinctIds.Distinct().Count())
            throw new BusinessRuleException("Aynı bileşen reçetede birden fazla kez yer alamaz.");

        foreach (var line in dto.Lines)
        {
            if (line.ComponentProductId == productId)
                throw new BusinessRuleException("Ürün kendi reçetesinde bileşen olamaz.");

            var component = await _productRepository.GetByIdAsync(line.ComponentProductId);
            if (component == null)
                throw new NotFoundException($"Bileşen ürün bulunamadı: {line.ComponentProductId}");

            if (!AllowedComponentTypes.Contains(component.ProductType))
                throw new BusinessRuleException(
                    $"'{component.Name}' reçetede bileşen olamaz. Yalnızca hammadde, yarı mamül veya sarf kullanılabilir.");

            if (await WouldCreateCycleAsync(productId, line.ComponentProductId))
                throw new BusinessRuleException(
                    $"Döngüsel reçete engellendi: '{component.Name}' zaten bu ürünün üstünde kullanılıyor.");
        }

        var operations = dto.Operations ?? [];
        if (operations.Select(o => o.OperationId).Distinct().Count() != operations.Count)
            throw new BusinessRuleException("Aynı operasyon reçetede birden fazla kez yer alamaz.");

        if (operations.Select(o => o.Sequence).Distinct().Count() != operations.Count)
            throw new BusinessRuleException("Operasyon sıraları benzersiz olmalıdır.");

        var orderedOps = operations.OrderBy(o => o.Sequence).ToList();
        var normalizedOps = new List<(Guid OperationId, int Sequence, int DurationMinutes, Guid? WorkCenterId)>();
        for (var i = 0; i < orderedOps.Count; i++)
        {
            var opDto = orderedOps[i];
            if (opDto.DurationMinutes <= 0)
                throw new BusinessRuleException("Operasyon süresi 0'dan büyük olmalıdır.");

            var operation = await _operationRepository.GetByIdAsync(opDto.OperationId);
            if (operation == null)
                throw new NotFoundException($"Operasyon bulunamadı: {opDto.OperationId}");
            if (!operation.IsActive)
                throw new BusinessRuleException($"'{operation.Name}' operasyonu pasif; reçetede kullanılamaz.");

            if (opDto.WorkCenterId.HasValue)
            {
                var wc = await _workCenterRepository.GetByIdAsync(opDto.WorkCenterId.Value);
                if (wc == null)
                    throw new NotFoundException("İş merkezi bulunamadı.");
                if (!wc.IsActive)
                    throw new BusinessRuleException($"'{wc.Name}' iş merkezi pasif.");
            }

            normalizedOps.Add((opDto.OperationId, i + 1, opDto.DurationMinutes, opDto.WorkCenterId));
        }

        var opIdSet = normalizedOps.Select(o => o.OperationId).ToHashSet();
        foreach (var line in dto.Lines)
        {
            if (line.BackflushOperationId.HasValue && !opIdSet.Contains(line.BackflushOperationId.Value))
                throw new BusinessRuleException("Backflush operasyonu reçetedeki operasyonlardan biri olmalıdır.");
        }

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var existing = await _bomRepository.GetByProductIdAsync(productId);
            if (existing != null)
            {
                _bomRepository.Remove(existing);
                await _unitOfWork.SaveChangesAsync();
            }

            {
                var bom = new Bom
                {
                    ProductId = productId,
                    Lines = dto.Lines.Select(l => new BomLine
                    {
                        ComponentProductId = l.ComponentProductId,
                        Quantity = l.Quantity,
                        BackflushOperationId = l.BackflushOperationId
                    }).ToList(),
                    Operations = normalizedOps.Select(o => new BomOperation
                    {
                        OperationId = o.OperationId,
                        Sequence = o.Sequence,
                        DurationMinutes = o.DurationMinutes,
                        WorkCenterId = o.WorkCenterId
                    }).ToList()
                };
                await _bomRepository.AddAsync(bom);
            }

            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        var saved = await _bomRepository.GetByProductIdAsync(productId)
            ?? throw new NotFoundException("Reçete kaydedilemedi.");
        return MapToDto(saved);
    }

    public async Task DeleteByProductIdAsync(Guid productId)
    {
        var bom = await _bomRepository.GetByProductIdAsync(productId);
        if (bom == null)
            throw new NotFoundException("Reçete bulunamadı.");

        _bomRepository.Remove(bom);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<bool> WouldCreateCycleAsync(Guid parentProductId, Guid componentProductId)
    {
        var visited = new HashSet<Guid>();
        var stack = new Stack<Guid>();
        stack.Push(componentProductId);

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (!visited.Add(current))
                continue;

            var bom = await _bomRepository.GetByProductIdAsync(current);
            if (bom == null)
                continue;

            foreach (var line in bom.Lines)
            {
                if (line.ComponentProductId == parentProductId)
                    return true;
                stack.Push(line.ComponentProductId);
            }
        }

        return false;
    }

    private static BomDto MapToDto(Bom bom)
    {
        var operations = bom.Operations
            .OrderBy(o => o.Sequence)
            .Select(o => new BomOperationDto
            {
                Id = o.Id,
                OperationId = o.OperationId,
                OperationName = o.Operation?.Name ?? "Bilinmiyor",
                WorkCenterId = o.WorkCenterId,
                WorkCenterCode = o.WorkCenter?.Code,
                WorkCenterName = o.WorkCenter?.Name,
                Sequence = o.Sequence,
                DurationMinutes = o.DurationMinutes
            })
            .ToList();

        return new BomDto
        {
            Id = bom.Id,
            ProductId = bom.ProductId,
            ProductName = bom.Product?.Name ?? "Bilinmiyor",
            ProductType = bom.Product?.ProductType ?? ProductType.Finished,
            Lines = bom.Lines.Select(l => new BomLineDto
            {
                Id = l.Id,
                ComponentProductId = l.ComponentProductId,
                ComponentProductName = l.ComponentProduct?.Name ?? "Bilinmiyor",
                ComponentSku = l.ComponentProduct?.Sku ?? "",
                ComponentProductType = l.ComponentProduct?.ProductType ?? ProductType.RawMaterial,
                Quantity = l.Quantity,
                BackflushOperationId = l.BackflushOperationId,
                BackflushOperationName = l.BackflushOperation?.Name
            }).ToList(),
            Operations = operations,
            TotalDurationMinutes = operations.Sum(o => o.DurationMinutes)
        };
    }
}
