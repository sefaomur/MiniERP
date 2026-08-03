using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class PurchaseOrderRepository : IPurchaseOrderRepository
{
    private readonly ApplicationDbContext _context;

    public PurchaseOrderRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<PurchaseOrder>> GetAllAsync() =>
        await _context.PurchaseOrders
            .Include(o => o.Supplier)
            .Include(o => o.Warehouse)
            .Include(o => o.LastReceivedInvoice)
            .Include(o => o.Lines)
                .ThenInclude(l => l.Product)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

    public async Task<PurchaseOrder?> GetByIdAsync(Guid id) =>
        await _context.PurchaseOrders
            .Include(o => o.Supplier)
            .Include(o => o.Warehouse)
            .Include(o => o.LastReceivedInvoice)
            .Include(o => o.Lines)
                .ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

    public async Task<IReadOnlyList<PurchaseOrder>> GetBySupplierAsync(Guid supplierId) =>
        await _context.PurchaseOrders
            .Include(o => o.Lines)
                .ThenInclude(l => l.Product)
            .Where(o => o.SupplierId == supplierId)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

    public async Task AddAsync(PurchaseOrder order) =>
        await _context.PurchaseOrders.AddAsync(order);

    public void Remove(PurchaseOrder order) =>
        _context.PurchaseOrders.Remove(order);

    public void RemoveLines(IEnumerable<PurchaseOrderLine> lines) =>
        _context.PurchaseOrderLines.RemoveRange(lines);
}
