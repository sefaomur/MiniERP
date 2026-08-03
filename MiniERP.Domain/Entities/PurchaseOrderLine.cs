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

    /// <summary>Mal kabul irsaliyesine alınan toplam; depo onayı beklerken de doludur.</summary>
    public int ShippedQuantity { get; set; }

    /// <summary>Depo onayı verilmiş, fiilen stoğa giren miktar.</summary>
    public int ReceivedQuantity { get; set; }

    public decimal UnitPrice { get; set; }

    /// <summary>Yeni bir mal kabul belgesine alınabilecek miktar.</summary>
    public int RemainingQuantity => Math.Max(0, Quantity - ShippedQuantity);

    /// <summary>İrsaliyesi kesilmiş ancak depo onayı bekleyen miktar.</summary>
    public int PendingWarehouseQuantity => Math.Max(0, ShippedQuantity - ReceivedQuantity);

    /// <summary>Henüz stoğa girmemiş, planlamada "yolda" sayılan miktar.</summary>
    public int NotYetStockedQuantity => Math.Max(0, Quantity - ReceivedQuantity);
}
