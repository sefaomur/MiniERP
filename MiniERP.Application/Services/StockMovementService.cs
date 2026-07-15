using MiniERP.Application.Common;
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
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly ITaxDefinitionRepository _taxDefinitionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public StockMovementService(
        IStockMovementRepository movementRepository,
        IProductRepository productRepository,
        IInvoiceRepository invoiceRepository,
        ITaxDefinitionRepository taxDefinitionRepository,
        IUnitOfWork unitOfWork)
    {
        _movementRepository = movementRepository;
        _productRepository = productRepository;
        _invoiceRepository = invoiceRepository;
        _taxDefinitionRepository = taxDefinitionRepository;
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
        var product = await _productRepository.GetByIdAsync(dto.ProductId);
        if (product == null)
            throw new NotFoundException("Ürün bulunamadı.");

        // Fiziksel stok yönünü iş kategorisinden türet.
        // Satın Alma → giriş, Satış → çıkış, Sayım/Düzeltme → kullanıcının seçtiği yön.
        var movementType = dto.Category switch
        {
            StockMovementCategory.Purchase => StockMovementType.Entry,
            StockMovementCategory.Sales => StockMovementType.Issue,
            _ => dto.Type
        };

        if (movementType == StockMovementType.Issue && product.CurrentStock < dto.Quantity)
            throw new BusinessRuleException(
                $"Yetersiz stok! (Mevcut: {product.CurrentStock}, İstenen: {dto.Quantity})");

        if (dto.Category != StockMovementCategory.Adjustment && !dto.CustomerId.HasValue)
            throw new BusinessRuleException("Satın alma veya satış işlemi için cari seçilmelidir.");

        if (dto.Category == StockMovementCategory.Purchase &&
            string.IsNullOrWhiteSpace(dto.SupplierInvoiceNumber))
            throw new BusinessRuleException("Satın alma işlemi için tedarikçi fatura numarası zorunludur.");

        if (dto.Category == StockMovementCategory.Purchase &&
            await _invoiceRepository.ExternalNumberExistsAsync(
                dto.CustomerId!.Value,
                dto.SupplierInvoiceNumber!.Trim()))
            throw new ConflictException("Bu tedarikçi fatura numarası daha önce kaydedilmiş.");

        var netTotal = dto.Quantity * dto.UnitPrice;
        if (dto.Category == StockMovementCategory.Adjustment && dto.Taxes.Count > 0)
            throw new BusinessRuleException("Depo sayım/düzeltme işlemine vergi eklenemez.");

        var operation = dto.Category == StockMovementCategory.Purchase
            ? TaxApplicability.Purchase
            : TaxApplicability.Sales;
        var calculatedTaxes = dto.Category == StockMovementCategory.Adjustment || dto.Taxes.Count == 0
            ? new List<CalculatedTax>()
            : TaxCalculationHelper.Calculate(
                netTotal,
                dto.Taxes,
                await _taxDefinitionRepository.GetByIdsAsync(
                    dto.Taxes.Select(t => t.TaxDefinitionId).Distinct()),
                operation);
        var taxAmount = calculatedTaxes.Sum(t => t.TaxAmount);
        var lineTotal = netTotal + taxAmount;

        var movement = new StockMovement
        {
            ProductId = dto.ProductId,
            CustomerId = dto.CustomerId,
            Type = movementType,
            Category = dto.Category,
            Quantity = dto.Quantity,
            UnitPrice = dto.UnitPrice,
            TaxAmount = taxAmount,
            LineTotal = lineTotal,
            Description = dto.Description,
            Taxes = calculatedTaxes.Select(t => new StockMovementTax
            {
                TaxDefinitionId = t.Definition.Id,
                TaxName = t.Definition.Name,
                TaxCode = t.Definition.Code,
                CalculationType = t.Definition.CalculationType,
                AppliedValue = t.AppliedValue,
                TaxAmount = t.TaxAmount
            }).ToList()
        };

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            await _movementRepository.AddAsync(movement);

            if (movementType == StockMovementType.Entry)
                product.CurrentStock += dto.Quantity;
            else
                product.CurrentStock -= dto.Quantity;

            _productRepository.Update(product);

            if (dto.Category != StockMovementCategory.Adjustment)
            {
                var invoiceType = dto.Category == StockMovementCategory.Sales
                    ? InvoiceType.Sales
                    : InvoiceType.Purchase;
                var prefix = invoiceType == InvoiceType.Sales ? "SAT" : "ALS";
                var invoiceCount = await _invoiceRepository.CountAsync();

                var invoice = new Invoice
                {
                    InvoiceNumber = $"{prefix}-{DateTime.UtcNow:yyyy}-{invoiceCount + 1:D4}",
                    ExternalInvoiceNumber = invoiceType == InvoiceType.Purchase
                        ? dto.SupplierInvoiceNumber!.Trim()
                        : null,
                    CustomerId = dto.CustomerId!.Value,
                    Type = invoiceType,
                    Status = InvoiceStatus.Issued,
                    IssueDate = DateTime.UtcNow,
                    SubTotal = netTotal,
                    TaxTotal = taxAmount,
                    GrandTotal = lineTotal,
                    Description = dto.Description,
                    Lines = new List<InvoiceLine>
                    {
                        new()
                        {
                            StockMovementId = movement.Id,
                            ProductId = product.Id,
                            ProductName = product.Name,
                            Quantity = dto.Quantity,
                            UnitPrice = dto.UnitPrice,
                            TaxAmount = taxAmount,
                            LineTotal = lineTotal,
                            Taxes = calculatedTaxes.Select(t => new InvoiceLineTax
                            {
                                TaxDefinitionId = t.Definition.Id,
                                TaxName = t.Definition.Name,
                                TaxCode = t.Definition.Code,
                                CalculationType = t.Definition.CalculationType,
                                AppliedValue = t.AppliedValue,
                                TaxAmount = t.TaxAmount
                            }).ToList()
                        }
                    }
                };

                await _invoiceRepository.AddAsync(invoice);
            }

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
            Taxes = movement.Taxes.Select(ToAppliedTaxDto).ToList(),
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
