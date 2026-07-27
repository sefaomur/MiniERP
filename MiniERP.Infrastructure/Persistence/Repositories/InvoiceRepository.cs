using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class InvoiceRepository : IInvoiceRepository
{
    private readonly ApplicationDbContext _context;
    public InvoiceRepository(ApplicationDbContext context) { _context = context; }

    public async Task<IEnumerable<Invoice>> GetAllAsync() =>
        await _context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.SourceWaybill)
            .Include(i => i.Lines)
                .ThenInclude(l => l.Taxes)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();

    public async Task<Invoice?> GetByIdAsync(Guid id) =>
        await _context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.SourceWaybill)
            .Include(i => i.Lines)
                .ThenInclude(l => l.Taxes)
            .FirstOrDefaultAsync(i => i.Id == id);

    public async Task AddAsync(Invoice invoice) => await _context.Invoices.AddAsync(invoice);
    public void Delete(Invoice invoice) => _context.Invoices.Remove(invoice);

    public async Task<Invoice?> GetBySourceWaybillIdAsync(Guid waybillId) =>
        await _context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Lines)
                .ThenInclude(l => l.Taxes)
            .FirstOrDefaultAsync(i => i.SourceWaybillId == waybillId);

    public async Task<bool> ExternalNumberExistsAsync(
        Guid customerId,
        string externalInvoiceNumber,
        DocumentKind documentKind) =>
        await _context.Invoices.AnyAsync(i =>
            i.CustomerId == customerId &&
            i.ExternalInvoiceNumber == externalInvoiceNumber &&
            i.DocumentKind == documentKind);
    public async Task<bool> SaveChangesAsync() => await _context.SaveChangesAsync() > 0;
}
