using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class InventoryLotRepository : IInventoryLotRepository
{
    private readonly ApplicationDbContext _context;

    public InventoryLotRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<InventoryLot>> GetByProductIdAsync(Guid productId) =>
        await _context.InventoryLots
            .Where(l => l.ProductId == productId)
            .OrderBy(l => l.ExpiryDate == null)
            .ThenBy(l => l.ExpiryDate)
            .ThenBy(l => l.CreatedAt)
            .ToListAsync();

    public async Task<InventoryLot?> GetByProductAndLotNumberAsync(Guid productId, string lotNumber)
    {
        var normalized = lotNumber.Trim();
        return await _context.InventoryLots
            .FirstOrDefaultAsync(l => l.ProductId == productId && l.LotNumber == normalized);
    }

    public async Task<IReadOnlyList<InventoryLot>> GetAvailableFefoAsync(Guid productId) =>
        await _context.InventoryLots
            .Where(l => l.ProductId == productId && l.Quantity > 0)
            .OrderBy(l => l.ExpiryDate == null)
            .ThenBy(l => l.ExpiryDate)
            .ThenBy(l => l.CreatedAt)
            .ToListAsync();

    public async Task AddAsync(InventoryLot lot) =>
        await _context.InventoryLots.AddAsync(lot);
}
