using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

/// <summary>Bir tahsilat/ödemenin belirli bir faturaya mahsup edilen kısmı.</summary>
public class PaymentAllocation : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public Guid PaymentId { get; set; }
    public Payment? Payment { get; set; }

    public Guid InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }

    public decimal Amount { get; set; }
}
