using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.Treasury;

public class TreasuryAccountDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public TreasuryAccountType Type { get; set; }
    public string? AccountNumber { get; set; }
    public string? Iban { get; set; }
    public bool IsActive { get; set; }
    public decimal Balance { get; set; }
}

public class CreateTreasuryAccountDto
{
    public string Name { get; set; } = string.Empty;
    public TreasuryAccountType Type { get; set; } = TreasuryAccountType.Cash;
    public string? AccountNumber { get; set; }
    public string? Iban { get; set; }
}

public class UpdateTreasuryAccountDto
{
    public string Name { get; set; } = string.Empty;
    public string? AccountNumber { get; set; }
    public string? Iban { get; set; }
    public bool IsActive { get; set; } = true;
}

public class AccountMovementDto
{
    public Guid PaymentId { get; set; }
    public string PaymentNumber { get; set; } = string.Empty;
    public DateTime PaymentDate { get; set; }
    public PaymentDirection Direction { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal SignedAmount { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Description { get; set; }
}

public class ReconciliationPreviewDto
{
    public Guid AccountId { get; set; }
    public string AccountName { get; set; } = string.Empty;
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal OpeningBalance { get; set; }
    public decimal SystemClosingBalance { get; set; }
    public decimal PeriodNet { get; set; }
    public List<AccountMovementDto> Movements { get; set; } = new();
}

public class CreateReconciliationDto
{
    public Guid AccountId { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal ExpectedClosingBalance { get; set; }
    public string? Notes { get; set; }
    /// <summary>Fark varken yine de mutabık işaretlemek için true + Notes zorunlu.</summary>
    public bool ForceReconcile { get; set; }
}

public class AccountReconciliationDto
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public string AccountName { get; set; } = string.Empty;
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
    public DateTime CreatedAt { get; set; }
}
