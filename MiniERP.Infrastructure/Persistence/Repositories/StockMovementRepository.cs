using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class StockMovementRepository : IStockMovementRepository
{
    private readonly ApplicationDbContext _context;
    public StockMovementRepository(ApplicationDbContext context) { _context = context; }

    public async Task<IEnumerable<StockMovement>> GetAllAsync()
    {
        return await _context.StockMovements
            .Include(m => m.Product)
            .Include(m => m.Warehouse)
            .Include(m => m.Customer)
            .Include(m => m.Taxes)
            .OrderByDescending(m => m.CreatedAt) // En yeni hareketler en üstte gelsin
            .ToListAsync();
    }

    public async Task<StockMovement?> GetByIdAsync(Guid id) =>
        await _context.StockMovements
            .Include(m => m.Lots)
                .ThenInclude(l => l.InventoryLot)
            .FirstOrDefaultAsync(m => m.Id == id);

    public async Task AddAsync(StockMovement entity) => await _context.StockMovements.AddAsync(entity);
    public void Delete(StockMovement entity) => _context.StockMovements.Remove(entity);
    public async Task<bool> SaveChangesAsync() => await _context.SaveChangesAsync() > 0;
    public async Task<bool> ExistsForProductAsync(Guid productId) =>
        await _context.StockMovements.AnyAsync(m => m.ProductId == productId);

    public async Task DeleteByProductIdsAsync(IEnumerable<Guid> productIds)
    {
        var movements = await _context.StockMovements
            .Where(m => productIds.Contains(m.ProductId))
            .ToListAsync();
        _context.StockMovements.RemoveRange(movements);
    }
}