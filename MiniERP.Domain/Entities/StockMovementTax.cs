using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

public class StockMovementTax : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public Guid StockMovementId { get; set; }
    public StockMovement? StockMovement { get; set; }
    public Guid TaxDefinitionId { get; set; }
    public TaxDefinition? TaxDefinition { get; set; }

    // İşlem anındaki vergi bilgileri; tanım sonradan değişse de geçmiş korunur.
    public string TaxName { get; set; } = string.Empty;
    public string TaxCode { get; set; } = string.Empty;
    public TaxCalculationType CalculationType { get; set; }
    public decimal AppliedValue { get; set; }
    public decimal TaxAmount { get; set; }
}
