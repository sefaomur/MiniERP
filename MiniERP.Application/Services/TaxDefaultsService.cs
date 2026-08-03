using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class TaxDefaultsService : ITaxDefaultsService
{
    private readonly ITaxDefinitionRepository _taxDefinitionRepository;

    public TaxDefaultsService(ITaxDefinitionRepository taxDefinitionRepository)
    {
        _taxDefinitionRepository = taxDefinitionRepository;
    }

    public async Task<IReadOnlyList<TaxDefinition>> GetDefaultDefinitionsAsync(TaxApplicability applicability)
    {
        var all = await _taxDefinitionRepository.GetAllAsync();
        return all
            .Where(t => t.IsDefault
                && t.IsActive
                && (t.Applicability == applicability || t.Applicability == TaxApplicability.Both))
            .OrderBy(t => t.Name)
            .ToList();
    }

    public async Task<List<SelectedTaxDto>> GetDefaultSelectionAsync(TaxApplicability applicability)
    {
        var definitions = await GetDefaultDefinitionsAsync(applicability);
        return definitions
            .Select(t => new SelectedTaxDto { TaxDefinitionId = t.Id, Value = t.DefaultValue })
            .ToList();
    }
}
