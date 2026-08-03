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

    /// <summary>Ödeme / tahsilat vade tarihi; IssueDate + vade gününden türetilir.</summary>
    public DateTime? DueDate { get; set; }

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

    /// <summary>Alış faturasında PO–mal kabul–fatura eşleşme durumu.</summary>
    public ThreeWayMatchStatus MatchStatus { get; set; } = ThreeWayMatchStatus.NotApplicable;

    /// <summary>Eşleşme sapma özeti (sistem üretimi).</summary>
    public string? MatchNote { get; set; }

    /// <summary>Fiyat/miktar sapması kabul gerekçesi.</summary>
    public string? MatchOverrideReason { get; set; }

    public DateTime? MatchedAt { get; set; }

    /// <summary>İptal veya depo reddi zamanı.</summary>
    public DateTime? CancelledAt { get; set; }
    /// <summary>İptal veya depo reddi gerekçesi; durum alanı hangisi olduğunu belirler.</summary>
    public string? CancellationReason { get; set; }

    /// <summary>İrsaliyeden üretilen faturada kaynak irsaliye.</summary>
    public Guid? SourceWaybillId { get; set; }
    public Invoice? SourceWaybill { get; set; }

    /// <summary>İade / fiyat farkı belgesinin kaynak faturası.</summary>
    public Guid? SourceInvoiceId { get; set; }
    public Invoice? SourceInvoice { get; set; }

    /// <summary>Kaynak faturaya mahsup edilen tutar (alacak dekontu).</summary>
    public decimal AppliedToSourceAmount { get; set; }

    /// <summary>Stok hareketi gerektiren iade (mal iadesi). Fiyat farkında false.</summary>
    public bool AffectsStock { get; set; }

    /// <summary>PO mal kabulünden üretilen belgede kaynak satın alma siparişi.</summary>
    public Guid? SourcePurchaseOrderId { get; set; }
    public PurchaseOrder? SourcePurchaseOrder { get; set; }

    /// <summary>SO sevk irsaliyesinde kaynak satış siparişi.</summary>
    public Guid? SourceSalesOrderId { get; set; }
    public SalesOrder? SourceSalesOrder { get; set; }

    public ICollection<InvoiceLine> Lines { get; set; } = new List<InvoiceLine>();
}
