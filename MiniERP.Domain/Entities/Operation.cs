using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

/// <summary>Üretim operasyonu tanımı (master data) — örn. Kaynak, Montaj.</summary>
public class Operation : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
