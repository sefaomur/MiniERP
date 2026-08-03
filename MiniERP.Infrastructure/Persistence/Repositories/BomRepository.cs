using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class BomRepository : IBomRepository
{
    private readonly ApplicationDbContext _context;

    public BomRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Bom?> GetByProductIdAsync(Guid productId) =>
        await _context.Boms
            .Include(b => b.Product)
            .Include(b => b.Lines)
                .ThenInclude(l => l.ComponentProduct)
            .Include(b => b.Lines)
                .ThenInclude(l => l.BackflushOperation)
            .Include(b => b.Operations)
                .ThenInclude(o => o.Operation)
            .Include(b => b.Operations)
                .ThenInclude(o => o.WorkCenter)
            .FirstOrDefaultAsync(b => b.ProductId == productId);

    public async Task<Bom?> GetByIdWithLinesAsync(Guid bomId) =>
        await _context.Boms
            .Include(b => b.Lines)
            .Include(b => b.Operations)
            .FirstOrDefaultAsync(b => b.Id == bomId);

    public async Task<IReadOnlyList<Guid>> GetParentProductIdsUsingComponentAsync(Guid componentProductId) =>
        await _context.BomLines
            .Where(l => l.ComponentProductId == componentProductId)
            .Select(l => l.Bom!.ProductId)
            .Distinct()
            .ToListAsync();

    public async Task AddAsync(Bom bom) => await _context.Boms.AddAsync(bom);

    public void Remove(Bom bom) => _context.Boms.Remove(bom);

    public void RemoveLines(IEnumerable<BomLine> lines) => _context.BomLines.RemoveRange(lines);

    public void RemoveOperations(IEnumerable<BomOperation> operations) =>
        _context.BomOperations.RemoveRange(operations);
}
