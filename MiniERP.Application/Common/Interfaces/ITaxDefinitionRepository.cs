using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface ITaxDefinitionRepository
{
    Task<IEnumerable<TaxDefinition>> GetAllAsync();
    Task<TaxDefinition?> GetByIdAsync(Guid id);
    Task<List<TaxDefinition>> GetByIdsAsync(IEnumerable<Guid> ids);
    Task<bool> CodeExistsAsync(string code, Guid? excludeId = null);
    Task AddAsync(TaxDefinition entity);
    void Update(TaxDefinition entity);
    void Delete(TaxDefinition entity);
    Task<bool> SaveChangesAsync();
}
