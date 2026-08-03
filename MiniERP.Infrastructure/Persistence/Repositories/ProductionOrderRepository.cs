using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class ProductionOrderRepository : IProductionOrderRepository
{
    private readonly ApplicationDbContext _context;

    public ProductionOrderRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<ProductionOrder>> GetAllAsync() =>
        await _context.ProductionOrders
            .Include(o => o.Product)
            .Include(o => o.Warehouse)
            .Include(o => o.SalesOrder)
            .Include(o => o.Lines)
                .ThenInclude(l => l.ComponentProduct)
            .Include(o => o.Operations)
            .Include(o => o.Confirmations)
                .ThenInclude(c => c.StockMovements)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

    public async Task<ProductionOrder?> GetByIdAsync(Guid id) =>
        await _context.ProductionOrders
            .Include(o => o.Product)
            .Include(o => o.Warehouse)
            .Include(o => o.SalesOrder)
            .Include(o => o.Lines)
                .ThenInclude(l => l.ComponentProduct)
            .Include(o => o.Operations)
            .Include(o => o.Confirmations)
                .ThenInclude(c => c.StockMovements)
            .FirstOrDefaultAsync(o => o.Id == id);

    public async Task AddAsync(ProductionOrder order) =>
        await _context.ProductionOrders.AddAsync(order);

    public async Task AddConfirmationAsync(ProductionOrderConfirmation confirmation) =>
        await _context.ProductionOrderConfirmations.AddAsync(confirmation);

    public void Remove(ProductionOrder order) =>
        _context.ProductionOrders.Remove(order);
}
