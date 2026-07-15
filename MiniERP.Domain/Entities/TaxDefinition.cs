using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

public class TaxDefinition : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public TaxCalculationType CalculationType { get; set; }
    public decimal DefaultValue { get; set; }
    public TaxApplicability Applicability { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
}
