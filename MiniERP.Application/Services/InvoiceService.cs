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

    public async Task UpdateStatusAsync(Guid id, UpdateInvoiceStatusDto dto)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);
        if (invoice == null)
            throw new NotFoundException("Fatura bulunamadı.");

        if (dto.Status == invoice.Status)
            return;

        // Tahsilat kaydı olan faturanın mali durumu elle değiştirilemez; kaynak tahsilat/ödeme belgesidir.
        if (invoice.PaidAmount > 0)
            throw new BusinessRuleException(
                invoice.RemainingAmount > 0
                    ? $"Faturada kısmi tahsilat var (kalan {invoice.RemainingAmount:N2}). " +
                      "Durum, kalan tutar tahsil edildiğinde otomatik güncellenir."
                    : "Fatura tahsilat kaydıyla kapatılmış; durumu elle değiştirilemez.");

        var allowed =
            invoice.Status == InvoiceStatus.Issued &&
            dto.Status == InvoiceStatus.Paid &&
            invoice.DocumentKind == DocumentKind.Invoice;

        if (!allowed)
            throw new BusinessRuleException(
                "Geçersiz durum geçişi. Elle yalnızca kesilmiş (Issued) faturalar Ödendi (Paid) yapılabilir; " +
                "depo onayı veya stok geri alma bu uçtan yapılamaz.");

        invoice.Status = dto.Status;
        await _auditService.LogAsync(
            AuditActions.StatusChanged,
            AuditEntityTypes.Invoice,
            invoice.Id,
            invoice.InvoiceNumber,
            $"Belge durumu güncellendi: {dto.Status}");
        await _invoiceRepository.SaveChangesAsync();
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

        var category = invoice.Type == InvoiceType.Purchase
            ? StockMovementCategory.Purchase
            : StockMovementCategory.Sales;
        var movementType = invoice.Type == InvoiceType.Purchase
            ? StockMovementType.Entry
            : StockMovementType.Issue;

        var lotByLine = (dto?.LineLots ?? new List<ApproveWarehouseLineLotDto>())
            .GroupBy(l => l.InvoiceLineId)
            .ToDictionary(g => g.Key, g => g.First());

        SalesOrder? linkedOrder = null;
        if (invoice.Type == InvoiceType.Sales)
            linkedOrder = await _salesOrderRepository.GetByFulfilledInvoiceIdAsync(invoice.Id);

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

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            foreach (var line in invoice.Lines)
            {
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

            if (linkedOrder != null)
            {
                foreach (var orderLine in linkedOrder.Lines)
                    orderLine.ReservedQuantity = 0;
            }

            invoice.Status = InvoiceStatus.Issued;
            await _auditService.LogAsync(
                AuditActions.Approved,
                AuditEntityTypes.Invoice,
                invoice.Id,
                invoice.InvoiceNumber,
                consumeReservation
                    ? "Depo onayı verildi; stok düşüldü ve sipariş rezervasyonu kapatıldı."
                    : "Depo onayı verildi; stok hareketleri uygulandı.");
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

    public async Task<InvoiceDto> CreateInvoiceFromWaybillAsync(Guid waybillId)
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
            externalNumber = string.IsNullOrWhiteSpace(waybill.ExternalInvoiceNumber)
                ? waybill.InvoiceNumber
                : waybill.ExternalInvoiceNumber.Trim();

            if (await _invoiceRepository.ExternalNumberExistsAsync(
                    waybill.CustomerId, externalNumber, DocumentKind.Invoice))
            {
                externalNumber = $"{waybill.InvoiceNumber}-FAT";
            }
        }

        var invoice = new Invoice
        {
            InvoiceNumber = await _documentNumbers.NextAsync(numberPrefix),
            ExternalInvoiceNumber = externalNumber,
            CustomerId = waybill.CustomerId,
            Type = waybill.Type,
            DocumentKind = DocumentKind.Invoice,
            Status = InvoiceStatus.Issued,
            IssueDate = DateTime.UtcNow,
            Description = string.IsNullOrWhiteSpace(waybill.Description)
                ? $"İrsaliye {waybill.InvoiceNumber} üzerinden faturalandırıldı."
                : waybill.Description,
            SourceWaybillId = waybill.Id,
            SubTotal = waybill.SubTotal,
            TaxTotal = waybill.TaxTotal,
            GrandTotal = waybill.GrandTotal,
            Lines = waybill.Lines.Select(l => new InvoiceLine
            {
                ProductId = l.ProductId,
                ProductName = l.ProductName,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                TaxAmount = l.TaxAmount,
                LineTotal = l.LineTotal,
                Taxes = l.Taxes.Select(t => new InvoiceLineTax
                {
                    TaxDefinitionId = t.TaxDefinitionId,
                    TaxName = t.TaxName,
                    TaxCode = t.TaxCode,
                    CalculationType = t.CalculationType,
                    AppliedValue = t.AppliedValue,
                    TaxAmount = t.TaxAmount
                }).ToList()
            }).ToList()
        };

        await _invoiceRepository.AddAsync(invoice);
        await _auditService.LogAsync(
            AuditActions.Created,
            AuditEntityTypes.Invoice,
            invoice.Id,
            invoice.InvoiceNumber,
            $"{(isPurchase ? "Alış" : "Satış")} irsaliyesi {waybill.InvoiceNumber} üzerinden fatura oluşturuldu.");
        await _unitOfWork.SaveChangesAsync();

        var refreshed = await _invoiceRepository.GetByIdAsync(invoice.Id);
        return MapToDto(refreshed ?? invoice);
    }

    public async Task DeleteAsync(Guid id)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id);
        if (invoice == null)
            throw new NotFoundException("Fatura bulunamadı.");

        if (invoice.Status == InvoiceStatus.Paid)
            throw new BusinessRuleException("Ödenmiş fatura silinemez.");

        if (invoice.PaidAmount > 0)
            throw new BusinessRuleException("Faturaya mahsup edilmiş tahsilat/ödeme var; önce ilgili kaydı silin.");

        if (invoice.DocumentKind == DocumentKind.Waybill)
        {
            var billing = await _invoiceRepository.GetBySourceWaybillIdAsync(id);
            if (billing != null)
                throw new BusinessRuleException("Bu irsaliyeden fatura oluşturulmuş; önce faturayı silin.");
        }

        var movementIds = invoice.Lines
            .Where(l => l.StockMovementId.HasValue)
            .Select(l => l.StockMovementId!.Value)
            .Distinct()
            .ToList();

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var linkedOrder = await _salesOrderRepository.GetByFulfilledInvoiceIdAsync(invoice.Id);

            foreach (var movementId in movementIds)
            {
                var movement = await _movementRepository.GetByIdAsync(movementId);
                if (movement == null)
                    continue;

                var product = await _productRepository.GetByIdAsync(movement.ProductId);
                if (product == null)
                    throw new NotFoundException($"Ürün bulunamadı: {movement.ProductId}");

                await _lotStockService.ReverseAsync(product, movement);
                _movementRepository.Delete(movement);
            }

            if (linkedOrder != null)
            {
                linkedOrder.FulfilledInvoiceId = null;
                linkedOrder.Status = SalesOrderStatus.Confirmed;

                // Depo onayı sonrası silindiyse rezervasyon tüketilmişti → yeniden rezerve et
                if (movementIds.Count > 0 && linkedOrder.WarehouseId is Guid whId)
                {
                    var byProduct = linkedOrder.Lines
                        .GroupBy(l => l.ProductId)
                        .Select(g => new { ProductId = g.Key, Qty = g.Sum(x => x.Quantity) });

                    foreach (var group in byProduct)
                    {
                        var product = await _productRepository.GetByIdAsync(group.ProductId)
                            ?? throw new NotFoundException($"Ürün bulunamadı: {group.ProductId}");
                        await _lotStockService.ReserveAsync(product, whId, group.Qty);
                    }

                    foreach (var line in linkedOrder.Lines)
                        line.ReservedQuantity = line.Quantity;
                }
            }

            if (invoice.SourcePurchaseOrderId is Guid poId)
            {
                var purchaseOrder = await _purchaseOrderRepository.GetByIdAsync(poId);
                if (purchaseOrder != null)
                {
                    foreach (var invLine in invoice.Lines)
                    {
                        var poLine = purchaseOrder.Lines.FirstOrDefault(l => l.ProductId == invLine.ProductId);
                        if (poLine == null)
                            continue;
                        poLine.ReceivedQuantity = Math.Max(0, poLine.ReceivedQuantity - invLine.Quantity);
                    }

                    if (purchaseOrder.LastReceivedInvoiceId == invoice.Id)
                        purchaseOrder.LastReceivedInvoiceId = null;

                    purchaseOrder.Status = purchaseOrder.Lines.Any(l => l.ReceivedQuantity > 0)
                        ? (purchaseOrder.Lines.All(l => l.ReceivedQuantity >= l.Quantity)
                            ? PurchaseOrderStatus.Received
                            : PurchaseOrderStatus.PartiallyReceived)
                        : PurchaseOrderStatus.Confirmed;
                }
            }

            _invoiceRepository.Delete(invoice);
            await _auditService.LogAsync(
                AuditActions.Deleted,
                AuditEntityTypes.Invoice,
                invoice.Id,
                invoice.InvoiceNumber,
                linkedOrder != null
                    ? "Sevk irsaliyesi silindi; sipariş onaylıya alındı."
                    : invoice.SourcePurchaseOrderId.HasValue
                        ? "Mal kabul irsaliyesi silindi; PO kabul miktarı geri alındı."
                        : "Belge silindi; ilişkili stok hareketleri geri alındı.");
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }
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
        SubTotal = i.SubTotal,
        TaxTotal = i.TaxTotal,
        GrandTotal = i.GrandTotal,
        PaidAmount = i.PaidAmount,
        RemainingAmount = i.RemainingAmount,
        Description = i.Description,
        SourceWaybillId = i.SourceWaybillId,
        SourceWaybillNumber = i.SourceWaybill?.InvoiceNumber,
        CreatedAt = i.CreatedAt,
        Lines = i.Lines.Select(l => new InvoiceLineDto
        {
            Id = l.Id,
            StockMovementId = l.StockMovementId,
            ProductId = l.ProductId,
            ProductName = l.ProductName,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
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
