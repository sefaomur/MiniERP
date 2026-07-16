using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.TaxDefinition;

public class TaxDefinitionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public TaxCalculationType CalculationType { get; set; }
    public decimal DefaultValue { get; set; }
    public TaxApplicability Applicability { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; }
}
