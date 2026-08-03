using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.SalesOrder;

public class SalesOrderLineDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int ShippedQuantity { get; set; }
    public int DeliveredQuantity { get; set; }
    public int RemainingQuantity { get; set; }
    public int PendingWarehouseQuantity { get; set; }
    public int ReservedQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}

public class SalesOrderDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public DateTime? RequestedDeliveryDate { get; set; }
    public int? PaymentTermDays { get; set; }
    public SalesOrderStatus Status { get; set; }
    public string? Description { get; set; }
    public Guid? WarehouseId { get; set; }
    public string? WarehouseName { get; set; }
    public Guid? LastFulfilledInvoiceId { get; set; }
    public string? LastFulfilledInvoiceNumber { get; set; }

    /// <summary>Vergi hariç toplam.</summary>
    public decimal SubTotal { get; set; }

    /// <summary>Belge oluşturulduğunda uygulanacak varsayılan vergilerin tutarı.</summary>
    public decimal TaxTotal { get; set; }

    /// <summary>Vergi dahil beklenen toplam; sevk irsaliyesiyle birebir örtüşür.</summary>
    public decimal GrandTotal { get; set; }

    public List<SalesOrderLineDto> Lines { get; set; } = new();
}

public class UpsertSalesOrderLineDto
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class CreateSalesOrderDto
{
    public Guid CustomerId { get; set; }
    public DateTime? OrderDate { get; set; }
    public DateTime? RequestedDeliveryDate { get; set; }
    /// <summary>Boşsa carinin varsayılan vadesi kopyalanır.</summary>
    public int? PaymentTermDays { get; set; }
    public string? Description { get; set; }
    /// <summary>Boşsa onayda varsayılan depo kullanılır.</summary>
    public Guid? WarehouseId { get; set; }
    public List<UpsertSalesOrderLineDto> Lines { get; set; } = new();
}

public class UpdateSalesOrderDto
{
    public Guid CustomerId { get; set; }
    public DateTime OrderDate { get; set; }
    public DateTime? RequestedDeliveryDate { get; set; }
    public int? PaymentTermDays { get; set; }
    public string? Description { get; set; }
    public Guid? WarehouseId { get; set; }
    public List<UpsertSalesOrderLineDto> Lines { get; set; } = new();
}

public class FulfillSalesOrderLineDto
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
}

public class FulfillSalesOrderDto
{
    /// <summary>Boşsa kalan tüm miktarlar sevk edilir.</summary>
    public List<FulfillSalesOrderLineDto>? Lines { get; set; }

    public string? Description { get; set; }
}

public enum SuggestedStockAction
{
    None = 0,
    Purchase = 1,
    Produce = 2,
    PurchaseOrProduce = 3
}

public class SalesOrderAvailabilityLineDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int OrderedQty { get; set; }
    /// <summary>Depodaki fiziksel stok.</summary>
    public int CurrentStock { get; set; }
    /// <summary>ATP = fiziksel - diğer rezervasyonlar (+ bu siparişin rezervasyonu dahil edilir).</summary>
    public int AvailableQty { get; set; }
    public int ReservedQty { get; set; }
    public int ShortageQty { get; set; }
    public bool CanProduce { get; set; }
    public SuggestedStockAction SuggestedAction { get; set; }
}

public class SalesOrderAvailabilityDto
{
    public Guid SalesOrderId { get; set; }
    public Guid? WarehouseId { get; set; }
    public string? WarehouseName { get; set; }
    public List<SalesOrderAvailabilityLineDto> Lines { get; set; } = new();
}
