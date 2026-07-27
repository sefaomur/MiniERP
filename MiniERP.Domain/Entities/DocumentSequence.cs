using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

/// <summary>Tenant + belge tipi + yıl bazlı sıralı numaratör.</summary>
public class DocumentSequence : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    /// <summary>Belge tipi kodu (ALS, SAT, SIP, …) — aynı zamanda numara öneki.</summary>
    public string DocumentType { get; set; } = string.Empty;
    public int Year { get; set; }
    public int LastNumber { get; set; }
}
