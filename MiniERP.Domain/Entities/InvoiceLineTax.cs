using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

public class InvoiceLineTax : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public Guid InvoiceLineId { get; set; }
    public InvoiceLine? InvoiceLine { get; set; }
    public Guid TaxDefinitionId { get; set; }
    public TaxDefinition? TaxDefinition { get; set; }

    public string TaxName { get; set; } = string.Empty;
    public string TaxCode { get; set; } = string.Empty;
    public TaxCalculationType CalculationType { get; set; }
    public decimal AppliedValue { get; set; }
    public decimal TaxAmount { get; set; }
}
