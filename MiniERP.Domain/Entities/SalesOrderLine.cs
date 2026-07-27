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

    /// <summary>Onay sonrası rezerve edilen miktar; depo onayında / iptalde sıfırlanır.</summary>
    public int ReservedQuantity { get; set; }
}
