using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.StockMovement;
using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class StockMovementService : IStockMovementService
{
    private readonly IStockMovementRepository _movementRepository;
    private readonly IProductRepository _productRepository;
    private readonly ILotStockService _lotStockService;
    private readonly IUnitOfWork _unitOfWork;

    public StockMovementService(
        IStockMovementRepository movementRepository,
        IProductRepository productRepository,
        ILotStockService lotStockService,
        IUnitOfWork unitOfWork)
    {
        _movementRepository = movementRepository;
        _productRepository = productRepository;
        _lotStockService = lotStockService;
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<StockMovementDto>> GetAllAsync()
    {
        var movements = await _movementRepository.GetAllAsync();
        return movements.Select(m => new StockMovementDto
        {
            Id = m.Id,
            ProductId = m.ProductId,
            ProductName = m.Product?.Name ?? "Bilinmiyor",
            CustomerId = m.CustomerId,
            CustomerName = m.Customer?.Name,
            Type = m.Type,
            Category = m.Category,
            Quantity = m.Quantity,
            UnitPrice = m.UnitPrice,
            Taxes = m.Taxes.Select(ToAppliedTaxDto).ToList(),
            TaxAmount = m.TaxAmount,
            LineTotal = m.LineTotal,
            Description = m.Description,
            CreatedAt = m.CreatedAt
        });
    }

    public async Task<StockMovementDto> CreateAsync(CreateStockMovementDto dto)
    {
        // Satın alma / satış çok satırlı belge API'leri üzerinden yürütülür; bu uç yalnızca sayım/düzeltme içindir.
        if (dto.Category is StockMovementCategory.Purchase or StockMovementCategory.Sales or StockMovementCategory.Production)
            throw new BusinessRuleException(
                "Satın alma, satış ve üretim işlemleri için ilgili belge uçlarını kullanın.");

        var product = await _productRepository.GetByIdAsync(dto.ProductId);
        if (product == null)
            throw new NotFoundException("Ürün bulunamadı.");

        var movementType = dto.Type;

        if (movementType == StockMovementType.Issue && product.CurrentStock < dto.Quantity)
            throw new BusinessRuleException(
                $"Yetersiz stok! (Mevcut: {product.CurrentStock}, İstenen: {dto.Quantity})");

        if (dto.Taxes.Count > 0)
            throw new BusinessRuleException("Depo sayım/düzeltme işlemine vergi eklenemez.");

        var movement = new StockMovement
        {
            ProductId = dto.ProductId,
            CustomerId = dto.CustomerId,
            Type = movementType,
            Category = StockMovementCategory.Adjustment,
            Quantity = dto.Quantity,
            UnitPrice = dto.UnitPrice,
            TaxAmount = 0,
            LineTotal = dto.Quantity * dto.UnitPrice,
            Description = dto.Description,
            Taxes = new List<StockMovementTax>()
        };

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            if (movementType == StockMovementType.Entry)
                await _lotStockService.ApplyEntryAsync(product, movement, dto.LotNumber, dto.ExpiryDate);
            else
                await _lotStockService.ApplyIssueAsync(product, movement, dto.LotNumber);

            await _movementRepository.AddAsync(movement);

            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        return new StockMovementDto
        {
            Id = movement.Id,
            ProductId = movement.ProductId,
            ProductName = product.Name,
            CustomerId = movement.CustomerId,
            Type = movement.Type,
            Category = movement.Category,
            Quantity = movement.Quantity,
            UnitPrice = movement.UnitPrice,
            Taxes = new List<AppliedTaxDto>(),
            TaxAmount = movement.TaxAmount,
            LineTotal = movement.LineTotal,
            Description = movement.Description,
            CreatedAt = movement.CreatedAt
        };
    }

    private static AppliedTaxDto ToAppliedTaxDto(StockMovementTax tax) => new()
    {
        TaxDefinitionId = tax.TaxDefinitionId,
        TaxName = tax.TaxName,
        TaxCode = tax.TaxCode,
        CalculationType = tax.CalculationType,
        AppliedValue = tax.AppliedValue,
        TaxAmount = tax.TaxAmount
    };
}
