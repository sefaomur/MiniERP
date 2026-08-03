using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Invoice;
using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class InvoiceService : IInvoiceService
{
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IProductRepository _productRepository;
    private readonly IStockMovementRepository _movementRepository;
    private readonly ILotStockService _lotStockService;
    private readonly IDocumentNumberService _documentNumbers;
    private readonly IAuditService _auditService;
    private readonly IWarehouseService _warehouseService;
    private readonly ISalesOrderRepository _salesOrderRepository;
    private readonly IPurchaseOrderRepository _purchaseOrderRepository;
    private readonly IUnitOfWork _unitOfWork;

    public InvoiceService(
        IInvoiceRepository invoiceRepository,
        IProductRepository productRepository,
        IStockMovementRepository movementRepository,
        ILotStockService lotStockService,
        IDocumentNumberService documentNumbers,
        IAuditService auditService,
        IWarehouseService warehouseService,
        ISalesOrderRepository salesOrderRepository,
        IPurchaseOrderRepository purchaseOrderRepository,
        IUnitOfWork unitOfWork)
    {
        _invoiceRepository = invoiceRepository;
        _productRepository = productRepository;
        _movementRepository = movementRepository;
        _lotStockService = lotStockService;
        _documentNumbers = documentNumbers;
        _auditService = auditService;
        _warehouseService = warehouseService;
        _salesOrderRepository = salesOrderRepository;
        _purchaseOrderRepository = purchaseOrderRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<InvoiceDto>> GetAllAsync()
    {
        var invoices = await _invoiceRepository.GetAllAsync();
        return invoices.Select(MapToDto);
    }

    public async Task<InvoiceDto?> GetByIdAsync(Guid id)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);
        return invoice == null ? null : MapToDto(invoice);
    }

    public async Task<InvoiceDto> ApproveWarehouseAsync(Guid id, ApproveWarehouseDto? dto = null)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);
        if (invoice == null)
            throw new NotFoundException("Belge bulunamadı.");

        if (invoice.Status != InvoiceStatus.PendingWarehouse)
            throw new BusinessRuleException("Yalnızca depo onayı bekleyen belgeler onaylanabilir.");

        if (invoice.Lines.Count == 0)
            throw new BusinessRuleException("Belgede onaylanacak kalem yok.");

        // Mal iadesi: satış → stoğa giriş (SalesReturn); alış → stoktan çıkış (PurchaseReturn).
        StockMovementCategory category;
        StockMovementType movementType;
        if (invoice.DocumentKind == DocumentKind.CreditNote && invoice.AffectsStock)
        {
            category = invoice.Type == InvoiceType.Purchase
                ? StockMovementCategory.PurchaseReturn
                : StockMovementCategory.SalesReturn;
            movementType = invoice.Type == InvoiceType.Purchase
                ? StockMovementType.Issue
                : StockMovementType.Entry;
        }
        else if (invoice.DocumentKind is DocumentKind.Invoice or DocumentKind.Waybill)
        {
            category = invoice.Type == InvoiceType.Purchase
                ? StockMovementCategory.Purchase
                : StockMovementCategory.Sales;
            movementType = invoice.Type == InvoiceType.Purchase
                ? StockMovementType.Entry
                : StockMovementType.Issue;
        }
        else
        {
            throw new BusinessRuleException("Bu belge türü için depo onayı uygulanmaz.");
        }

        var lotByLine = (dto?.LineLots ?? new List<ApproveWarehouseLineLotDto>())
            .GroupBy(l => l.InvoiceLineId)
            .ToDictionary(g => g.Key, g => g.First());

        SalesOrder? linkedOrder = null;
        if (invoice.Type == InvoiceType.Sales && invoice.SourceSalesOrderId is Guid soId)
            linkedOrder = await _salesOrderRepository.GetByIdAsync(soId);

        Guid warehouseId;
        if (linkedOrder?.WarehouseId is Guid orderWh)
        {
            if (dto?.WarehouseId is Guid requested && requested != Guid.Empty && requested != orderWh)
                throw new BusinessRuleException(
                    "Sipariş rezervasyonu farklı depoda. Depo onayı sipariş deposundan yapılmalıdır.");
            warehouseId = orderWh;
        }
        else
        {
            warehouseId = await _warehouseService.ResolveWarehouseIdAsync(dto?.WarehouseId);
        }

        var consumeReservation = linkedOrder != null;

        // Depo fiili kabulü belgeden farklı olabilir (eksik/fazla teslim).
        var documentedQuantities = invoice.Lines.ToDictionary(l => l.Id, l => l.Quantity);
        var discrepancies = ResolveAcceptedQuantities(invoice, lotByLine, dto?.DiscrepancyNote);

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            foreach (var line in invoice.Lines)
            {
                if (line.Quantity == 0)
                    continue;

                var product = await _productRepository.GetByIdAsync(line.ProductId);
                if (product == null)
                    throw new NotFoundException($"Ürün bulunamadı: {line.ProductId}");

                var movement = new StockMovement
                {
                    ProductId = product.Id,
                    WarehouseId = warehouseId,
                    CustomerId = invoice.CustomerId,
                    Type = movementType,
                    Category = category,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    TaxAmount = line.TaxAmount,
                    LineTotal = line.LineTotal,
                    Description = invoice.Description,
                    Taxes = line.Taxes.Select(t => new StockMovementTax
                    {
                        TaxDefinitionId = t.TaxDefinitionId,
                        TaxName = t.TaxName,
                        TaxCode = t.TaxCode,
                        CalculationType = t.CalculationType,
                        AppliedValue = t.AppliedValue,
                        TaxAmount = t.TaxAmount
                    }).ToList()
                };

                if (movementType == StockMovementType.Entry)
                {
                    string? lotNumber = null;
                    DateTime? expiry = null;
                    if (product.TrackLots)
                    {
                        if (!lotByLine.TryGetValue(line.Id, out var lotInfo) ||
                            string.IsNullOrWhiteSpace(lotInfo.LotNumber))
                        {
                            throw new BusinessRuleException(
                                $"Lot takibi açık ürün için lot numarası girin: {product.Name}");
                        }
                        lotNumber = lotInfo.LotNumber;
                        expiry = lotInfo.ExpiryDate;
                        if (!expiry.HasValue)
                            throw new BusinessRuleException(
                                $"Lot takibi açık ürün için SKT girin: {product.Name}");
                    }
                    await _lotStockService.ApplyEntryAsync(product, movement, lotNumber, expiry);
                }
                else
                {
                    await _lotStockService.ApplyIssueAsync(product, movement, null, consumeReservation);
                }

                await _movementRepository.AddAsync(movement);
                line.StockMovementId = movement.Id;
            }

            await ApplySalesOrderShipmentAsync(invoice, reverse: false);
            await ApplyPurchaseOrderReceiptAsync(invoice, reverse: false, documentedQuantities);

            invoice.Status = InvoiceStatus.Issued;

            if (invoice.DocumentKind == DocumentKind.CreditNote &&
                invoice.AffectsStock &&
                invoice.SourceInvoiceId is Guid creditSourceId)
            {
                var source = await _invoiceRepository.GetByIdAsync(creditSourceId);
                if (source != null)
                    CreditSettlementHelper.Apply(invoice, source);
            }

            if (discrepancies.Count > 0)
            {
                var note = $"Eksik/fazla kabul: {string.Join("; ", discrepancies)}. Gerekçe: {dto!.DiscrepancyNote!.Trim()}";
                invoice.Description = string.IsNullOrWhiteSpace(invoice.Description)
                    ? note
                    : $"{invoice.Description} | {note}";
            }

            var approvalLog = consumeReservation
                ? "Depo onayı verildi; stok düşüldü, rezervasyon kısmi kapatıldı ve sipariş güncellendi."
                : "Depo onayı verildi; stok hareketleri uygulandı.";
            if (discrepancies.Count > 0)
                approvalLog += $" Fiili kabul belgeden farklı: {string.Join("; ", discrepancies)} ({dto!.DiscrepancyNote!.Trim()}).";

            await _auditService.LogAsync(
                AuditActions.Approved,
                AuditEntityTypes.Invoice,
                invoice.Id,
                invoice.InvoiceNumber,
                approvalLog);
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        var refreshed = await _invoiceRepository.GetByIdAsync(invoice.Id);
        return MapToDto(refreshed ?? invoice);
    }

    public async Task<InvoiceDto> RejectWarehouseAsync(Guid id, RejectWarehouseDto dto)
    {
        var reason = dto?.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessRuleException("Ret gerekçesi zorunludur.");

        var invoice = await _invoiceRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Belge bulunamadı.");

        if (invoice.Status != InvoiceStatus.PendingWarehouse)
            throw new BusinessRuleException("Yalnızca depo onayı bekleyen belgeler reddedilebilir.");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            // Stok hiç işlenmediği için ters kayıt gerekmez; bağlı siparişler yeniden sevke açılır.
            await RestoreLinkedOrdersAsync(invoice, stockWasApplied: false);

            invoice.Status = InvoiceStatus.Rejected;
            invoice.CancelledAt = DateTime.UtcNow;
            invoice.CancellationReason = reason;

            await _auditService.LogAsync(
                AuditActions.Rejected,
                AuditEntityTypes.Invoice,
                invoice.Id,
                invoice.InvoiceNumber,
                $"Depo belgeyi reddetti ({reason}); stok işlenmedi, sipariş yeniden sevke açıldı.");

            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        var refreshed = await _invoiceRepository.GetByIdAsync(invoice.Id);
        return MapToDto(refreshed ?? invoice);
    }

    /// <summary>
    /// Belgedeki miktarları depoda fiilen kabul edilen miktarlara çeker ve tutarları yeniden hesaplar.
    /// Farklılık listesini denetim kaydı için döndürür.
    /// </summary>
    private static List<string> ResolveAcceptedQuantities(
        Invoice invoice,
        IReadOnlyDictionary<Guid, ApproveWarehouseLineLotDto> lotByLine,
        string? discrepancyNote)
    {
        var discrepancies = new List<string>();

        foreach (var line in invoice.Lines)
        {
            if (!lotByLine.TryGetValue(line.Id, out var input) || input.AcceptedQuantity is not int accepted)
                continue;
            if (accepted == line.Quantity)
                continue;

            if (accepted < 0)
                throw new BusinessRuleException("Kabul miktarı negatif olamaz.");

            if (invoice.Type == InvoiceType.Sales)
                throw new BusinessRuleException(
                    "Satış sevkiyatında eksik/fazla kabul yapılamaz. Belgeyi reddedip doğru miktarla yeniden düzenleyin.");

            discrepancies.Add($"{line.ProductName}: belge {line.Quantity}, kabul {accepted}");
            ApplyLineQuantity(line, accepted);
        }

        if (discrepancies.Count == 0)
            return discrepancies;

        if (string.IsNullOrWhiteSpace(discrepancyNote))
            throw new BusinessRuleException("Eksik/fazla kabul için açıklama zorunludur.");

        if (invoice.Lines.All(l => l.Quantity == 0))
            throw new BusinessRuleException(
                "Hiçbir kalem kabul edilmedi. Belgeyi onaylamak yerine reddedin.");

        invoice.SubTotal = invoice.Lines.Sum(l => l.Quantity * l.UnitPrice);
        invoice.TaxTotal = invoice.Lines.Sum(l => l.TaxAmount);
        invoice.GrandTotal = invoice.Lines.Sum(l => l.LineTotal);

        return discrepancies;
    }

    /// <summary>Kalem miktarını değiştirir; oransal vergiler yeniden, sabit vergiler aynen uygulanır.</summary>
    private static void ApplyLineQuantity(InvoiceLine line, int quantity)
        => ApplyLinePricing(line, quantity, line.UnitPrice);

    /// <summary>Kalem miktar/birim fiyatını değiştirir; vergileri yeniden hesaplar.</summary>
    private static void ApplyLinePricing(InvoiceLine line, int quantity, decimal unitPrice)
    {
        line.Quantity = quantity;
        line.UnitPrice = unitPrice;

        var net = decimal.Round(unitPrice * quantity, 2, MidpointRounding.AwayFromZero);
        decimal taxTotal = 0;
        foreach (var tax in line.Taxes)
        {
            tax.TaxAmount = tax.CalculationType == TaxCalculationType.Percentage
                ? decimal.Round(net * tax.AppliedValue / 100m, 2, MidpointRounding.AwayFromZero)
                : tax.AppliedValue;
            taxTotal += tax.TaxAmount;
        }

        line.TaxAmount = taxTotal;
        line.LineTotal = net + taxTotal;
    }

    public async Task<ThreeWayMatchResultDto> PreviewMatchAsync(Guid waybillId, CreateInvoiceFromWaybillDto? dto = null)
    {
        var (waybill, order, billed) = await LoadMatchContextAsync(waybillId, dto);
        if (waybill.Type != InvoiceType.Purchase)
            throw new BusinessRuleException("Üçlü eşleşme yalnızca alış irsaliyeleri için geçerlidir.");

        if (waybill.SourcePurchaseOrderId is null)
        {
            return new ThreeWayMatchResultDto
            {
                WaybillId = waybill.Id,
                IsMatched = true,
                SuggestedStatus = ThreeWayMatchStatus.NotApplicable,
                Summary = "Kaynak satınalma siparişi yok; üçlü eşleşme uygulanmaz."
            };
        }

        return ThreeWayMatchPolicy.Evaluate(order, waybill, billed);
    }

    public async Task<InvoiceDto> CreateInvoiceFromWaybillAsync(Guid waybillId, CreateInvoiceFromWaybillDto? dto = null)
    {
        var waybill = await _invoiceRepository.GetByIdAsync(waybillId);
        if (waybill == null)
            throw new NotFoundException("İrsaliye bulunamadı.");

        if (waybill.DocumentKind != DocumentKind.Waybill)
            throw new BusinessRuleException("Yalnızca irsaliyeden fatura oluşturulabilir.");

        if (waybill.Type is not (InvoiceType.Sales or InvoiceType.Purchase))
            throw new BusinessRuleException("Geçersiz irsaliye türü.");

        if (waybill.Status != InvoiceStatus.Issued)
            throw new BusinessRuleException("Yalnızca depo onayı tamamlanmış irsaliyeden fatura oluşturulabilir.");

        var existing = await _invoiceRepository.GetBySourceWaybillIdAsync(waybillId);
        if (existing != null)
            throw new ConflictException("Bu irsaliye için zaten fatura oluşturulmuş.");

        var isPurchase = waybill.Type == InvoiceType.Purchase;
        var numberPrefix = isPurchase ? DocumentTypes.PurchaseInvoice : DocumentTypes.SalesInvoice;

        string? externalNumber = null;
        if (isPurchase)
        {
            // Alış faturası tedarikçinin gerçek fatura numarasıyla eşleşmelidir;
            // irsaliye numarasından türetilen yapay numara mutabakatı bozar.
            externalNumber = dto?.ExternalInvoiceNumber?.Trim();
            if (string.IsNullOrWhiteSpace(externalNumber))
                throw new BusinessRuleException(
                    "Alış faturası oluşturmak için tedarikçinin fatura numarası zorunludur.");

            if (await _invoiceRepository.ExternalNumberExistsAsync(
                    waybill.CustomerId, externalNumber, DocumentKind.Invoice))
                throw new ConflictException(
                    $"Bu tedarikçiden '{externalNumber}' numaralı fatura zaten kayıtlı.");
        }

        PurchaseOrder? purchaseOrder = null;
        ThreeWayMatchResultDto? match = null;
        var billed = ResolveBilledLines(waybill, dto);

        if (isPurchase && waybill.SourcePurchaseOrderId is Guid poId)
        {
            purchaseOrder = await _purchaseOrderRepository.GetByIdAsync(poId);
            match = ThreeWayMatchPolicy.Evaluate(purchaseOrder, waybill, billed);

            if (match.HasBlockingVariance)
                throw new BusinessRuleException(
                    $"Üçlü eşleşme başarısız (miktar): {match.Summary} Mal kabul miktarıyla fatura miktarı aynı olmalıdır.");

            if (match.RequiresOverrideReason)
            {
                var reason = dto?.MatchOverrideReason?.Trim();
                if (string.IsNullOrWhiteSpace(reason))
                    throw new BusinessRuleException(
                        "PO birim fiyatından sapma var; fatura kesmek için gerekçe zorunludur.");
            }
        }

        var issueDate = dto?.IssueDate?.ToUniversalTime() ?? DateTime.UtcNow;
        DateTime? dueDate = null;
        if (waybill.DueDate.HasValue)
        {
            var termDays = (waybill.DueDate.Value.Date - waybill.IssueDate.Date).Days;
            dueDate = issueDate.Date.AddDays(Math.Max(0, termDays));
        }

        var billedById = billed.ToDictionary(l => l.InvoiceLineId);
        var lines = new List<InvoiceLine>();
        foreach (var source in waybill.Lines)
        {
            var billedLine = billedById.TryGetValue(source.Id, out var b) ? b : null;
            var qty = isPurchase && billedLine != null ? billedLine.Quantity : source.Quantity;
            var price = isPurchase && billedLine != null ? billedLine.UnitPrice : source.UnitPrice;
            if (qty <= 0)
                throw new BusinessRuleException($"{source.ProductName}: fatura miktarı pozitif olmalıdır.");
            if (price < 0)
                throw new BusinessRuleException($"{source.ProductName}: birim fiyat negatif olamaz.");

            var line = new InvoiceLine
            {
                ProductId = source.ProductId,
                ProductName = source.ProductName,
                Quantity = source.Quantity,
                UnitPrice = source.UnitPrice,
                OrderedUnitPrice = purchaseOrder?.Lines
                    .FirstOrDefault(l => l.ProductId == source.ProductId)?.UnitPrice,
                TaxAmount = source.TaxAmount,
                LineTotal = source.LineTotal,
                Taxes = source.Taxes.Select(t => new InvoiceLineTax
                {
                    TaxDefinitionId = t.TaxDefinitionId,
                    TaxName = t.TaxName,
                    TaxCode = t.TaxCode,
                    CalculationType = t.CalculationType,
                    AppliedValue = t.AppliedValue,
                    TaxAmount = t.TaxAmount
                }).ToList()
            };

            if (qty != source.Quantity || price != source.UnitPrice)
                ApplyLinePricing(line, qty, price);

            lines.Add(line);
        }

        var invoice = new Invoice
        {
            InvoiceNumber = await _documentNumbers.NextAsync(numberPrefix),
            ExternalInvoiceNumber = externalNumber,
            CustomerId = waybill.CustomerId,
            Type = waybill.Type,
            DocumentKind = DocumentKind.Invoice,
            Status = InvoiceStatus.Issued,
            IssueDate = issueDate,
            DueDate = dueDate,
            Description = string.IsNullOrWhiteSpace(waybill.Description)
                ? $"İrsaliye {waybill.InvoiceNumber} üzerinden faturalandırıldı."
                : waybill.Description,
            SourceWaybillId = waybill.Id,
            SourcePurchaseOrderId = waybill.SourcePurchaseOrderId,
            SourceSalesOrderId = waybill.SourceSalesOrderId,
            MatchStatus = match is null
                ? ThreeWayMatchStatus.NotApplicable
                : match.SuggestedStatus == ThreeWayMatchStatus.Matched
                    ? ThreeWayMatchStatus.Matched
                    : ThreeWayMatchStatus.PriceVarianceAccepted,
            MatchNote = match?.Summary,
            MatchOverrideReason = match?.RequiresOverrideReason == true
                ? dto?.MatchOverrideReason?.Trim()
                : null,
            MatchedAt = match is null ? null : DateTime.UtcNow,
            Lines = lines,
            SubTotal = lines.Sum(l => l.Quantity * l.UnitPrice),
            TaxTotal = lines.Sum(l => l.TaxAmount),
            GrandTotal = lines.Sum(l => l.LineTotal)
        };

        await _invoiceRepository.AddAsync(invoice);
        await _auditService.LogAsync(
            AuditActions.Created,
            AuditEntityTypes.Invoice,
            invoice.Id,
            invoice.InvoiceNumber,
            match is null
                ? $"{(isPurchase ? "Alış" : "Satış")} irsaliyesi {waybill.InvoiceNumber} üzerinden fatura oluşturuldu."
                : $"{(isPurchase ? "Alış" : "Satış")} irsaliyesi {waybill.InvoiceNumber} üzerinden fatura oluşturuldu. Eşleşme: {invoice.MatchStatus}.");
        await _unitOfWork.SaveChangesAsync();

        var refreshed = await _invoiceRepository.GetByIdAsync(invoice.Id);
        return MapToDto(refreshed ?? invoice);
    }

    private async Task<(Invoice Waybill, PurchaseOrder? Order, List<SupplierInvoiceLineDto> Billed)>
        LoadMatchContextAsync(Guid waybillId, CreateInvoiceFromWaybillDto? dto)
    {
        var waybill = await _invoiceRepository.GetByIdAsync(waybillId)
            ?? throw new NotFoundException("İrsaliye bulunamadı.");

        if (waybill.DocumentKind != DocumentKind.Waybill)
            throw new BusinessRuleException("Yalnızca irsaliye üzerinde eşleşme önizlenebilir.");

        PurchaseOrder? order = null;
        if (waybill.SourcePurchaseOrderId is Guid poId)
            order = await _purchaseOrderRepository.GetByIdAsync(poId);

        return (waybill, order, ResolveBilledLines(waybill, dto));
    }

    private static List<SupplierInvoiceLineDto> ResolveBilledLines(Invoice waybill, CreateInvoiceFromWaybillDto? dto)
    {
        if (dto?.Lines is { Count: > 0 } lines)
            return lines;

        return waybill.Lines.Select(l => new SupplierInvoiceLineDto
        {
            InvoiceLineId = l.Id,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice
        }).ToList();
    }

    public async Task<InvoiceDto> CancelAsync(Guid id, CancelInvoiceDto dto)
    {
        var reason = dto?.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessRuleException("İptal gerekçesi zorunludur.");

        var invoice = await _invoiceRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Belge bulunamadı.");

        await EnsureCancellableAsync(invoice);

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            if (invoice.DocumentKind == DocumentKind.CreditNote && invoice.AppliedToSourceAmount > 0)
            {
                Invoice? source = null;
                if (invoice.SourceInvoiceId is Guid sourceId)
                    source = await _invoiceRepository.GetByIdAsync(sourceId);
                CreditSettlementHelper.Reverse(invoice, source);
            }

            var reversedCount = await ReverseStockMovementsAsync(invoice);
            await RestoreLinkedOrdersAsync(invoice, stockWasApplied: reversedCount > 0);

            invoice.Status = InvoiceStatus.Cancelled;
            invoice.CancelledAt = DateTime.UtcNow;
            invoice.CancellationReason = reason;

            await _auditService.LogAsync(
                AuditActions.Cancelled,
                AuditEntityTypes.Invoice,
                invoice.Id,
                invoice.InvoiceNumber,
                reversedCount > 0
                    ? $"Belge iptal edildi ({reason}); {reversedCount} stok hareketi ters kayıtla geri alındı."
                    : $"Belge iptal edildi ({reason}); stok hareketi yoktu.");

            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        var refreshed = await _invoiceRepository.GetByIdAsync(invoice.Id);
        return MapToDto(refreshed ?? invoice);
    }

    public async Task DeleteAsync(Guid id)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);
        if (invoice == null)
            throw new NotFoundException("Fatura bulunamadı.");

        // Kesinleşmiş belge mali kayıttır: silinmez, iptal edilir ve iz bırakır.
        if (invoice.Status != InvoiceStatus.PendingWarehouse && invoice.Status != InvoiceStatus.Draft)
            throw new BusinessRuleException(
                "Kesinleşmiş belge silinemez. Stok ve cari izini korumak için belgeyi iptal edin.");

        if (invoice.PaidAmount > 0)
            throw new BusinessRuleException("Belgeye mahsup edilmiş tahsilat/ödeme var; önce ilgili kaydı iptal edin.");

        if (invoice.Lines.Any(l => l.StockMovementId.HasValue))
            throw new BusinessRuleException("Belgenin stok hareketi var; silmek yerine iptal edin.");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            await RestoreLinkedOrdersAsync(invoice, stockWasApplied: false);

            _invoiceRepository.Delete(invoice);
            await _auditService.LogAsync(
                AuditActions.Deleted,
                AuditEntityTypes.Invoice,
                invoice.Id,
                invoice.InvoiceNumber,
                "Depo onayı beklemekte olan belge silindi; stok hareketi yoktu.");
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    private async Task EnsureCancellableAsync(Invoice invoice)
    {
        if (invoice.Status == InvoiceStatus.Cancelled)
            throw new BusinessRuleException("Belge zaten iptal edilmiş.");

        if (invoice.Status == InvoiceStatus.Rejected)
            throw new BusinessRuleException("Belge depo tarafından reddedilmiş; ayrıca iptal edilemez.");

        if (invoice.PaidAmount > 0 && invoice.DocumentKind != DocumentKind.CreditNote)
            throw new BusinessRuleException(
                $"Belgeye {invoice.PaidAmount:N2} tutarında tahsilat/ödeme mahsup edilmiş; önce ilgili kaydı iptal edin.");

        // Alacak dekontunda PaidAmount kaynak mahsubunu tutar; iptalde geri alınır.
        if (invoice.DocumentKind == DocumentKind.CreditNote &&
            invoice.PaidAmount > invoice.AppliedToSourceAmount)
            throw new BusinessRuleException(
                "Alacak dekontuna ek tahsilat mahsup edilmiş; önce ilgili kaydı iptal edin.");

        if (invoice.DocumentKind == DocumentKind.Waybill)
        {
            var billing = await _invoiceRepository.GetBySourceWaybillIdAsync(invoice.Id);
            if (billing != null)
                throw new BusinessRuleException(
                    $"Bu irsaliyeden {billing.InvoiceNumber} faturası oluşturulmuş; önce faturayı iptal edin.");
        }
    }

    /// <summary>
    /// Belgenin stok hareketlerini silmek yerine karşı hareket üreterek geri alır; denetim izi korunur.
    /// </summary>
    private async Task<int> ReverseStockMovementsAsync(Invoice invoice)
    {
        var movementIds = invoice.Lines
            .Where(l => l.StockMovementId.HasValue)
            .Select(l => l.StockMovementId!.Value)
            .Distinct()
            .ToList();

        // Mal iadesi iptalinde karşı hareket kategorisi orijinal iade hareketinin tersi olmalı.
        var reversalCategory = invoice.DocumentKind == DocumentKind.CreditNote && invoice.AffectsStock
            ? (invoice.Type == InvoiceType.Purchase
                ? StockMovementCategory.Purchase
                : StockMovementCategory.Sales)
            : (invoice.Type == InvoiceType.Purchase
                ? StockMovementCategory.PurchaseReturn
                : StockMovementCategory.SalesReturn);

        var count = 0;
        foreach (var movementId in movementIds)
        {
            var movement = await _movementRepository.GetByIdAsync(movementId);
            if (movement == null)
                continue;

            var product = await _productRepository.GetByIdAsync(movement.ProductId)
                ?? throw new NotFoundException($"Ürün bulunamadı: {movement.ProductId}");

            await _lotStockService.ReverseAsync(product, movement);

            var counter = new StockMovement
            {
                ProductId = movement.ProductId,
                WarehouseId = movement.WarehouseId,
                CustomerId = movement.CustomerId,
                Type = movement.Type == StockMovementType.Entry
                    ? StockMovementType.Issue
                    : StockMovementType.Entry,
                Category = reversalCategory,
                Quantity = movement.Quantity,
                UnitPrice = movement.UnitPrice,
                UnitCost = movement.UnitCost,
                TaxAmount = movement.TaxAmount,
                LineTotal = movement.LineTotal,
                Description = $"İptal: {invoice.InvoiceNumber}",
                ReversalOfStockMovementId = movement.Id,
                Lots = movement.Lots
                    .Select(l => new StockMovementLot
                    {
                        InventoryLotId = l.InventoryLotId,
                        Quantity = l.Quantity
                    })
                    .ToList()
            };

            await _movementRepository.AddAsync(counter);
            count++;
        }

        return count;
    }

    /// <summary>Belge iptal/silme sonrası kaynak sipariş durumlarını ve rezervasyonları geri alır.</summary>
    private async Task RestoreLinkedOrdersAsync(Invoice invoice, bool stockWasApplied)
    {
        await ApplySalesOrderShipmentAsync(invoice, reverse: true, reReserve: stockWasApplied);
        await ApplyPurchaseOrderReceiptAsync(invoice, reverse: true);
    }

    /// <summary>
    /// Sevk irsaliyesinin depo onayı/geri alınması sırasında siparişin fiilen çıkan
    /// miktarını, rezervasyonunu ve durumunu senkronlar.
    /// </summary>
    private async Task ApplySalesOrderShipmentAsync(
        Invoice invoice,
        bool reverse,
        bool reReserve = false)
    {
        if (invoice.Type != InvoiceType.Sales || invoice.SourceSalesOrderId is not Guid soId)
            return;

        var salesOrder = await _salesOrderRepository.GetByIdAsync(soId);
        if (salesOrder == null)
            return;

        var wasApproved = invoice.Status != InvoiceStatus.PendingWarehouse;

        foreach (var group in invoice.Lines.GroupBy(l => l.ProductId))
        {
            var quantity = group.Sum(l => l.Quantity);
            if (quantity <= 0)
                continue;

            var remaining = quantity;
            var lines = salesOrder.Lines.Where(l => l.ProductId == group.Key).ToList();
            if (lines.Count == 0)
                continue;

            if (reverse)
            {
                foreach (var line in lines)
                {
                    if (remaining <= 0) break;
                    var takeShip = Math.Min(line.ShippedQuantity, remaining);
                    line.ShippedQuantity -= takeShip;
                    if (wasApproved)
                    {
                        var takeDel = Math.Min(line.DeliveredQuantity, takeShip);
                        line.DeliveredQuantity -= takeDel;
                    }
                    remaining -= takeShip;
                }

                if (reReserve && salesOrder.WarehouseId is Guid warehouseId)
                {
                    var product = await _productRepository.GetByIdAsync(group.Key)
                        ?? throw new NotFoundException($"Ürün bulunamadı: {group.Key}");
                    await _lotStockService.ReserveAsync(product, warehouseId, quantity);
                    var toRestore = quantity;
                    foreach (var line in lines)
                    {
                        if (toRestore <= 0) break;
                        var room = Math.Max(0, line.Quantity - line.ReservedQuantity);
                        var add = Math.Min(room, toRestore);
                        line.ReservedQuantity += add;
                        toRestore -= add;
                    }
                }
            }
            else
            {
                foreach (var line in lines)
                {
                    if (remaining <= 0) break;
                    var pending = Math.Max(0, line.ShippedQuantity - line.DeliveredQuantity);
                    var take = Math.Min(pending, remaining);
                    if (take <= 0) continue;
                    line.DeliveredQuantity += take;
                    line.ReservedQuantity = Math.Max(0, line.ReservedQuantity - take);
                    remaining -= take;
                }

                if (remaining > 0)
                    throw new BusinessRuleException(
                        $"{group.First().ProductName}: sevk miktarı sipariş teslimatını aşıyor.");
            }
        }

        if (reverse && salesOrder.LastFulfilledInvoiceId == invoice.Id)
            salesOrder.LastFulfilledInvoiceId = null;

        salesOrder.Status = SalesOrderService.ResolveFulfillmentStatus(salesOrder);
    }

    /// <summary>
    /// Mal kabul belgesinin depo onayı/geri alınması sırasında siparişin fiilen teslim alınan
    /// miktarını ve durumunu senkronlar. Stok girmeden sipariş "Teslim alındı" olmaz.
    /// </summary>
    private async Task ApplyPurchaseOrderReceiptAsync(
        Invoice invoice,
        bool reverse,
        IReadOnlyDictionary<Guid, int>? documentedQuantities = null)
    {
        if (invoice.Type != InvoiceType.Purchase || invoice.SourcePurchaseOrderId is not Guid poId)
            return;

        var purchaseOrder = await _purchaseOrderRepository.GetByIdAsync(poId);
        if (purchaseOrder == null)
            return;

        var wasApproved = invoice.Status != InvoiceStatus.PendingWarehouse;

        foreach (var group in invoice.Lines.GroupBy(l => l.ProductId))
        {
            var poLine = purchaseOrder.Lines.FirstOrDefault(l => l.ProductId == group.Key);
            if (poLine == null)
                continue;

            var quantity = group.Sum(l => l.Quantity);
            if (reverse)
            {
                var documented = group.Sum(l => documentedQuantities is not null &&
                    documentedQuantities.TryGetValue(l.Id, out var q) ? q : l.Quantity);
                poLine.ShippedQuantity = Math.Max(0, poLine.ShippedQuantity - documented);
                if (wasApproved)
                    poLine.ReceivedQuantity = Math.Max(0, poLine.ReceivedQuantity - quantity);
            }
            else
            {
                // Eksik/fazla kabulde sevk edilmiş sayılan miktar da fiili kabule çekilir;
                // aksi halde sipariş kalıcı olarak "depo onayı bekliyor" görünür.
                var documented = group.Sum(l => documentedQuantities is not null &&
                    documentedQuantities.TryGetValue(l.Id, out var q) ? q : l.Quantity);
                if (poLine.ReceivedQuantity + quantity > poLine.Quantity)
                    throw new BusinessRuleException(
                        $"{group.First().ProductName}: kabul miktarı sipariş miktarını aşıyor " +
                        $"(sipariş {poLine.Quantity}, önceki kabul {poLine.ReceivedQuantity}, bu kabul {quantity}).");

                poLine.ShippedQuantity = Math.Max(0, poLine.ShippedQuantity - documented + quantity);
                poLine.ReceivedQuantity += quantity;
            }
        }

        if (reverse && purchaseOrder.LastReceivedInvoiceId == invoice.Id)
            purchaseOrder.LastReceivedInvoiceId = null;

        purchaseOrder.Status = PurchaseOrderService.ResolveReceiptStatus(purchaseOrder);
    }

    private static InvoiceDto MapToDto(Invoice i) => new()
    {
        Id = i.Id,
        InvoiceNumber = i.InvoiceNumber,
        ExternalInvoiceNumber = i.ExternalInvoiceNumber,
        CustomerId = i.CustomerId,
        CustomerName = i.Customer?.Name ?? "Bilinmiyor",
        Type = i.Type,
        DocumentKind = i.DocumentKind,
        Status = i.Status,
        IssueDate = i.IssueDate,
        DueDate = i.DueDate,
        MatchStatus = i.MatchStatus,
        MatchNote = i.MatchNote,
        MatchOverrideReason = i.MatchOverrideReason,
        MatchedAt = i.MatchedAt,
        SourcePurchaseOrderId = i.SourcePurchaseOrderId,
        SourcePurchaseOrderNumber = i.SourcePurchaseOrder?.OrderNumber,
        SourceSalesOrderId = i.SourceSalesOrderId,
        SourceSalesOrderNumber = i.SourceSalesOrder?.OrderNumber,
        SourceInvoiceId = i.SourceInvoiceId,
        SourceInvoiceNumber = i.SourceInvoice?.InvoiceNumber,
        AppliedToSourceAmount = i.AppliedToSourceAmount,
        AffectsStock = i.AffectsStock,
        SubTotal = i.SubTotal,
        TaxTotal = i.TaxTotal,
        GrandTotal = i.GrandTotal,
        PaidAmount = i.PaidAmount,
        RemainingAmount = i.RemainingAmount,
        Description = i.Description,
        SourceWaybillId = i.SourceWaybillId,
        SourceWaybillNumber = i.SourceWaybill?.InvoiceNumber,
        CancelledAt = i.CancelledAt,
        CancellationReason = i.CancellationReason,
        CreatedAt = i.CreatedAt,
        Lines = i.Lines.Select(l => new InvoiceLineDto
        {
            Id = l.Id,
            StockMovementId = l.StockMovementId,
            ProductId = l.ProductId,
            ProductName = l.ProductName,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            OrderedUnitPrice = l.OrderedUnitPrice,
            Taxes = l.Taxes.Select(t => new AppliedTaxDto
            {
                TaxDefinitionId = t.TaxDefinitionId,
                TaxName = t.TaxName,
                TaxCode = t.TaxCode,
                CalculationType = t.CalculationType,
                AppliedValue = t.AppliedValue,
                TaxAmount = t.TaxAmount
            }).ToList(),
            TaxAmount = l.TaxAmount,
            LineTotal = l.LineTotal
        }).ToList()
    };
}
