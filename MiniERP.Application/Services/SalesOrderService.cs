using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.SalesOrder;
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
        IUnitOfWork unitOfWork)
    {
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
        return orders.Select(MapToDto).ToList();
    }

    public async Task<SalesOrderDto?> GetByIdAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        return order == null ? null : MapToDto(order);
    }

    public async Task<SalesOrderDto> CreateAsync(CreateSalesOrderDto dto)
    {
        await ValidateCustomerAsync(dto.CustomerId);
        var lines = await BuildLinesAsync(dto.Lines);
        Guid? warehouseId = null;
        if (dto.WarehouseId.HasValue)
            warehouseId = await _warehouseService.ResolveWarehouseIdAsync(dto.WarehouseId);

        var order = new SalesOrder
        {
            OrderNumber = await _documentNumbers.NextAsync(DocumentTypes.SalesOrder),
            CustomerId = dto.CustomerId,
            OrderDate = dto.OrderDate?.ToUniversalTime() ?? DateTime.UtcNow,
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
        var lines = await BuildLinesAsync(dto.Lines);

        order.CustomerId = dto.CustomerId;
        order.OrderDate = dto.OrderDate.ToUniversalTime();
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
            throw new BusinessRuleException("Sevk edilmiş sipariş iptal edilemez. Önce irsaliyeyi silin veya depo onayını bekleyin.");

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

    public async Task<SalesOrderDto> FulfillAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Sipariş bulunamadı.");

        if (order.Status != SalesOrderStatus.Confirmed)
            throw new BusinessRuleException("Yalnızca onaylı siparişler sevk edilebilir.");
        if (order.FulfilledInvoiceId.HasValue)
            throw new BusinessRuleException("Bu sipariş zaten sevk edilmiş.");
        if (order.Lines.Count == 0)
            throw new BusinessRuleException("Siparişte en az bir satır olmalıdır.");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var document = await _tradeDocumentService.CreateSalesDocumentAsync(new CreateSalesDocumentDto
            {
                CustomerId = order.CustomerId,
                DocumentKind = DocumentKind.Waybill,
                IssueDate = DateTime.UtcNow,
                Description = string.IsNullOrWhiteSpace(order.Description)
                    ? $"Sipariş {order.OrderNumber}"
                    : $"Sipariş {order.OrderNumber}: {order.Description}",
                Lines = order.Lines.Select(l => new CreateTradeDocumentLineDto
                {
                    ProductId = l.ProductId,
                    Quantity = l.Quantity,
                    UnitPrice = l.UnitPrice,
                    Taxes = []
                }).ToList()
            });

            order.FulfilledInvoiceId = document.InvoiceId;
            order.Status = SalesOrderStatus.Fulfilled;
            await _auditService.LogAsync(
                AuditActions.Fulfilled,
                AuditEntityTypes.SalesOrder,
                order.Id,
                order.OrderNumber,
                $"Sipariş sevk edildi → {document.InvoiceNumber} (rezervasyon depo onayına kadar korunur)");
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

    private static SalesOrderDto MapToDto(SalesOrder order) => new()
    {
        Id = order.Id,
        OrderNumber = order.OrderNumber,
        CustomerId = order.CustomerId,
        CustomerName = order.Customer?.Name ?? "Bilinmiyor",
        OrderDate = order.OrderDate,
        Status = order.Status,
        Description = order.Description,
        WarehouseId = order.WarehouseId,
        WarehouseName = order.Warehouse?.Name,
        FulfilledInvoiceId = order.FulfilledInvoiceId,
        FulfilledInvoiceNumber = order.FulfilledInvoice?.InvoiceNumber,
        Lines = order.Lines.Select(l => new SalesOrderLineDto
        {
            Id = l.Id,
            ProductId = l.ProductId,
            ProductName = l.Product?.Name ?? "Bilinmiyor",
            Sku = l.Product?.Sku ?? "",
            Quantity = l.Quantity,
            ReservedQuantity = l.ReservedQuantity,
            UnitPrice = l.UnitPrice,
            LineTotal = l.Quantity * l.UnitPrice
        }).ToList()
    };
}
