using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.PurchaseOrder;
using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Application.DTOs.TradeDocument;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class PurchaseOrderService : IPurchaseOrderService
{
    private readonly IPurchaseOrderRepository _orderRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IProductRepository _productRepository;
    private readonly ITradeDocumentService _tradeDocumentService;
    private readonly IDocumentNumberService _documentNumbers;
    private readonly IAuditService _auditService;
    private readonly IWarehouseService _warehouseService;
    private readonly ITaxDefaultsService _taxDefaults;
    private readonly IUnitOfWork _unitOfWork;

    public PurchaseOrderService(
        IPurchaseOrderRepository orderRepository,
        ICustomerRepository customerRepository,
        IProductRepository productRepository,
        ITradeDocumentService tradeDocumentService,
        IDocumentNumberService documentNumbers,
        IAuditService auditService,
        IWarehouseService warehouseService,
        ITaxDefaultsService taxDefaults,
        IUnitOfWork unitOfWork)
    {
        _taxDefaults = taxDefaults;
        _orderRepository = orderRepository;
        _customerRepository = customerRepository;
        _productRepository = productRepository;
        _tradeDocumentService = tradeDocumentService;
        _documentNumbers = documentNumbers;
        _auditService = auditService;
        _warehouseService = warehouseService;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<PurchaseOrderDto>> GetAllAsync()
    {
        var orders = await _orderRepository.GetAllAsync();
        var taxes = await _taxDefaults.GetDefaultDefinitionsAsync(TaxApplicability.Purchase);
        return orders.Select(o => MapToDto(o, taxes)).ToList();
    }

    public async Task<PurchaseOrderDto?> GetByIdAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null)
            return null;

        var taxes = await _taxDefaults.GetDefaultDefinitionsAsync(TaxApplicability.Purchase);
        return MapToDto(order, taxes);
    }

    public async Task<PurchaseOrderDto> CreateAsync(CreatePurchaseOrderDto dto)
    {
        await ValidateSupplierAsync(dto.SupplierId);
        EnsurePaymentTermDays(dto.PaymentTermDays);
        var supplier = await _customerRepository.GetByIdAsync(dto.SupplierId)
            ?? throw new NotFoundException("Tedarikçi bulunamadı.");
        var lines = await BuildLinesAsync(dto.Lines);
        Guid? warehouseId = null;
        if (dto.WarehouseId.HasValue)
            warehouseId = await _warehouseService.ResolveWarehouseIdAsync(dto.WarehouseId);

        var order = new PurchaseOrder
        {
            OrderNumber = await _documentNumbers.NextAsync(DocumentTypes.PurchaseOrder),
            SupplierId = dto.SupplierId,
            OrderDate = dto.OrderDate?.ToUniversalTime() ?? DateTime.UtcNow,
            RequestedDeliveryDate = dto.RequestedDeliveryDate?.ToUniversalTime(),
            PaymentTermDays = dto.PaymentTermDays ?? supplier.DefaultPaymentTermDays,
            Status = PurchaseOrderStatus.Draft,
            Description = dto.Description,
            WarehouseId = warehouseId,
            Lines = lines
        };

        await _orderRepository.AddAsync(order);
        await _auditService.LogAsync(
            AuditActions.Created,
            AuditEntityTypes.PurchaseOrder,
            order.Id,
            order.OrderNumber,
            "Satın alma siparişi oluşturuldu.");
        await _unitOfWork.SaveChangesAsync();

        return await GetByIdAsync(order.Id)
            ?? throw new NotFoundException("Sipariş oluşturulamadı.");
    }

    public async Task<PurchaseOrderDto> UpdateAsync(Guid id, UpdatePurchaseOrderDto dto)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status != PurchaseOrderStatus.Draft)
            throw new BusinessRuleException("Yalnızca taslak siparişler güncellenebilir.");

        await ValidateSupplierAsync(dto.SupplierId);
        EnsurePaymentTermDays(dto.PaymentTermDays);
        var lines = await BuildLinesAsync(dto.Lines);

        order.SupplierId = dto.SupplierId;
        order.OrderDate = dto.OrderDate.ToUniversalTime();
        order.RequestedDeliveryDate = dto.RequestedDeliveryDate?.ToUniversalTime();
        order.PaymentTermDays = dto.PaymentTermDays;
        order.Description = dto.Description;
        order.WarehouseId = dto.WarehouseId.HasValue
            ? await _warehouseService.ResolveWarehouseIdAsync(dto.WarehouseId)
            : null;

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            _orderRepository.RemoveLines(order.Lines.ToList());
            order.Lines.Clear();
            await _unitOfWork.SaveChangesAsync();

            foreach (var line in lines)
            {
                line.PurchaseOrderId = order.Id;
                order.Lines.Add(line);
            }

            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        return await GetByIdAsync(order.Id)
            ?? throw new NotFoundException("Sipariş güncellenemedi.");
    }

    public async Task DeleteAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status != PurchaseOrderStatus.Draft)
            throw new BusinessRuleException("Yalnızca taslak siparişler silinebilir.");

        _orderRepository.Remove(order);
        await _auditService.LogAsync(
            AuditActions.Deleted,
            AuditEntityTypes.PurchaseOrder,
            order.Id,
            order.OrderNumber,
            "Taslak satın alma siparişi silindi.");
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<PurchaseOrderDto> ConfirmAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status != PurchaseOrderStatus.Draft)
            throw new BusinessRuleException("Yalnızca taslak siparişler onaylanabilir.");
        if (order.Lines.Count == 0)
            throw new BusinessRuleException("Siparişte en az bir satır olmalıdır.");

        if (order.WarehouseId.HasValue)
            order.WarehouseId = await _warehouseService.ResolveWarehouseIdAsync(order.WarehouseId);
        else
            order.WarehouseId = await _warehouseService.ResolveWarehouseIdAsync(null);

        order.Status = PurchaseOrderStatus.Confirmed;
        await _auditService.LogAsync(
            AuditActions.Confirmed,
            AuditEntityTypes.PurchaseOrder,
            order.Id,
            order.OrderNumber,
            "Satın alma siparişi onaylandı.");
        await _unitOfWork.SaveChangesAsync();

        return await GetByIdAsync(order.Id) ?? MapToDto(order);
    }

    public async Task<PurchaseOrderDto> CancelAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status == PurchaseOrderStatus.Cancelled)
            throw new BusinessRuleException("Sipariş zaten iptal edilmiş.");
        if (order.Status == PurchaseOrderStatus.Received)
            throw new BusinessRuleException("Tamamı kabul edilmiş sipariş iptal edilemez.");
        if (order.Lines.Any(l => l.ShippedQuantity > 0))
            throw new BusinessRuleException(
                "Mal kabul belgesi oluşturulmuş sipariş iptal edilemez. Önce ilgili irsaliyeyi iptal edin.");

        order.Status = PurchaseOrderStatus.Cancelled;
        await _auditService.LogAsync(
            AuditActions.Cancelled,
            AuditEntityTypes.PurchaseOrder,
            order.Id,
            order.OrderNumber,
            "Satın alma siparişi iptal edildi.");
        await _unitOfWork.SaveChangesAsync();

        return await GetByIdAsync(order.Id) ?? MapToDto(order);
    }

    public async Task<PurchaseOrderDto> ReceiveAsync(Guid id, ReceivePurchaseOrderDto dto)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status is not (PurchaseOrderStatus.Confirmed
            or PurchaseOrderStatus.PartiallyReceived
            or PurchaseOrderStatus.AwaitingWarehouse))
            throw new BusinessRuleException("Yalnızca onaylı veya kabul sürecindeki siparişlerde mal kabul yapılabilir.");

        var receivePlan = BuildReceivePlan(order, dto.Lines);
        if (receivePlan.Count == 0)
            throw new BusinessRuleException("Kabul edilecek miktar yok.");

        if (string.IsNullOrWhiteSpace(dto.ExternalDocumentNumber))
            throw new BusinessRuleException("Mal kabul için tedarikçi irsaliye numarası zorunludur.");

        var external = dto.ExternalDocumentNumber.Trim();
        // Siparişte vergi seçimi yok; belgeye tenant'ın varsayılan alış vergileri taşınır.
        var defaultTaxes = await _taxDefaults.GetDefaultSelectionAsync(TaxApplicability.Purchase);

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var document = await _tradeDocumentService.CreatePurchaseDocumentAsync(new CreatePurchaseDocumentDto
            {
                SupplierId = order.SupplierId,
                DocumentKind = DocumentKind.Waybill,
                ExternalDocumentNumber = external,
                IssueDate = DateTime.UtcNow,
                Description = string.IsNullOrWhiteSpace(dto.Description)
                    ? (string.IsNullOrWhiteSpace(order.Description)
                        ? $"PO {order.OrderNumber} mal kabul"
                        : $"PO {order.OrderNumber}: {order.Description}")
                    : dto.Description,
                SourcePurchaseOrderId = order.Id,
                PaymentTermDays = order.PaymentTermDays,
                Lines = receivePlan.Select(x => new CreateTradeDocumentLineDto
                {
                    ProductId = x.Line.ProductId,
                    Quantity = x.Qty,
                    UnitPrice = x.Line.UnitPrice,
                    Taxes = defaultTaxes.Select(t => new SelectedTaxDto
                    {
                        TaxDefinitionId = t.TaxDefinitionId,
                        Value = t.Value
                    }).ToList()
                }).ToList()
            });

            // Stok yalnızca depo onayında girer; burada yalnızca "belgeye alındı" bilgisi işlenir.
            foreach (var item in receivePlan)
                item.Line.ShippedQuantity += item.Qty;

            order.LastReceivedInvoiceId = document.InvoiceId;
            order.Status = ResolveReceiptStatus(order);

            await _auditService.LogAsync(
                AuditActions.Received,
                AuditEntityTypes.PurchaseOrder,
                order.Id,
                order.OrderNumber,
                $"Mal kabul belgesi → {document.InvoiceNumber} (tedarikçi irsaliye {external}, depo onayı bekliyor)");
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        return await GetByIdAsync(order.Id)
            ?? throw new NotFoundException("Sipariş mal kabul sonrası okunamadı.");
    }

    /// <summary>
    /// Sipariş durumu fiziksel gerçeği izler: "Teslim alındı" yalnızca depo onayı sonrası oluşur.
    /// </summary>
    public static PurchaseOrderStatus ResolveReceiptStatus(PurchaseOrder order)
    {
        if (order.Lines.Count > 0 && order.Lines.All(l => l.ReceivedQuantity >= l.Quantity))
            return PurchaseOrderStatus.Received;
        if (order.Lines.Any(l => l.PendingWarehouseQuantity > 0))
            return PurchaseOrderStatus.AwaitingWarehouse;
        if (order.Lines.Any(l => l.ReceivedQuantity > 0))
            return PurchaseOrderStatus.PartiallyReceived;
        return PurchaseOrderStatus.Confirmed;
    }

    private static List<(PurchaseOrderLine Line, int Qty)> BuildReceivePlan(
        PurchaseOrder order,
        List<ReceivePurchaseOrderLineDto>? requested)
    {
        var plan = new List<(PurchaseOrderLine Line, int Qty)>();

        if (requested == null || requested.Count == 0)
        {
            foreach (var line in order.Lines.Where(l => l.RemainingQuantity > 0))
                plan.Add((line, line.RemainingQuantity));
            return plan;
        }

        var grouped = requested
            .GroupBy(r => r.ProductId)
            .Select(g => new { ProductId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        foreach (var req in grouped)
        {
            if (req.Quantity <= 0)
                throw new BusinessRuleException("Kabul miktarı 0'dan büyük olmalıdır.");

            var line = order.Lines.FirstOrDefault(l => l.ProductId == req.ProductId)
                ?? throw new BusinessRuleException($"Siparişte ürün yok: {req.ProductId}");

            if (req.Quantity > line.RemainingQuantity)
                throw new BusinessRuleException(
                    $"Kabul miktarı kalanı aşıyor: {line.Product?.Name ?? line.ProductId.ToString()} (Kalan: {line.RemainingQuantity})");

            plan.Add((line, req.Quantity));
        }

        return plan;
    }

    private async Task ValidateSupplierAsync(Guid supplierId)
    {
        var supplier = await _customerRepository.GetByIdAsync(supplierId)
            ?? throw new NotFoundException("Tedarikçi bulunamadı.");
        if (!CustomerRolePolicy.CanSupply(supplier.Type))
            throw new BusinessRuleException("Seçilen cari bir tedarikçi değil.");
    }

    private static void EnsurePaymentTermDays(int? days)
    {
        if (days is < 0 or > 3650)
            throw new BusinessRuleException("Vade günü 0–3650 aralığında olmalıdır.");
    }

    private async Task<List<PurchaseOrderLine>> BuildLinesAsync(List<UpsertPurchaseOrderLineDto> lineDtos)
    {
        if (lineDtos == null || lineDtos.Count == 0)
            throw new BusinessRuleException("Sipariş en az bir satır içermelidir.");

        var lines = new List<PurchaseOrderLine>();
        foreach (var lineDto in lineDtos)
        {
            if (lineDto.Quantity <= 0)
                throw new BusinessRuleException("Miktar 0'dan büyük olmalıdır.");
            if (lineDto.UnitPrice < 0)
                throw new BusinessRuleException("Birim fiyat negatif olamaz.");

            var product = await _productRepository.GetByIdAsync(lineDto.ProductId)
                ?? throw new NotFoundException($"Ürün bulunamadı: {lineDto.ProductId}");

            if (product.Variants.Count > 0)
                throw new BusinessRuleException(
                    $"'{product.Name}' varyantlı ana üründür. Siparişe varyant seçiniz.");

            lines.Add(new PurchaseOrderLine
            {
                ProductId = product.Id,
                Quantity = lineDto.Quantity,
                UnitPrice = lineDto.UnitPrice
            });
        }

        return lines;
    }

    private static PurchaseOrderDto MapToDto(
        PurchaseOrder order,
        IReadOnlyList<TaxDefinition> defaultTaxes)
    {
        var dto = MapToDto(order);
        dto.SubTotal = dto.Lines.Sum(l => l.LineTotal);
        dto.TaxTotal = OrderTaxHelper.EstimateTax(dto.SubTotal, defaultTaxes);
        dto.GrandTotal = dto.SubTotal + dto.TaxTotal;
        return dto;
    }

    private static PurchaseOrderDto MapToDto(PurchaseOrder order) => new()
    {
        Id = order.Id,
        OrderNumber = order.OrderNumber,
        SupplierId = order.SupplierId,
        SupplierName = order.Supplier?.Name ?? "Bilinmiyor",
        OrderDate = order.OrderDate,
        RequestedDeliveryDate = order.RequestedDeliveryDate,
        PaymentTermDays = order.PaymentTermDays,
        Status = order.Status,
        Description = order.Description,
        WarehouseId = order.WarehouseId,
        WarehouseName = order.Warehouse?.Name,
        LastReceivedInvoiceId = order.LastReceivedInvoiceId,
        LastReceivedInvoiceNumber = order.LastReceivedInvoice?.InvoiceNumber,
        Lines = order.Lines.Select(l => new PurchaseOrderLineDto
        {
            Id = l.Id,
            ProductId = l.ProductId,
            ProductName = l.Product?.Name ?? "Bilinmiyor",
            Sku = l.Product?.Sku ?? "",
            Quantity = l.Quantity,
            ShippedQuantity = l.ShippedQuantity,
            ReceivedQuantity = l.ReceivedQuantity,
            PendingWarehouseQuantity = l.PendingWarehouseQuantity,
            RemainingQuantity = l.RemainingQuantity,
            UnitPrice = l.UnitPrice,
            LineTotal = l.Quantity * l.UnitPrice
        }).ToList()
    };
}
