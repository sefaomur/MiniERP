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

    /// <summary>Müşterinin talep ettiği teslim tarihi.</summary>
    public DateTime? RequestedDeliveryDate { get; set; }

    /// <summary>Ödeme vadesi (gün); boşsa carinin varsayılanı kullanılır.</summary>
    public int? PaymentTermDays { get; set; }

    public SalesOrderStatus Status { get; set; } = SalesOrderStatus.Draft;
    public string? Description { get; set; }

    /// <summary>Rezervasyon ve sevk deposu; onayda boşsa varsayılan depo atanır.</summary>
    public Guid? WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }

    /// <summary>Son üretilen sevk irsaliyesi; bir siparişte birden fazla irsaliye olabilir.</summary>
    public Guid? LastFulfilledInvoiceId { get; set; }
    public Invoice? LastFulfilledInvoice { get; set; }

    /// <summary>Optimistic concurrency token — eşzamanlı onay/sevk çift belge üretemez.</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<SalesOrderLine> Lines { get; set; } = new List<SalesOrderLine>();
}
