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
            .Include(i => i.SourcePurchaseOrder)
            .Include(i => i.SourceSalesOrder)
            .Include(i => i.SourceInvoice)
            .Include(i => i.Lines)
                .ThenInclude(l => l.Taxes)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();

    public async Task<Invoice?> GetByIdAsync(Guid id) =>
        await _context.Invoices
            .Include(i => i.Customer)
            .Include(i => i.SourceWaybill)
            .Include(i => i.SourcePurchaseOrder)
            .Include(i => i.SourceSalesOrder)
            .Include(i => i.SourceInvoice)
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
            // İptal/ret edilmiş fatura irsaliyeyi bloke etmez; yeniden faturalandırılabilir.
            .FirstOrDefaultAsync(i => i.SourceWaybillId == waybillId &&
                i.Status != InvoiceStatus.Cancelled &&
                i.Status != InvoiceStatus.Rejected);

    public async Task<IReadOnlyList<Invoice>> GetByCustomerAsync(Guid customerId) =>
        await _context.Invoices
            .Where(i => i.CustomerId == customerId &&
                (i.DocumentKind == DocumentKind.Invoice ||
                 i.DocumentKind == DocumentKind.CreditNote ||
                 i.DocumentKind == DocumentKind.DebitNote))
            .OrderBy(i => i.IssueDate)
            .ToListAsync();

    public async Task<IReadOnlyList<Invoice>> GetDocumentsByCustomerAsync(Guid customerId) =>
        await _context.Invoices
            .Include(i => i.SourceWaybill)
            .Include(i => i.SourcePurchaseOrder)
            .Include(i => i.SourceSalesOrder)
            .Include(i => i.SourceInvoice)
            .Include(i => i.Lines)
            .Where(i => i.CustomerId == customerId)
            .OrderByDescending(i => i.IssueDate)
            .ThenByDescending(i => i.CreatedAt)
            .ToListAsync();

    public async Task<IReadOnlyList<Invoice>> GetOpenByCustomerAsync(Guid customerId, InvoiceType type) =>
        await _context.Invoices
            .Where(i =>
                i.CustomerId == customerId &&
                (i.DocumentKind == DocumentKind.Invoice || i.DocumentKind == DocumentKind.DebitNote) &&
                i.Type == type &&
                i.Status != InvoiceStatus.Draft &&
                i.Status != InvoiceStatus.PendingWarehouse &&
                i.Status != InvoiceStatus.Cancelled &&
                i.Status != InvoiceStatus.Rejected &&
                i.GrandTotal > i.PaidAmount)
            .OrderBy(i => i.IssueDate)
            .ThenBy(i => i.InvoiceNumber)
            .ToListAsync();

    public async Task<IReadOnlyList<Invoice>> GetOpenAsync(InvoiceType type) =>
        await _context.Invoices
            .Include(i => i.Customer)
            .Where(i =>
                (i.DocumentKind == DocumentKind.Invoice || i.DocumentKind == DocumentKind.DebitNote) &&
                i.Type == type &&
                i.Status != InvoiceStatus.Draft &&
                i.Status != InvoiceStatus.PendingWarehouse &&
                i.Status != InvoiceStatus.Cancelled &&
                i.Status != InvoiceStatus.Rejected &&
                i.GrandTotal > i.PaidAmount)
            .OrderBy(i => i.IssueDate)
            .ThenBy(i => i.InvoiceNumber)
            .ToListAsync();

    public async Task<bool> ExternalNumberExistsAsync(
        Guid customerId,
        string externalInvoiceNumber,
        DocumentKind documentKind) =>
        await _context.Invoices.AnyAsync(i =>
            i.CustomerId == customerId &&
            i.ExternalInvoiceNumber == externalInvoiceNumber &&
            i.DocumentKind == documentKind &&
            i.Status != InvoiceStatus.Cancelled &&
            i.Status != InvoiceStatus.Rejected);
    public async Task<bool> AnyForCustomerAsync(Guid customerId) =>
        await _context.Invoices.AnyAsync(i => i.CustomerId == customerId);

    public async Task<bool> SaveChangesAsync() => await _context.SaveChangesAsync() > 0;
}
