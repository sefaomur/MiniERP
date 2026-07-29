using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.PurchaseOrder;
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
    private readonly IUnitOfWork _unitOfWork;

    public PurchaseOrderService(
        IPurchaseOrderRepository orderRepository,
        ICustomerRepository customerRepository,
        IProductRepository productRepository,
        ITradeDocumentService tradeDocumentService,
        IDocumentNumberService documentNumbers,
        IAuditService auditService,
        IWarehouseService warehouseService,
        IUnitOfWork unitOfWork)
    {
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
        return orders.Select(MapToDto).ToList();
    }

    public async Task<PurchaseOrderDto?> GetByIdAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        return order == null ? null : MapToDto(order);
    }

    public async Task<PurchaseOrderDto> CreateAsync(CreatePurchaseOrderDto dto)
    {
        await ValidateSupplierAsync(dto.SupplierId);
        var lines = await BuildLinesAsync(dto.Lines);
        Guid? warehouseId = null;
        if (dto.WarehouseId.HasValue)
            warehouseId = await _warehouseService.ResolveWarehouseIdAsync(dto.WarehouseId);

        var order = new PurchaseOrder
        {
            OrderNumber = await _documentNumbers.NextAsync(DocumentTypes.PurchaseOrder),
            SupplierId = dto.SupplierId,
            OrderDate = dto.OrderDate?.ToUniversalTime() ?? DateTime.UtcNow,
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
        var lines = await BuildLinesAsync(dto.Lines);

        order.SupplierId = dto.SupplierId;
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
        if (order.Lines.Any(l => l.ReceivedQuantity > 0))
            throw new BusinessRuleException("Kısmi kabul yapılmış sipariş iptal edilemez.");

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

        if (order.Status is not (PurchaseOrderStatus.Confirmed or PurchaseOrderStatus.PartiallyReceived))
            throw new BusinessRuleException("Yalnızca onaylı veya kısmi kabul siparişlerinde mal kabul yapılabilir.");

        var receivePlan = BuildReceivePlan(order, dto.Lines);
        if (receivePlan.Count == 0)
            throw new BusinessRuleException("Kabul edilecek miktar yok.");

        var external = string.IsNullOrWhiteSpace(dto.ExternalDocumentNumber)
            ? $"{order.OrderNumber}-R{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}"
            : dto.ExternalDocumentNumber.Trim();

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
                Lines = receivePlan.Select(x => new CreateTradeDocumentLineDto
                {
                    ProductId = x.Line.ProductId,
                    Quantity = x.Qty,
                    UnitPrice = x.Line.UnitPrice,
                    Taxes = []
                }).ToList()
            });

            foreach (var item in receivePlan)
                item.Line.ReceivedQuantity += item.Qty;

            order.LastReceivedInvoiceId = document.InvoiceId;
            order.Status = order.Lines.All(l => l.ReceivedQuantity >= l.Quantity)
                ? PurchaseOrderStatus.Received
                : PurchaseOrderStatus.PartiallyReceived;

            await _auditService.LogAsync(
                AuditActions.Received,
                AuditEntityTypes.PurchaseOrder,
                order.Id,
                order.OrderNumber,
                $"Mal kabul → {document.InvoiceNumber} (Depo onayı bekliyor)");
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
        if (supplier.Type != CustomerType.Supplier)
            throw new BusinessRuleException("Seçilen cari bir tedarikçi değil.");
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

    private static PurchaseOrderDto MapToDto(PurchaseOrder order) => new()
    {
        Id = order.Id,
        OrderNumber = order.OrderNumber,
        SupplierId = order.SupplierId,
        SupplierName = order.Supplier?.Name ?? "Bilinmiyor",
        OrderDate = order.OrderDate,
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
            ReceivedQuantity = l.ReceivedQuantity,
            RemainingQuantity = l.RemainingQuantity,
            UnitPrice = l.UnitPrice,
            LineTotal = l.Quantity * l.UnitPrice
        }).ToList()
    };
}
