using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class InvoiceRepository : IInvoiceRepository
{
    private readonly ApplicationDbContext _context;
    public InvoiceRepository(ApplicationDbContext context) { _context = context; }

    public async Task<IEnumerable<Invoice>> GetAllAsync() =>
        await _context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Lines)
                .ThenInclude(l => l.Taxes)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();

    public async Task<Invoice?> GetByIdAsync(Guid id) =>
        await _context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Lines)
                .ThenInclude(l => l.Taxes)
            .FirstOrDefaultAsync(i => i.Id == id);

    public async Task AddAsync(Invoice invoice) => await _context.Invoices.AddAsync(invoice);
    public void Delete(Invoice invoice) => _context.Invoices.Remove(invoice);
    public async Task<int> CountAsync() => await _context.Invoices.CountAsync();
    public async Task<bool> ExternalNumberExistsAsync(Guid customerId, string externalInvoiceNumber) =>
        await _context.Invoices.AnyAsync(i =>
            i.CustomerId == customerId &&
            i.ExternalInvoiceNumber == externalInvoiceNumber);
    public async Task<bool> SaveChangesAsync() => await _context.SaveChangesAsync() > 0;
}
