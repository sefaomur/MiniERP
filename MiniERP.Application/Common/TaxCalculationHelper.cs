using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Common;

public record CalculatedTax(
    TaxDefinition Definition,
    decimal AppliedValue,
    decimal TaxAmount);

public static class TaxCalculationHelper
{
    public static List<CalculatedTax> Calculate(
        decimal netTotal,
        IEnumerable<SelectedTaxDto> selectedTaxes,
        IEnumerable<TaxDefinition> definitions,
        TaxApplicability operation)
    {
        var selected = selectedTaxes.ToList();
        if (selected.Select(t => t.TaxDefinitionId).Distinct().Count() != selected.Count)
            throw new BusinessRuleException("Aynı vergi bir işlemde birden fazla kez seçilemez.");

        var definitionMap = definitions.ToDictionary(t => t.Id);
        var result = new List<CalculatedTax>();

        foreach (var item in selected)
        {
            if (!definitionMap.TryGetValue(item.TaxDefinitionId, out var definition))
                throw new NotFoundException("Seçilen vergi tanımı bulunamadı.");
            if (!definition.IsActive)
                throw new BusinessRuleException($"{definition.Name} vergisi aktif değil.");
            if (definition.Applicability != TaxApplicability.Both &&
                definition.Applicability != operation)
                throw new BusinessRuleException($"{definition.Name} bu işlem türünde kullanılamaz.");
            if (item.Value < 0)
                throw new BusinessRuleException("Vergi değeri negatif olamaz.");
            if (definition.CalculationType == TaxCalculationType.Percentage && item.Value > 100)
                throw new BusinessRuleException("Yüzde vergi değeri 100'den büyük olamaz.");

            var amount = definition.CalculationType == TaxCalculationType.Percentage
                ? netTotal * item.Value / 100m
                : item.Value;
            result.Add(new CalculatedTax(
                definition,
                item.Value,
                decimal.Round(amount, 2, MidpointRounding.AwayFromZero)));
        }

        return result;
    }
}
