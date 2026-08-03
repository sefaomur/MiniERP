using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.SalesOrder;
using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Application.DTOs.TradeDocument;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class SalesOrderService : ISalesOrderService
{
    private readonly ISalesOrderRepository _orderRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IProductRepository _productRepository;
    private readonly IBomRepository _bomRepository;
    private readonly IProductStockRepository _stockRepository;
    private readonly ITradeDocumentService _tradeDocumentService;
    private readonly IDocumentNumberService _documentNumbers;
    private readonly IAuditService _auditService;
    private readonly IWarehouseService _warehouseService;
    private readonly ILotStockService _lotStockService;
    private readonly ITaxDefaultsService _taxDefaults;
    private readonly IUnitOfWork _unitOfWork;

    public SalesOrderService(
        ISalesOrderRepository orderRepository,
        ICustomerRepository customerRepository,
        IProductRepository productRepository,
        IBomRepository bomRepository,
        IProductStockRepository stockRepository,
        ITradeDocumentService tradeDocumentService,
        IDocumentNumberService documentNumbers,
        IAuditService auditService,
        IWarehouseService warehouseService,
        ILotStockService lotStockService,
        ITaxDefaultsService taxDefaults,
        IUnitOfWork unitOfWork)
    {
        _taxDefaults = taxDefaults;
        _orderRepository = orderRepository;
        _customerRepository = customerRepository;
        _productRepository = productRepository;
        _bomRepository = bomRepository;
        _stockRepository = stockRepository;
        _tradeDocumentService = tradeDocumentService;
        _documentNumbers = documentNumbers;
        _auditService = auditService;
        _warehouseService = warehouseService;
        _lotStockService = lotStockService;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<SalesOrderDto>> GetAllAsync()
    {
        var orders = await _orderRepository.GetAllAsync();
        var taxes = await _taxDefaults.GetDefaultDefinitionsAsync(TaxApplicability.Sales);
        return orders.Select(o => MapToDto(o, taxes)).ToList();
    }

    public async Task<SalesOrderDto?> GetByIdAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null)
            return null;

        var taxes = await _taxDefaults.GetDefaultDefinitionsAsync(TaxApplicability.Sales);
        return MapToDto(order, taxes);
    }

    public async Task<SalesOrderDto> CreateAsync(CreateSalesOrderDto dto)
    {
        var customer = await _customerRepository.GetByIdAsync(dto.CustomerId)
            ?? throw new NotFoundException("Cari bulunamadı.");
        if (!CustomerRolePolicy.CanBuy(customer.Type))
            throw new BusinessRuleException("Seçilen cari bir müşteri değil.");
        EnsurePaymentTermDays(dto.PaymentTermDays);
        var lines = await BuildLinesAsync(dto.Lines);
        Guid? warehouseId = null;
        if (dto.WarehouseId.HasValue)
            warehouseId = await _warehouseService.ResolveWarehouseIdAsync(dto.WarehouseId);

        var order = new SalesOrder
        {
            OrderNumber = await _documentNumbers.NextAsync(DocumentTypes.SalesOrder),
            CustomerId = dto.CustomerId,
            OrderDate = dto.OrderDate?.ToUniversalTime() ?? DateTime.UtcNow,
            RequestedDeliveryDate = dto.RequestedDeliveryDate?.ToUniversalTime(),
            PaymentTermDays = dto.PaymentTermDays ?? customer.DefaultPaymentTermDays,
            Status = SalesOrderStatus.Draft,
            Description = dto.Description,
            WarehouseId = warehouseId,
            Lines = lines
        };

        await _orderRepository.AddAsync(order);
        await _auditService.LogAsync(
            AuditActions.Created,
            AuditEntityTypes.SalesOrder,
            order.Id,
            order.OrderNumber,
            "Satış siparişi oluşturuldu.");
        await _unitOfWork.SaveChangesAsync();

        return await GetByIdAsync(order.Id)
            ?? throw new NotFoundException("Sipariş oluşturulamadı.");
    }

    public async Task<SalesOrderDto> UpdateAsync(Guid id, UpdateSalesOrderDto dto)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status != SalesOrderStatus.Draft)
            throw new BusinessRuleException("Yalnızca taslak siparişler güncellenebilir.");

        await ValidateCustomerAsync(dto.CustomerId);
        EnsurePaymentTermDays(dto.PaymentTermDays);
        var lines = await BuildLinesAsync(dto.Lines);

        order.CustomerId = dto.CustomerId;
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
                line.SalesOrderId = order.Id;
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

        if (order.Status != SalesOrderStatus.Draft)
            throw new BusinessRuleException("Yalnızca taslak siparişler silinebilir.");

        _orderRepository.Remove(order);
        await _auditService.LogAsync(
            AuditActions.Deleted,
            AuditEntityTypes.SalesOrder,
            order.Id,
            order.OrderNumber,
            "Taslak satış siparişi silindi.");
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<SalesOrderDto> ConfirmAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status != SalesOrderStatus.Draft)
            throw new BusinessRuleException("Yalnızca taslak siparişler onaylanabilir.");
        if (order.Lines.Count == 0)
            throw new BusinessRuleException("Siparişte en az bir satır olmalıdır.");

        var warehouseId = await _warehouseService.ResolveWarehouseIdAsync(order.WarehouseId);

        // Aynı ürün birden fazla satırdaysa ATP'yi toplam talep üzerinden kontrol et
        var demandByProduct = order.Lines
            .GroupBy(l => l.ProductId)
            .Select(g => new { ProductId = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToList();

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            foreach (var demand in demandByProduct)
            {
                var product = await _productRepository.GetByIdAsync(demand.ProductId)
                    ?? throw new NotFoundException($"Ürün bulunamadı: {demand.ProductId}");
                await _lotStockService.ReserveAsync(product, warehouseId, demand.Qty);
            }

            foreach (var line in order.Lines)
                line.ReservedQuantity = line.Quantity;

            order.WarehouseId = warehouseId;
            order.Status = SalesOrderStatus.Confirmed;
            await _auditService.LogAsync(
                AuditActions.Confirmed,
                AuditEntityTypes.SalesOrder,
                order.Id,
                order.OrderNumber,
                "Satış siparişi onaylandı; stok rezerve edildi.");
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        return await GetByIdAsync(order.Id) ?? MapToDto(order);
    }

    public async Task<SalesOrderDto> CancelAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status == SalesOrderStatus.Cancelled)
            throw new BusinessRuleException("Sipariş zaten iptal edilmiş.");
        if (order.Status == SalesOrderStatus.Fulfilled)
            throw new BusinessRuleException("Sevk edilmiş sipariş iptal edilemez. Önce sevk irsaliyesini iptal edin.");
        if (order.Status is SalesOrderStatus.Shipping or SalesOrderStatus.PartiallyFulfilled
            || order.Lines.Any(l => l.ShippedQuantity > 0))
            throw new BusinessRuleException(
                "Sevk irsaliyesi kesilmiş sipariş iptal edilemez. Önce ilgili irsaliyeleri iptal edin.");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            await ReleaseOrderReservationsAsync(order);
            order.Status = SalesOrderStatus.Cancelled;
            await _auditService.LogAsync(
                AuditActions.Cancelled,
                AuditEntityTypes.SalesOrder,
                order.Id,
                order.OrderNumber,
                "Satış siparişi iptal edildi; rezervasyon serbest bırakıldı.");
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        return await GetByIdAsync(order.Id) ?? MapToDto(order);
    }

    public async Task<SalesOrderDto> FulfillAsync(Guid id, FulfillSalesOrderDto? dto = null)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status is not (SalesOrderStatus.Confirmed
            or SalesOrderStatus.PartiallyFulfilled
            or SalesOrderStatus.Shipping))
            throw new BusinessRuleException(
                "Yalnızca onaylı veya kısmi sevk sürecindeki siparişler sevk edilebilir.");

        var fulfillPlan = BuildFulfillPlan(order, dto?.Lines);
        if (fulfillPlan.Count == 0)
            throw new BusinessRuleException("Sevk edilecek miktar yok.");

        // Siparişte vergi seçimi yok; belgeye tenant'ın varsayılan satış vergileri taşınır.
        var defaultTaxes = await _taxDefaults.GetDefaultSelectionAsync(TaxApplicability.Sales);

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var document = await _tradeDocumentService.CreateSalesDocumentAsync(new CreateSalesDocumentDto
            {
                CustomerId = order.CustomerId,
                DocumentKind = DocumentKind.Waybill,
                IssueDate = DateTime.UtcNow,
                Description = string.IsNullOrWhiteSpace(dto?.Description)
                    ? (string.IsNullOrWhiteSpace(order.Description)
                        ? $"Sipariş {order.OrderNumber}"
                        : $"Sipariş {order.OrderNumber}: {order.Description}")
                    : dto!.Description,
                SourceSalesOrderId = order.Id,
                PaymentTermDays = order.PaymentTermDays,
                Lines = fulfillPlan.Select(x => new CreateTradeDocumentLineDto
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

            // Stok yalnızca depo onayında çıkar; burada yalnızca "irsaliyeye alındı" işlenir.
            foreach (var item in fulfillPlan)
                item.Line.ShippedQuantity += item.Qty;

            order.LastFulfilledInvoiceId = document.InvoiceId;
            order.Status = ResolveFulfillmentStatus(order);
            await _auditService.LogAsync(
                AuditActions.Fulfilled,
                AuditEntityTypes.SalesOrder,
                order.Id,
                order.OrderNumber,
                $"Sevk irsaliyesi oluşturuldu → {document.InvoiceNumber} (depo onayı bekliyor, rezervasyon korunur)");
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        return await GetByIdAsync(order.Id)
            ?? throw new NotFoundException("Sipariş sevk sonrası okunamadı.");
    }

    /// <summary>
    /// Sipariş durumu fiziksel gerçeği izler: "Sevk edildi" yalnızca depo onayı sonrası oluşur.
    /// </summary>
    public static SalesOrderStatus ResolveFulfillmentStatus(SalesOrder order)
    {
        if (order.Lines.Count > 0 && order.Lines.All(l => l.DeliveredQuantity >= l.Quantity))
            return SalesOrderStatus.Fulfilled;
        if (order.Lines.Any(l => l.PendingWarehouseQuantity > 0))
            return SalesOrderStatus.Shipping;
        if (order.Lines.Any(l => l.DeliveredQuantity > 0))
            return SalesOrderStatus.PartiallyFulfilled;
        return SalesOrderStatus.Confirmed;
    }

    private static List<(SalesOrderLine Line, int Qty)> BuildFulfillPlan(
        SalesOrder order,
        List<FulfillSalesOrderLineDto>? requested)
    {
        var plan = new List<(SalesOrderLine Line, int Qty)>();

        if (requested == null || requested.Count == 0)
        {
            foreach (var line in order.Lines.Where(l => l.RemainingQuantity > 0))
                plan.Add((line, line.RemainingQuantity));
            return plan;
        }

        var grouped = requested
            .GroupBy(r => r.ProductId)
            .Select(g => new { ProductId = g.Key, Qty = g.Sum(x => x.Quantity) })
            .ToList();

        foreach (var item in grouped)
        {
            if (item.Qty <= 0)
                throw new BusinessRuleException("Sevk miktarı 0'dan büyük olmalıdır.");

            var remaining = item.Qty;
            var lines = order.Lines.Where(l => l.ProductId == item.ProductId && l.RemainingQuantity > 0).ToList();
            if (lines.Count == 0)
                throw new BusinessRuleException("Seçilen ürün siparişte yok veya kalan miktarı yok.");

            foreach (var line in lines)
            {
                if (remaining <= 0) break;
                var take = Math.Min(line.RemainingQuantity, remaining);
                plan.Add((line, take));
                remaining -= take;
            }

            if (remaining > 0)
                throw new BusinessRuleException("Sevk miktarı kalan sipariş miktarını aşıyor.");
        }

        return plan;
    }

    public async Task<SalesOrderAvailabilityDto> GetAvailabilityAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        var warehouseId = await _warehouseService.ResolveWarehouseIdAsync(order.WarehouseId);
        var warehouse = await _warehouseService.GetByIdAsync(warehouseId);

        var lines = new List<SalesOrderAvailabilityLineDto>();
        foreach (var line in order.Lines)
        {
            var product = line.Product
                ?? await _productRepository.GetByIdAsync(line.ProductId)
                ?? throw new NotFoundException($"Ürün bulunamadı: {line.ProductId}");

            var balance = await _stockRepository.GetAsync(product.Id, warehouseId);
            var onHand = balance?.Quantity ?? 0;
            var reservedTotal = balance?.ReservedQuantity ?? 0;
            var free = onHand - reservedTotal;
            // Bu sipariş zaten rezerve ettiyse kendi payını ATP'ye ekle
            var availableForThisOrder = free + line.ReservedQuantity;
            var shortage = Math.Max(0, line.Quantity - availableForThisOrder);
            var bom = await _bomRepository.GetByProductIdAsync(product.Id);
            var canProduce = shortage > 0
                && bom != null
                && (product.ProductType is ProductType.SemiFinished or ProductType.Finished);

            SuggestedStockAction action;
            if (shortage <= 0)
                action = SuggestedStockAction.None;
            else if (canProduce)
                action = SuggestedStockAction.PurchaseOrProduce;
            else
                action = SuggestedStockAction.Purchase;

            lines.Add(new SalesOrderAvailabilityLineDto
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Sku = product.Sku,
                OrderedQty = line.Quantity,
                CurrentStock = onHand,
                AvailableQty = availableForThisOrder,
                ReservedQty = reservedTotal,
                ShortageQty = shortage,
                CanProduce = canProduce,
                SuggestedAction = action
            });
        }

        return new SalesOrderAvailabilityDto
        {
            SalesOrderId = order.Id,
            WarehouseId = warehouseId,
            WarehouseName = warehouse?.Name,
            Lines = lines
        };
    }

    private async Task ReleaseOrderReservationsAsync(SalesOrder order)
    {
        if (!order.WarehouseId.HasValue)
            return;

        var warehouseId = order.WarehouseId.Value;
        var byProduct = order.Lines
            .Where(l => l.ReservedQuantity > 0)
            .GroupBy(l => l.ProductId)
            .Select(g => new { ProductId = g.Key, Qty = g.Sum(x => x.ReservedQuantity) });

        foreach (var group in byProduct)
        {
            var product = await _productRepository.GetByIdAsync(group.ProductId)
                ?? throw new NotFoundException($"Ürün bulunamadı: {group.ProductId}");
            await _lotStockService.ReleaseAsync(product, warehouseId, group.Qty);
        }

        foreach (var line in order.Lines)
            line.ReservedQuantity = 0;
    }

    private async Task ValidateCustomerAsync(Guid customerId)
    {
        var customer = await _customerRepository.GetByIdAsync(customerId);
        if (customer == null)
            throw new NotFoundException("Cari bulunamadı.");
        if (!CustomerRolePolicy.CanBuy(customer.Type))
            throw new BusinessRuleException("Seçilen cari bir müşteri değil.");
    }

    private static void EnsurePaymentTermDays(int? days)
    {
        if (days is < 0 or > 3650)
            throw new BusinessRuleException("Vade günü 0–3650 aralığında olmalıdır.");
    }

    private async Task<List<SalesOrderLine>> BuildLinesAsync(List<UpsertSalesOrderLineDto> lineDtos)
    {
        if (lineDtos == null || lineDtos.Count == 0)
            throw new BusinessRuleException("Sipariş en az bir satır içermelidir.");

        var lines = new List<SalesOrderLine>();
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

            lines.Add(new SalesOrderLine
            {
                ProductId = product.Id,
                Quantity = lineDto.Quantity,
                UnitPrice = lineDto.UnitPrice
            });
        }

        return lines;
    }

    private static SalesOrderDto MapToDto(
        SalesOrder order,
        IReadOnlyList<TaxDefinition> defaultTaxes)
    {
        var dto = MapToDto(order);
        dto.SubTotal = dto.Lines.Sum(l => l.LineTotal);
        dto.TaxTotal = OrderTaxHelper.EstimateTax(dto.SubTotal, defaultTaxes);
        dto.GrandTotal = dto.SubTotal + dto.TaxTotal;
        return dto;
    }

    private static SalesOrderDto MapToDto(SalesOrder order) => new()
    {
        Id = order.Id,
        OrderNumber = order.OrderNumber,
        CustomerId = order.CustomerId,
        CustomerName = order.Customer?.Name ?? "Bilinmiyor",
        OrderDate = order.OrderDate,
        RequestedDeliveryDate = order.RequestedDeliveryDate,
        PaymentTermDays = order.PaymentTermDays,
        Status = order.Status,
        Description = order.Description,
        WarehouseId = order.WarehouseId,
        WarehouseName = order.Warehouse?.Name,
        LastFulfilledInvoiceId = order.LastFulfilledInvoiceId,
        LastFulfilledInvoiceNumber = order.LastFulfilledInvoice?.InvoiceNumber,
        Lines = order.Lines.Select(l => new SalesOrderLineDto
        {
            Id = l.Id,
            ProductId = l.ProductId,
            ProductName = l.Product?.Name ?? "Bilinmiyor",
            Sku = l.Product?.Sku ?? "",
            Quantity = l.Quantity,
            ShippedQuantity = l.ShippedQuantity,
            DeliveredQuantity = l.DeliveredQuantity,
            RemainingQuantity = l.RemainingQuantity,
            PendingWarehouseQuantity = l.PendingWarehouseQuantity,
            ReservedQuantity = l.ReservedQuantity,
            UnitPrice = l.UnitPrice,
            LineTotal = l.Quantity * l.UnitPrice
        }).ToList()
    };
}
