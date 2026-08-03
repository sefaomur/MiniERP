using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Common;

/// <summary>
/// Sipariş ekranlarında vergi dahil beklenen tutarı gösterebilmek için varsayılan vergileri uygular.
/// Kesin tutar belge oluşturulduğunda <see cref="TaxCalculationHelper"/> ile yeniden hesaplanır.
/// </summary>
public static class OrderTaxHelper
{
    public static decimal EstimateTax(decimal netTotal, IReadOnlyList<TaxDefinition> defaultTaxes)
    {
        if (netTotal <= 0 || defaultTaxes.Count == 0)
            return 0m;

        var total = defaultTaxes.Sum(t => t.CalculationType == TaxCalculationType.Percentage
            ? netTotal * t.DefaultValue / 100m
            : t.DefaultValue);

        return decimal.Round(total, 2, MidpointRounding.AwayFromZero);
    }
}
