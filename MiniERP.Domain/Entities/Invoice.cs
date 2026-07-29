using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

public class Invoice : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    // Sistem içi benzersiz fatura referansı.
    public string InvoiceNumber { get; set; } = string.Empty;
    // Alış faturalarında tedarikçinin belge numarası; satış faturalarında boştur.
    public string? ExternalInvoiceNumber { get; set; }

    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public InvoiceType Type { get; set; }
    // Fatura mı irsaliye mi? Mevcut kayıtlar varsayılan olarak Fatura.
    public DocumentKind DocumentKind { get; set; } = DocumentKind.Invoice;
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public DateTime IssueDate { get; set; } = DateTime.UtcNow;

    // Kalemlerden hesaplanan tutarlar (KDV hariç ara toplam, toplam vergi, genel toplam)
    public decimal SubTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal GrandTotal { get; set; }

    public string? Description { get; set; }

    /// <summary>Tahsilat/ödeme mahsuplarının toplamı; Paid durumu buna göre yönetilir.</summary>
    public decimal PaidAmount { get; set; }

    /// <summary>Optimistic concurrency token — eşzamanlı mahsuplar kalanı aşamaz.</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public decimal RemainingAmount => Math.Max(0, GrandTotal - PaidAmount);

    /// <summary>İrsaliyeden üretilen faturada kaynak irsaliye.</summary>
    public Guid? SourceWaybillId { get; set; }
    public Invoice? SourceWaybill { get; set; }

    /// <summary>PO mal kabulünden üretilen belgede kaynak satın alma siparişi.</summary>
    public Guid? SourcePurchaseOrderId { get; set; }
    public PurchaseOrder? SourcePurchaseOrder { get; set; }

    public ICollection<InvoiceLine> Lines { get; set; } = new List<InvoiceLine>();
}
