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
    private readonly IProductRepository _productRepository;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly ITaxDefinitionRepository _taxDefinitionRepository;
    private readonly IDocumentNumberService _documentNumbers;
    private readonly IAuditService _auditService;
    private readonly IUnitOfWork _unitOfWork;

    public TradeDocumentService(
        IProductRepository productRepository,
        IInvoiceRepository invoiceRepository,
        ICustomerRepository customerRepository,
        ITaxDefinitionRepository taxDefinitionRepository,
        IDocumentNumberService documentNumbers,
        IAuditService auditService,
        IUnitOfWork unitOfWork)
    {
        _productRepository = productRepository;
        _invoiceRepository = invoiceRepository;
        _customerRepository = customerRepository;
        _taxDefinitionRepository = taxDefinitionRepository;
        _documentNumbers = documentNumbers;
        _auditService = auditService;
        _unitOfWork = unitOfWork;
    }

    public Task<TradeDocumentDto> CreatePurchaseDocumentAsync(CreatePurchaseDocumentDto dto)
    {
        var kind = dto.DocumentKind;
        var prefix = kind == DocumentKind.Waybill ? DocumentTypes.PurchaseWaybill : DocumentTypes.PurchaseInvoice;
        return CreateDocumentAsync(
            dto.SupplierId,
            CustomerType.Supplier,
            "Tedarikçi",
            InvoiceType.Purchase,
            kind,
            prefix,
            dto.ExternalDocumentNumber.Trim(),
            dto.IssueDate,
            dto.Description,
            dto.Lines,
            TaxApplicability.Purchase,
            dto.SourcePurchaseOrderId,
            sourceSalesOrderId: null,
            paymentTermDays: dto.PaymentTermDays);
    }

    public Task<TradeDocumentDto> CreateSalesDocumentAsync(CreateSalesDocumentDto dto)
    {
        var kind = dto.DocumentKind;
        var prefix = kind == DocumentKind.Waybill ? DocumentTypes.SalesWaybill : DocumentTypes.SalesInvoice;
        return CreateDocumentAsync(
            dto.CustomerId,
            CustomerType.Customer,
            "Müşteri",
            InvoiceType.Sales,
            kind,
            prefix,
            null,
            dto.IssueDate,
            dto.Description,
            dto.Lines,
            TaxApplicability.Sales,
            sourcePurchaseOrderId: null,
            sourceSalesOrderId: dto.SourceSalesOrderId,
            paymentTermDays: dto.PaymentTermDays);
    }

    private async Task<TradeDocumentDto> CreateDocumentAsync(
        Guid customerId,
        CustomerType expectedType,
        string partyLabel,
        InvoiceType invoiceType,
        DocumentKind documentKind,
        string invoicePrefix,
        string? externalInvoiceNumber,
        DateTime? issueDate,
        string? description,
        List<CreateTradeDocumentLineDto> lines,
        TaxApplicability taxApplicability,
        Guid? sourcePurchaseOrderId,
        Guid? sourceSalesOrderId = null,
        int? paymentTermDays = null)
    {
        var party = await _customerRepository.GetByIdAsync(customerId);
        if (party == null)
            throw new NotFoundException($"{partyLabel} bulunamadı.");
        var hasExpectedRole = expectedType == CustomerType.Customer
            ? CustomerRolePolicy.CanBuy(party.Type)
            : CustomerRolePolicy.CanSupply(party.Type);
        if (!hasExpectedRole)
            throw new BusinessRuleException($"Seçilen cari bir {partyLabel.ToLower()} değil.");

        if (invoiceType == InvoiceType.Purchase && externalInvoiceNumber != null &&
            await _invoiceRepository.ExternalNumberExistsAsync(customerId, externalInvoiceNumber, documentKind))
        {
            var docLabel = documentKind == DocumentKind.Waybill ? "irsaliye" : "fatura";
            throw new ConflictException($"Bu tedarikçi {docLabel} numarası daha önce kaydedilmiş.");
        }

        if (lines == null || lines.Count == 0)
            throw new BusinessRuleException("Belge en az bir ürün satırı içermelidir.");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var issue = issueDate ?? DateTime.UtcNow;
            var invoice = new Invoice
            {
                InvoiceNumber = await _documentNumbers.NextAsync(invoicePrefix),
                ExternalInvoiceNumber = externalInvoiceNumber,
                CustomerId = customerId,
                Type = invoiceType,
                DocumentKind = documentKind,
                Status = InvoiceStatus.PendingWarehouse,
                IssueDate = issue,
                DueDate = ResolveDueDate(issue, paymentTermDays, party.DefaultPaymentTermDays),
                Description = description,
                SourcePurchaseOrderId = sourcePurchaseOrderId,
                SourceSalesOrderId = sourceSalesOrderId,
                Lines = new List<InvoiceLine>()
            };

            var lineResults = new List<TradeDocumentLineDto>();

            foreach (var lineDto in lines)
            {
                var product = await _productRepository.GetByIdAsync(lineDto.ProductId);
                if (product == null)
                    throw new NotFoundException($"Ürün bulunamadı: {lineDto.ProductId}");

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

                invoice.Lines.Add(new InvoiceLine
                {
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

                lineResults.Add(new TradeDocumentLineDto
                {
                    StockMovementId = null,
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Quantity = lineDto.Quantity,
                    UnitPrice = lineDto.UnitPrice,
                    Taxes = calculatedTaxes.Select(t => new AppliedTaxDto
                    {
                        TaxDefinitionId = t.Definition.Id,
                        TaxName = t.Definition.Name,
                        TaxCode = t.Definition.Code,
                        CalculationType = t.Definition.CalculationType,
                        AppliedValue = t.AppliedValue,
                        TaxAmount = t.TaxAmount
                    }).ToList(),
                    TaxAmount = taxAmount,
                    LineTotal = lineTotal
                });
            }

            invoice.SubTotal = invoice.Lines.Sum(l => l.Quantity * l.UnitPrice);
            invoice.TaxTotal = invoice.Lines.Sum(l => l.TaxAmount);
            invoice.GrandTotal = invoice.Lines.Sum(l => l.LineTotal);

            await _invoiceRepository.AddAsync(invoice);
            await _auditService.LogAsync(
                AuditActions.Created,
                AuditEntityTypes.Invoice,
                invoice.Id,
                invoice.InvoiceNumber,
                $"{(invoiceType == InvoiceType.Purchase ? "Satın alma" : "Satış")} {(documentKind == DocumentKind.Waybill ? "irsaliyesi" : "faturası")} oluşturuldu.");
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();

            return new TradeDocumentDto
            {
                InvoiceId = invoice.Id,
                InvoiceNumber = invoice.InvoiceNumber,
                ExternalInvoiceNumber = invoice.ExternalInvoiceNumber,
                DocumentKind = invoice.DocumentKind,
                CustomerId = customerId,
                CustomerName = party.Name,
                IssueDate = invoice.IssueDate,
                SubTotal = invoice.SubTotal,
                TaxTotal = invoice.TaxTotal,
                GrandTotal = invoice.GrandTotal,
                Description = invoice.Description,
                Lines = lineResults,
                StockMovementIds = new List<Guid>()
            };
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    private static DateTime? ResolveDueDate(DateTime issueDate, int? documentTermDays, int? partyDefaultDays)
    {
        var days = documentTermDays ?? partyDefaultDays;
        return days.HasValue ? issueDate.Date.AddDays(days.Value) : null;
    }
}
