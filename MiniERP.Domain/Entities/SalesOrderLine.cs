using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class SalesOrderLine : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public Guid SalesOrderId { get; set; }
    public SalesOrder? SalesOrder { get; set; }

    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    /// <summary>Onay sonrası rezerve edilen miktar; depo onayında kısmi düşülür, iptalde sıfırlanır.</summary>
    public int ReservedQuantity { get; set; }

    /// <summary>Sevk irsaliyesine alınan toplam; depo onayı beklerken de doludur.</summary>
    public int ShippedQuantity { get; set; }

    /// <summary>Depo onayı verilmiş, fiilen stoktan çıkan miktar.</summary>
    public int DeliveredQuantity { get; set; }

    /// <summary>Yeni bir sevk irsaliyesine alınabilecek miktar.</summary>
    public int RemainingQuantity => Math.Max(0, Quantity - ShippedQuantity);

    /// <summary>İrsaliyesi kesilmiş ancak depo onayı bekleyen miktar.</summary>
    public int PendingWarehouseQuantity => Math.Max(0, ShippedQuantity - DeliveredQuantity);
}
