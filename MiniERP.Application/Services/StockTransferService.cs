using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.StockTransfer;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class StockTransferService : IStockTransferService
{
    private readonly IStockTransferRepository _transferRepository;
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly IProductRepository _productRepository;
    private readonly IStockMovementRepository _movementRepository;
    private readonly ILotStockService _lotStockService;
    private readonly IDocumentNumberService _documentNumbers;
    private readonly IAuditService _auditService;
    private readonly IUnitOfWork _unitOfWork;

    public StockTransferService(
        IStockTransferRepository transferRepository,
        IWarehouseRepository warehouseRepository,
        IProductRepository productRepository,
        IStockMovementRepository movementRepository,
        ILotStockService lotStockService,
        IDocumentNumberService documentNumbers,
        IAuditService auditService,
        IUnitOfWork unitOfWork)
    {
        _transferRepository = transferRepository;
        _warehouseRepository = warehouseRepository;
        _productRepository = productRepository;
        _movementRepository = movementRepository;
        _lotStockService = lotStockService;
        _documentNumbers = documentNumbers;
        _auditService = auditService;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<StockTransferDto>> GetAllAsync()
    {
        var list = await _transferRepository.GetAllAsync();
        return list.Select(Map).ToList();
    }

    public async Task<StockTransferDto?> GetByIdAsync(Guid id)
    {
        var t = await _transferRepository.GetByIdAsync(id);
        return t == null ? null : Map(t);
    }

    public async Task<StockTransferDto> CreateAsync(CreateStockTransferDto dto)
    {
        if (dto.FromWarehouseId == dto.ToWarehouseId)
            throw new BusinessRuleException("Kaynak ve hedef depo aynı olamaz.");
        if (dto.Lines == null || dto.Lines.Count == 0)
            throw new BusinessRuleException("Transfer en az bir satır içermelidir.");

        var from = await _warehouseRepository.GetByIdAsync(dto.FromWarehouseId)
            ?? throw new NotFoundException("Kaynak depo bulunamadı.");
        var to = await _warehouseRepository.GetByIdAsync(dto.ToWarehouseId)
            ?? throw new NotFoundException("Hedef depo bulunamadı.");
        if (!from.IsActive || !to.IsActive)
            throw new BusinessRuleException("Pasif depolar arasında transfer yapılamaz.");

        var transfer = new StockTransfer
        {
            TransferNumber = await _documentNumbers.NextAsync(DocumentTypes.StockTransfer),
            FromWarehouseId = from.Id,
            ToWarehouseId = to.Id,
            Description = dto.Description,
            Status = StockTransferStatus.Draft,
            Lines = new List<StockTransferLine>()
        };

        foreach (var line in dto.Lines)
        {
            if (line.Quantity <= 0)
                throw new BusinessRuleException("Transfer miktarı 0'dan büyük olmalıdır.");
            var product = await _productRepository.GetByIdAsync(line.ProductId)
                ?? throw new NotFoundException($"Ürün bulunamadı: {line.ProductId}");
            if (product.TrackLots && string.IsNullOrWhiteSpace(line.LotNumber))
                throw new BusinessRuleException($"Lot takibi açık ürün için lot zorunlu: {product.Name}");

            transfer.Lines.Add(new StockTransferLine
            {
                ProductId = product.Id,
                Quantity = line.Quantity,
                LotNumber = string.IsNullOrWhiteSpace(line.LotNumber) ? null : line.LotNumber.Trim()
            });
        }

        await _transferRepository.AddAsync(transfer);
        await _auditService.LogAsync(
            AuditActions.Created,
            "StockTransfer",
            transfer.Id,
            transfer.TransferNumber,
            $"Transfer oluşturuldu: {from.Code} → {to.Code}");
        await _unitOfWork.SaveChangesAsync();

        if (dto.CompleteImmediately)
            return await CompleteAsync(transfer.Id);

        var loaded = await _transferRepository.GetByIdAsync(transfer.Id);
        return Map(loaded ?? transfer);
    }

    public async Task<StockTransferDto> CompleteAsync(Guid id)
    {
        var transfer = await _transferRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Transfer bulunamadı.");

        if (transfer.Status != StockTransferStatus.Draft)
            throw new BusinessRuleException("Yalnızca taslak transferler tamamlanabilir.");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            foreach (var line in transfer.Lines)
            {
                var product = await _productRepository.GetByIdAsync(line.ProductId)
                    ?? throw new NotFoundException($"Ürün bulunamadı: {line.ProductId}");

                var issue = new StockMovement
                {
                    ProductId = product.Id,
                    WarehouseId = transfer.FromWarehouseId,
                    Type = StockMovementType.Issue,
                    Category = StockMovementCategory.Transfer,
                    Quantity = line.Quantity,
                    UnitPrice = 0,
                    TaxAmount = 0,
                    LineTotal = 0,
                    Description = $"Transfer {transfer.TransferNumber} (çıkış)"
                };
                await _lotStockService.ApplyIssueAsync(product, issue, line.LotNumber);
                await _movementRepository.AddAsync(issue);

                var entryLotNumber = line.LotNumber;
                DateTime? entryExpiry = null;
                if (issue.Lots.Count > 0)
                {
                    var matched = !string.IsNullOrWhiteSpace(line.LotNumber)
                        ? issue.Lots.FirstOrDefault(l =>
                            string.Equals(l.InventoryLot?.LotNumber, line.LotNumber.Trim(), StringComparison.OrdinalIgnoreCase))
                        : null;
                    var sourceLot = matched ?? issue.Lots.First();
                    entryLotNumber ??= sourceLot.InventoryLot?.LotNumber;
                    entryExpiry = sourceLot.InventoryLot?.ExpiryDate;
                }

                var entry = new StockMovement
                {
                    ProductId = product.Id,
                    WarehouseId = transfer.ToWarehouseId,
                    Type = StockMovementType.Entry,
                    Category = StockMovementCategory.Transfer,
                    Quantity = line.Quantity,
                    UnitPrice = 0,
                    // Maliyet kaynak depodan taşınır; transfer kâr/zarar üretmez.
                    UnitCost = issue.UnitCost,
                    TaxAmount = 0,
                    LineTotal = 0,
                    Description = $"Transfer {transfer.TransferNumber} (giriş)"
                };
                await _lotStockService.ApplyEntryAsync(product, entry, entryLotNumber, entryExpiry);
                await _movementRepository.AddAsync(entry);

                line.IssueMovementId = issue.Id;
                line.EntryMovementId = entry.Id;
            }

            transfer.Status = StockTransferStatus.Completed;
            transfer.CompletedAt = DateTime.UtcNow;
            await _auditService.LogAsync(
                AuditActions.Approved,
                "StockTransfer",
                transfer.Id,
                transfer.TransferNumber,
                "Depo transferi tamamlandı.");
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        var refreshed = await _transferRepository.GetByIdAsync(transfer.Id);
        return Map(refreshed ?? transfer);
    }

    public async Task<StockTransferDto> CancelAsync(Guid id)
    {
        var transfer = await _transferRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Transfer bulunamadı.");

        if (transfer.Status != StockTransferStatus.Draft)
            throw new BusinessRuleException("Yalnızca taslak transferler iptal edilebilir.");

        transfer.Status = StockTransferStatus.Cancelled;
        await _auditService.LogAsync(
            AuditActions.Cancelled,
            "StockTransfer",
            transfer.Id,
            transfer.TransferNumber,
            "Transfer iptal edildi.");
        await _unitOfWork.SaveChangesAsync();
        return Map(transfer);
    }

    private static StockTransferDto Map(StockTransfer t) => new()
    {
        Id = t.Id,
        TransferNumber = t.TransferNumber,
        FromWarehouseId = t.FromWarehouseId,
        FromWarehouseName = t.FromWarehouse?.Name ?? "",
        ToWarehouseId = t.ToWarehouseId,
        ToWarehouseName = t.ToWarehouse?.Name ?? "",
        Status = t.Status,
        Description = t.Description,
        CreatedAt = t.CreatedAt,
        CompletedAt = t.CompletedAt,
        Lines = t.Lines.Select(l => new StockTransferLineDto
        {
            Id = l.Id,
            ProductId = l.ProductId,
            ProductName = l.Product?.Name ?? "",
            ProductSku = l.Product?.Sku ?? "",
            Quantity = l.Quantity,
            LotNumber = l.LotNumber
        }).ToList()
    };
}
