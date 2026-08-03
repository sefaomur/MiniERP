using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services.Interfaces;

/// <summary>
/// Siparişten belge üretilirken uygulanacak varsayılan vergileri çözer.
/// Siparişte vergi seçimi yoktur; tenant'ın varsayılan vergi tanımları devreye girer.
/// </summary>
public interface ITaxDefaultsService
{
    Task<IReadOnlyList<TaxDefinition>> GetDefaultDefinitionsAsync(TaxApplicability applicability);
    Task<List<SelectedTaxDto>> GetDefaultSelectionAsync(TaxApplicability applicability);
}
