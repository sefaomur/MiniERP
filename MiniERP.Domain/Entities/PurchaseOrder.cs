using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

public class PurchaseOrder : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public string OrderNumber { get; set; } = string.Empty;

    public Guid SupplierId { get; set; }
    public Customer? Supplier { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    /// <summary>Tedarikçiden beklenen teslim tarihi.</summary>
    public DateTime? RequestedDeliveryDate { get; set; }

    /// <summary>Ödeme vadesi (gün); boşsa tedarikçinin varsayılanı kullanılır.</summary>
    public int? PaymentTermDays { get; set; }

    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;
    public string? Description { get; set; }

    /// <summary>Hedef depo (mal kabul önerisi); stok yine depo onayında yazılır.</summary>
    public Guid? WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }

    /// <summary>Son oluşturulan mal kabul irsaliyesi.</summary>
    public Guid? LastReceivedInvoiceId { get; set; }
    public Invoice? LastReceivedInvoice { get; set; }

    public ICollection<PurchaseOrderLine> Lines { get; set; } = new List<PurchaseOrderLine>();
}
