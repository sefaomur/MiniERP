using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class SalesOrderRepository : ISalesOrderRepository
{
    private readonly ApplicationDbContext _context;

    public SalesOrderRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<SalesOrder>> GetAllAsync() =>
        await _context.SalesOrders
            .Include(o => o.Customer)
            .Include(o => o.Warehouse)
            .Include(o => o.FulfilledInvoice)
            .Include(o => o.Lines)
                .ThenInclude(l => l.Product)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();

    public async Task<SalesOrder?> GetByIdAsync(Guid id) =>
        await _context.SalesOrders
            .Include(o => o.Customer)
            .Include(o => o.Warehouse)
            .Include(o => o.FulfilledInvoice)
            .Include(o => o.Lines)
                .ThenInclude(l => l.Product)
            .FirstOrDefaultAsync(o => o.Id == id);

    public async Task<SalesOrder?> GetByFulfilledInvoiceIdAsync(Guid invoiceId) =>
        await _context.SalesOrders
            .Include(o => o.Lines)
                .ThenInclude(l => l.Product)
            .Include(o => o.Warehouse)
            .FirstOrDefaultAsync(o => o.FulfilledInvoiceId == invoiceId);

    public async Task AddAsync(SalesOrder order) =>
        await _context.SalesOrders.AddAsync(order);

    public void Remove(SalesOrder order) =>
        _context.SalesOrders.Remove(order);

    public void RemoveLines(IEnumerable<SalesOrderLine> lines) =>
        _context.SalesOrderLines.RemoveRange(lines);
}
