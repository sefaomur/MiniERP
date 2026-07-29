using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

public class SalesOrder : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public string OrderNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public SalesOrderStatus Status { get; set; } = SalesOrderStatus.Draft;
    public string? Description { get; set; }

    /// <summary>Rezervasyon ve sevk deposu; onayda boşsa varsayılan depo atanır.</summary>
    public Guid? WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }

    /// <summary>Sevk/irsaliye belgesi (fulfill sonrası).</summary>
    public Guid? FulfilledInvoiceId { get; set; }
    public Invoice? FulfilledInvoice { get; set; }

    /// <summary>Optimistic concurrency token — eşzamanlı onay/sevk çift belge üretemez.</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<SalesOrderLine> Lines { get; set; } = new List<SalesOrderLine>();
}
