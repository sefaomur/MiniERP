using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

/// <summary>Cari tahsilat (müşteriden) veya ödeme (tedarikçiye) belgesi.</summary>
public class Payment : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public string PaymentNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public PaymentDirection Direction { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;

    /// <summary>Tahsilat/ödemenin geçtiği kasa veya banka hesabı.</summary>
    public Guid AccountId { get; set; }
    public TreasuryAccount? Account { get; set; }

    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;

    /// <summary>Banka referansı, çek/senet numarası vb.</summary>
    public string? ReferenceNumber { get; set; }
    public string? Description { get; set; }

    /// <summary>Kayıt silinmez; iptal edilir ve mahsupları geri alınır.</summary>
    public bool IsCancelled { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }

    public ICollection<PaymentAllocation> Allocations { get; set; } = new List<PaymentAllocation>();

    /// <summary>Faturalara dağıtılmamış (avans olarak duran) tutar.</summary>
    public decimal UnallocatedAmount => Amount - Allocations.Sum(a => a.Amount);
}
