using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class OperationRepository : IOperationRepository
{
    private readonly ApplicationDbContext _context;

    public OperationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Operation>> GetAllAsync() =>
        await _context.Operations.OrderBy(o => o.Name).ToListAsync();

    public async Task<Operation?> GetByIdAsync(Guid id) =>
        await _context.Operations.FirstOrDefaultAsync(x => x.Id == id);

    public async Task AddAsync(Operation operation) =>
        await _context.Operations.AddAsync(operation);

    public void Update(Operation operation) =>
        _context.Operations.Update(operation);

    public void Delete(Operation operation) =>
        _context.Operations.Remove(operation);

    public async Task<bool> SaveChangesAsync() =>
        await _context.SaveChangesAsync() > 0;
}
