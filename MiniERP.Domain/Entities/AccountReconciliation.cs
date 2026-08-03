using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

/// <summary>Kasa/banka dönem mutabakatı (ekstre kapanış vs sistem bakiyesi).</summary>
public class AccountReconciliation : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public Guid AccountId { get; set; }
    public TreasuryAccount? Account { get; set; }

    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public DateTime StatementDate { get; set; }

    public decimal OpeningBalance { get; set; }
    public decimal ExpectedClosingBalance { get; set; }
    public decimal SystemClosingBalance { get; set; }
    public decimal Difference { get; set; }

    public bool IsReconciled { get; set; }
    public DateTime? ReconciledAt { get; set; }
    public string? Notes { get; set; }
}
