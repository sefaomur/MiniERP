using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class TaxDefinitionRepository : ITaxDefinitionRepository
{
    private readonly ApplicationDbContext _context;
    public TaxDefinitionRepository(ApplicationDbContext context) { _context = context; }

    public async Task<IEnumerable<TaxDefinition>> GetAllAsync() =>
        await _context.TaxDefinitions.OrderBy(t => t.Name).ToListAsync();

    public async Task<TaxDefinition?> GetByIdAsync(Guid id) =>
        await _context.TaxDefinitions.FirstOrDefaultAsync(t => t.Id == id);

    public async Task<List<TaxDefinition>> GetByIdsAsync(IEnumerable<Guid> ids) =>
        await _context.TaxDefinitions.Where(t => ids.Contains(t.Id)).ToListAsync();

    public async Task<bool> CodeExistsAsync(string code, Guid? excludeId = null) =>
        await _context.TaxDefinitions.AnyAsync(t =>
            t.Code == code && (!excludeId.HasValue || t.Id != excludeId.Value));

    public async Task AddAsync(TaxDefinition entity) => await _context.TaxDefinitions.AddAsync(entity);
    public void Update(TaxDefinition entity) => _context.TaxDefinitions.Update(entity);
    public void Delete(TaxDefinition entity) => _context.TaxDefinitions.Remove(entity);
    public async Task<bool> SaveChangesAsync() => await _context.SaveChangesAsync() > 0;
}
