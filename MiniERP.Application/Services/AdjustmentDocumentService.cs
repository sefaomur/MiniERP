using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.AdjustmentDocument;
using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Application.DTOs.TradeDocument;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class AdjustmentDocumentService : IAdjustmentDocumentService
{
    private readonly IProductRepository _productRepository;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly ITaxDefinitionRepository _taxDefinitionRepository;
    private readonly IDocumentNumberService _documentNumbers;
    private readonly IAuditService _auditService;
    private readonly IUnitOfWork _unitOfWork;

    public AdjustmentDocumentService(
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

    public async Task<AdjustmentDocumentDto> CreateAsync(CreateAdjustmentDocumentDto dto)
    {
        if (dto.DocumentKind is not (DocumentKind.CreditNote or DocumentKind.DebitNote))
            throw new BusinessRuleException("Yalnızca alacak veya borç dekontu oluşturulabilir.");

        if (dto.DocumentKind == DocumentKind.DebitNote && dto.AffectsStock)
            throw new BusinessRuleException("Borç dekontu stok hareketi içermez; fiyat farkı olarak oluşturun.");

        if (dto.AffectsStock && dto.DocumentKind != DocumentKind.CreditNote)
            throw new BusinessRuleException("Mal iadesi yalnızca alacak dekontu ile yapılır.");

        if (dto.AffectsStock && dto.SourceInvoiceId is null)
            throw new BusinessRuleException("Mal iadesi için kaynak fatura zorunludur.");

        if (dto.Lines == null || dto.Lines.Count == 0)
            throw new BusinessRuleException("Belge en az bir kalem içermelidir.");

        var expectedParty = dto.Type == InvoiceType.Purchase ? CustomerType.Supplier : CustomerType.Customer;
        var partyLabel = dto.Type == InvoiceType.Purchase ? "Tedarikçi" : "Müşteri";
        var party = await _customerRepository.GetByIdAsync(dto.CustomerId)
            ?? throw new NotFoundException($"{partyLabel} bulunamadı.");
        var hasExpectedRole = expectedParty == CustomerType.Customer
            ? CustomerRolePolicy.CanBuy(party.Type)
            : CustomerRolePolicy.CanSupply(party.Type);
        if (!hasExpectedRole)
            throw new BusinessRuleException($"Seçilen cari bir {partyLabel.ToLower()} değil.");

        Invoice? source = null;
        if (dto.SourceInvoiceId is Guid sourceId)
        {
            source = await _invoiceRepository.GetByIdAsync(sourceId)
                ?? throw new NotFoundException("Kaynak fatura bulunamadı.");

            if (source.DocumentKind != DocumentKind.Invoice)
                throw new BusinessRuleException("Kaynak yalnızca fatura olabilir.");
            if (source.Type != dto.Type)
                throw new BusinessRuleException("Kaynak fatura türü dekont türüyle uyuşmuyor.");
            if (source.CustomerId != dto.CustomerId)
                throw new BusinessRuleException("Kaynak fatura farklı cariye ait.");
            if (source.Status is InvoiceStatus.Cancelled or InvoiceStatus.Rejected or InvoiceStatus.Draft
                or InvoiceStatus.PendingWarehouse)
                throw new BusinessRuleException("Kaynak fatura iade/fiyat farkı için uygun durumda değil.");

            if (dto.AffectsStock)
                ValidateReturnQuantities(source, dto.Lines);
        }

        var external = dto.ExternalDocumentNumber?.Trim();
        if (dto.Type == InvoiceType.Purchase)
        {
            if (string.IsNullOrWhiteSpace(external))
                throw new BusinessRuleException("Alış dekontunda tedarikçi belge numarası zorunludur.");
            if (await _invoiceRepository.ExternalNumberExistsAsync(dto.CustomerId, external, dto.DocumentKind))
                throw new ConflictException("Bu tedarikçi belge numarası daha önce kaydedilmiş.");
        }

        var taxApplicability = dto.Type == InvoiceType.Purchase
            ? TaxApplicability.Purchase
            : TaxApplicability.Sales;
        var prefix = ResolvePrefix(dto.Type, dto.DocumentKind);

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var issue = dto.IssueDate?.ToUniversalTime() ?? DateTime.UtcNow;
            var invoice = new Invoice
            {
                InvoiceNumber = await _documentNumbers.NextAsync(prefix),
                ExternalInvoiceNumber = external,
                CustomerId = dto.CustomerId,
                Type = dto.Type,
                DocumentKind = dto.DocumentKind,
                Status = dto.AffectsStock ? InvoiceStatus.PendingWarehouse : InvoiceStatus.Issued,
                IssueDate = issue,
                Description = dto.Description,
                SourceInvoiceId = dto.SourceInvoiceId,
                AffectsStock = dto.AffectsStock,
                Lines = new List<InvoiceLine>()
            };

            foreach (var lineDto in dto.Lines)
            {
                if (lineDto.Quantity <= 0)
                    throw new BusinessRuleException("Kalem miktarı pozitif olmalıdır.");
                if (lineDto.UnitPrice < 0)
                    throw new BusinessRuleException("Birim fiyat negatif olamaz.");

                var product = await _productRepository.GetByIdAsync(lineDto.ProductId)
                    ?? throw new NotFoundException($"Ürün bulunamadı: {lineDto.ProductId}");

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

                invoice.Lines.Add(new InvoiceLine
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Quantity = lineDto.Quantity,
                    UnitPrice = lineDto.UnitPrice,
                    TaxAmount = taxAmount,
                    LineTotal = netTotal + taxAmount,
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
            }

            invoice.SubTotal = invoice.Lines.Sum(l => l.Quantity * l.UnitPrice);
            invoice.TaxTotal = invoice.Lines.Sum(l => l.TaxAmount);
            invoice.GrandTotal = invoice.Lines.Sum(l => l.LineTotal);

            if (!dto.AffectsStock &&
                dto.DocumentKind == DocumentKind.CreditNote &&
                source != null)
            {
                CreditSettlementHelper.Apply(invoice, source);
            }

            await _invoiceRepository.AddAsync(invoice);

            var kindLabel = dto.DocumentKind == DocumentKind.CreditNote ? "Alacak dekontu" : "Borç dekontu";
            var stockLabel = dto.AffectsStock ? " (mal iadesi — depo onayı bekliyor)" : " (fiyat farkı)";
            await _auditService.LogAsync(
                AuditActions.Created,
                AuditEntityTypes.Invoice,
                invoice.Id,
                invoice.InvoiceNumber,
                $"{kindLabel} oluşturuldu{stockLabel}.");

            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();

            return new AdjustmentDocumentDto
            {
                InvoiceId = invoice.Id,
                InvoiceNumber = invoice.InvoiceNumber,
                DocumentKind = invoice.DocumentKind,
                Type = invoice.Type,
                Status = invoice.Status,
                AffectsStock = invoice.AffectsStock,
                SourceInvoiceId = invoice.SourceInvoiceId,
                SourceInvoiceNumber = source?.InvoiceNumber,
                AppliedToSourceAmount = invoice.AppliedToSourceAmount,
                SubTotal = invoice.SubTotal,
                TaxTotal = invoice.TaxTotal,
                GrandTotal = invoice.GrandTotal
            };
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    private static string ResolvePrefix(InvoiceType type, DocumentKind kind) =>
        (type, kind) switch
        {
            (InvoiceType.Sales, DocumentKind.CreditNote) => DocumentTypes.SalesCreditNote,
            (InvoiceType.Sales, DocumentKind.DebitNote) => DocumentTypes.SalesDebitNote,
            (InvoiceType.Purchase, DocumentKind.CreditNote) => DocumentTypes.PurchaseCreditNote,
            (InvoiceType.Purchase, DocumentKind.DebitNote) => DocumentTypes.PurchaseDebitNote,
            _ => throw new BusinessRuleException("Geçersiz dekont türü.")
        };

    /// <summary>
    /// İade miktarı, kaynak faturadaki miktarı (önceki iadeler düşülmeden — MVP) aşamaz.
    /// </summary>
    private static void ValidateReturnQuantities(Invoice source, List<CreateTradeDocumentLineDto> lines)
    {
        foreach (var group in lines.GroupBy(l => l.ProductId))
        {
            var sourceQty = source.Lines.Where(l => l.ProductId == group.Key).Sum(l => l.Quantity);
            var returnQty = group.Sum(l => l.Quantity);
            if (sourceQty <= 0)
                throw new BusinessRuleException("İade edilen ürün kaynak faturada yok.");
            if (returnQty > sourceQty)
                throw new BusinessRuleException(
                    $"İade miktarı kaynak faturayı aşıyor (kaynak {sourceQty}, iade {returnQty}).");
        }
    }
}
