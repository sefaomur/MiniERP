using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class WarehouseRepository : IWarehouseRepository
{
    private readonly ApplicationDbContext _context;
    public WarehouseRepository(ApplicationDbContext context) => _context = context;

    public async Task<IReadOnlyList<Warehouse>> GetAllAsync() =>
        await _context.Warehouses.OrderByDescending(w => w.IsDefault).ThenBy(w => w.Name).ToListAsync();

    public async Task<Warehouse?> GetByIdAsync(Guid id) =>
        await _context.Warehouses.FirstOrDefaultAsync(w => w.Id == id);

    public async Task<Warehouse?> GetDefaultAsync() =>
        await _context.Warehouses.FirstOrDefaultAsync(w => w.IsDefault && w.IsActive)
        ?? await _context.Warehouses.FirstOrDefaultAsync(w => w.IsActive);

    public async Task<Warehouse?> GetByCodeAsync(string code) =>
        await _context.Warehouses.FirstOrDefaultAsync(w => w.Code == code);

    public async Task AddAsync(Warehouse warehouse) => await _context.Warehouses.AddAsync(warehouse);

    public void Update(Warehouse warehouse) => _context.Warehouses.Update(warehouse);

    public async Task<int> CountActiveAsync() =>
        await _context.Warehouses.CountAsync(w => w.IsActive);
}

public class ProductStockRepository : IProductStockRepository
{
    private readonly ApplicationDbContext _context;
    public ProductStockRepository(ApplicationDbContext context) => _context = context;

    public async Task<ProductStock?> GetAsync(Guid productId, Guid warehouseId) =>
        await _context.ProductStocks.FirstOrDefaultAsync(s => s.ProductId == productId && s.WarehouseId == warehouseId);

    public async Task<IReadOnlyList<ProductStock>> GetByProductAsync(Guid productId) =>
        await _context.ProductStocks
            .Include(s => s.Warehouse)
            .Where(s => s.ProductId == productId && s.Quantity != 0)
            .OrderBy(s => s.Warehouse!.Name)
            .ToListAsync();

    public async Task<IReadOnlyList<ProductStock>> GetAllAsync() =>
        await _context.ProductStocks
            .Include(s => s.Product)
            .Include(s => s.Warehouse)
            .ToListAsync();

    public async Task AddAsync(ProductStock stock) => await _context.ProductStocks.AddAsync(stock);

    public async Task<int> SumQuantityAsync(Guid productId) =>
        await _context.ProductStocks.Where(s => s.ProductId == productId).SumAsync(s => (int?)s.Quantity) ?? 0;
}

public class StockTransferRepository : IStockTransferRepository
{
    private readonly ApplicationDbContext _context;
    public StockTransferRepository(ApplicationDbContext context) => _context = context;

    public async Task<IReadOnlyList<StockTransfer>> GetAllAsync() =>
        await _context.StockTransfers
            .Include(t => t.FromWarehouse)
            .Include(t => t.ToWarehouse)
            .Include(t => t.Lines).ThenInclude(l => l.Product)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

    public async Task<StockTransfer?> GetByIdAsync(Guid id) =>
        await _context.StockTransfers
            .Include(t => t.FromWarehouse)
            .Include(t => t.ToWarehouse)
            .Include(t => t.Lines).ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(t => t.Id == id);

    public async Task AddAsync(StockTransfer transfer) => await _context.StockTransfers.AddAsync(transfer);

    public void Update(StockTransfer transfer) => _context.StockTransfers.Update(transfer);
}
