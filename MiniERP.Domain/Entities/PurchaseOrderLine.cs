using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class PurchaseOrderLine : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public Guid PurchaseOrderId { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }

    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    public int Quantity { get; set; }
    public int ReceivedQuantity { get; set; }
    public decimal UnitPrice { get; set; }

    public int RemainingQuantity => Math.Max(0, Quantity - ReceivedQuantity);
}
