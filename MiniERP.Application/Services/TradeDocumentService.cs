using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Application.DTOs.TradeDocument;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class TradeDocumentService : ITradeDocumentService
{
    private readonly IStockMovementRepository _movementRepository;
    private readonly IProductRepository _productRepository;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly ITaxDefinitionRepository _taxDefinitionRepository;
    private readonly IUnitOfWork _unitOfWork;

    public TradeDocumentService(
        IStockMovementRepository movementRepository,
        IProductRepository productRepository,
        IInvoiceRepository invoiceRepository,
        ICustomerRepository customerRepository,
        ITaxDefinitionRepository taxDefinitionRepository,
        IUnitOfWork unitOfWork)
    {
        _movementRepository = movementRepository;
        _productRepository = productRepository;
        _invoiceRepository = invoiceRepository;
        _customerRepository = customerRepository;
        _taxDefinitionRepository = taxDefinitionRepository;
        _unitOfWork = unitOfWork;
    }

    public Task<TradeDocumentDto> CreatePurchaseDocumentAsync(CreatePurchaseDocumentDto dto) =>
        CreateDocumentAsync(
            dto.SupplierId,
            CustomerType.Supplier,
            "Tedarikçi",
            InvoiceType.Purchase,
            "ALS",
            dto.SupplierInvoiceNumber.Trim(),
            dto.IssueDate,
            dto.Description,
            dto.Lines,
            StockMovementCategory.Purchase,
            StockMovementType.Entry,
            TaxApplicability.Purchase);

    public Task<TradeDocumentDto> CreateSalesDocumentAsync(CreateSalesDocumentDto dto) =>
        CreateDocumentAsync(
            dto.CustomerId,
            CustomerType.Customer,
            "Müşteri",
            InvoiceType.Sales,
            "SAT",
            null,
            dto.IssueDate,
            dto.Description,
            dto.Lines,
            StockMovementCategory.Sales,
            StockMovementType.Issue,
            TaxApplicability.Sales);

    private async Task<TradeDocumentDto> CreateDocumentAsync(
        Guid customerId,
        CustomerType expectedType,
        string partyLabel,
        InvoiceType invoiceType,
        string invoicePrefix,
        string? externalInvoiceNumber,
        DateTime? issueDate,
        string? description,
        List<CreateTradeDocumentLineDto> lines,
        StockMovementCategory category,
        StockMovementType movementType,
        TaxApplicability taxApplicability)
    {
        var party = await _customerRepository.GetByIdAsync(customerId);
        if (party == null)
            throw new NotFoundException($"{partyLabel} bulunamadı.");
        if (party.Type != expectedType)
            throw new BusinessRuleException($"Seçilen cari bir {partyLabel.ToLower()} değil.");

        if (invoiceType == InvoiceType.Purchase && externalInvoiceNumber != null &&
            await _invoiceRepository.ExternalNumberExistsAsync(customerId, externalInvoiceNumber))
            throw new ConflictException("Bu tedarikçi fatura numarası daha önce kaydedilmiş.");

        if (lines == null || lines.Count == 0)
            throw new BusinessRuleException("Belge en az bir ürün satırı içermelidir.");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var invoiceCount = await _invoiceRepository.CountAsync();
            var invoice = new Invoice
            {
                InvoiceNumber = $"{invoicePrefix}-{DateTime.UtcNow:yyyy}-{invoiceCount + 1:D4}",
                ExternalInvoiceNumber = externalInvoiceNumber,
                CustomerId = customerId,
                Type = invoiceType,
                Status = InvoiceStatus.Issued,
                IssueDate = issueDate ?? DateTime.UtcNow,
                Description = description,
                Lines = new List<InvoiceLine>()
            };

            var movementIds = new List<Guid>();
            var lineResults = new List<TradeDocumentLineDto>();

            foreach (var lineDto in lines)
            {
                var product = await _productRepository.GetByIdAsync(lineDto.ProductId);
                if (product == null)
                    throw new NotFoundException($"Ürün bulunamadı: {lineDto.ProductId}");

                if (movementType == StockMovementType.Issue && product.CurrentStock < lineDto.Quantity)
                    throw new BusinessRuleException(
                        $"Yetersiz stok! Ürün: {product.Name} (Mevcut: {product.CurrentStock}, İstenen: {lineDto.Quantity})");

                var netTotal = lineDto.Quantity * lineDto.UnitPrice;
                var calculatedTaxes = lineDto.Taxes.Count == 0
                    ? new List<CalculatedTax>()
                    : TaxCalculationHelper.Calculate(
                        netTotal,
                        lineDto.Taxes,
                        await _taxDefinitionRepository.GetByIdsAsync(
                            lineDto.Taxes.Select(t => t.TaxDefinitionId).Distinct()),
                        taxApplicability);
                var taxAmount = calculatedTaxes.Sum(t => t.TaxAmount);
                var lineTotal = netTotal + taxAmount;

                var movement = new StockMovement
                {
                    ProductId = product.Id,
                    CustomerId = customerId,
                    Type = movementType,
                    Category = category,
                    Quantity = lineDto.Quantity,
                    UnitPrice = lineDto.UnitPrice,
                    TaxAmount = taxAmount,
                    LineTotal = lineTotal,
                    Description = description,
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

                await _movementRepository.AddAsync(movement);

                if (movementType == StockMovementType.Entry)
                    product.CurrentStock += lineDto.Quantity;
                else
                    product.CurrentStock -= lineDto.Quantity;

                _productRepository.Update(product);

                invoice.Lines.Add(new InvoiceLine
                {
                    StockMovementId = movement.Id,
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Quantity = lineDto.Quantity,
                    UnitPrice = lineDto.UnitPrice,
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
                });

                movementIds.Add(movement.Id);
                lineResults.Add(new TradeDocumentLineDto
                {
                    StockMovementId = movement.Id,
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Quantity = lineDto.Quantity,
                    UnitPrice = lineDto.UnitPrice,
                    Taxes = movement.Taxes.Select(ToAppliedTaxDto).ToList(),
                    TaxAmount = taxAmount,
                    LineTotal = lineTotal
                });
            }

            invoice.SubTotal = invoice.Lines.Sum(l => l.Quantity * l.UnitPrice);
            invoice.TaxTotal = invoice.Lines.Sum(l => l.TaxAmount);
            invoice.GrandTotal = invoice.Lines.Sum(l => l.LineTotal);

            await _invoiceRepository.AddAsync(invoice);
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();

            return new TradeDocumentDto
            {
                InvoiceId = invoice.Id,
                InvoiceNumber = invoice.InvoiceNumber,
                ExternalInvoiceNumber = invoice.ExternalInvoiceNumber,
                CustomerId = customerId,
                CustomerName = party.Name,
                IssueDate = invoice.IssueDate,
                SubTotal = invoice.SubTotal,
                TaxTotal = invoice.TaxTotal,
                GrandTotal = invoice.GrandTotal,
                Description = invoice.Description,
                Lines = lineResults,
                StockMovementIds = movementIds
            };
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }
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
