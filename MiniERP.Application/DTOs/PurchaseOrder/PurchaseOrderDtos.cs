using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.PurchaseOrder;

public class PurchaseOrderLineDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int ReceivedQuantity { get; set; }
    public int RemainingQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}

public class PurchaseOrderDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public PurchaseOrderStatus Status { get; set; }
    public string? Description { get; set; }
    public Guid? WarehouseId { get; set; }
    public string? WarehouseName { get; set; }
    public Guid? LastReceivedInvoiceId { get; set; }
    public string? LastReceivedInvoiceNumber { get; set; }
    public List<PurchaseOrderLineDto> Lines { get; set; } = new();
}

public class UpsertPurchaseOrderLineDto
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class CreatePurchaseOrderDto
{
    public Guid SupplierId { get; set; }
    public DateTime? OrderDate { get; set; }
    public string? Description { get; set; }
    public Guid? WarehouseId { get; set; }
    public List<UpsertPurchaseOrderLineDto> Lines { get; set; } = new();
}

public class UpdatePurchaseOrderDto
{
    public Guid SupplierId { get; set; }
    public DateTime OrderDate { get; set; }
    public string? Description { get; set; }
    public Guid? WarehouseId { get; set; }
    public List<UpsertPurchaseOrderLineDto> Lines { get; set; } = new();
}

public class ReceivePurchaseOrderLineDto
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
}

public class ReceivePurchaseOrderDto
{
    /// <summary>Boşsa kalan tüm miktarlar kabul edilir.</summary>
    public List<ReceivePurchaseOrderLineDto>? Lines { get; set; }
    public string? ExternalDocumentNumber { get; set; }
    public string? Description { get; set; }
}
