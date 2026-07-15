using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.TaxDefinition;

public class AppliedTaxDto
{
    public Guid TaxDefinitionId { get; set; }
    public string TaxName { get; set; } = string.Empty;
    public string TaxCode { get; set; } = string.Empty;
    public TaxCalculationType CalculationType { get; set; }
    public decimal AppliedValue { get; set; }
    public decimal TaxAmount { get; set; }
}

public class SelectedTaxDto
{
    public Guid TaxDefinitionId { get; set; }
    public decimal Value { get; set; }
}
