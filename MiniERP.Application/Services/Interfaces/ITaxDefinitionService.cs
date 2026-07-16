using MiniERP.Application.DTOs.TaxDefinition;

namespace MiniERP.Application.Services.Interfaces;

public interface ITaxDefinitionService
{
    Task<IEnumerable<TaxDefinitionDto>> GetAllAsync();
    Task<TaxDefinitionDto?> GetByIdAsync(Guid id);
    Task<TaxDefinitionDto> CreateAsync(CreateTaxDefinitionDto dto);
    Task UpdateAsync(Guid id, UpdateTaxDefinitionDto dto);
    Task DeleteAsync(Guid id);
}
