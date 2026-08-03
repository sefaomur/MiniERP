using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

/// <summary>Kasa veya banka hesabı (hazine).</summary>
public class TreasuryAccount : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public TreasuryAccountType Type { get; set; } = TreasuryAccountType.Cash;
    public string? AccountNumber { get; set; }
    public string? Iban { get; set; }
    public bool IsActive { get; set; } = true;
}
