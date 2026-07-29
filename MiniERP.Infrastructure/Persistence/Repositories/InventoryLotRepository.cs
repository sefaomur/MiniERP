using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class InventoryLotRepository : IInventoryLotRepository
{
    private readonly ApplicationDbContext _context;

    public InventoryLotRepository(ApplicationDbContext context) => _context = context;

    public async Task<IReadOnlyList<InventoryLot>> GetByProductIdAsync(Guid productId) =>
        await _context.InventoryLots
            .Include(l => l.Warehouse)
            .Where(l => l.ProductId == productId)
            .OrderBy(l => l.Warehouse!.Name)
            .ThenBy(l => l.ExpiryDate == null)
            .ThenBy(l => l.ExpiryDate)
            .ThenBy(l => l.CreatedAt)
            .ToListAsync();

    public async Task<InventoryLot?> GetByProductWarehouseAndLotAsync(Guid productId, Guid warehouseId, string lotNumber)
    {
        var normalized = lotNumber.Trim();
        return await _context.InventoryLots
            .FirstOrDefaultAsync(l =>
                l.ProductId == productId &&
                l.WarehouseId == warehouseId &&
                l.LotNumber == normalized);
    }

    public async Task<IReadOnlyList<InventoryLot>> GetAvailableFefoAsync(Guid productId, Guid warehouseId)
    {
        var today = DateTime.UtcNow.Date;
        return await _context.InventoryLots
            .Where(l =>
                l.ProductId == productId &&
                l.WarehouseId == warehouseId &&
                l.Quantity > 0 &&
                (l.ExpiryDate == null || l.ExpiryDate >= today))
            .OrderBy(l => l.ExpiryDate == null)
            .ThenBy(l => l.ExpiryDate)
            .ThenBy(l => l.CreatedAt)
            .ToListAsync();
    }

    public async Task AddAsync(InventoryLot lot) =>
        await _context.InventoryLots.AddAsync(lot);
}
