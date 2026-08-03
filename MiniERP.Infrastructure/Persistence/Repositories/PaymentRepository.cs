using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly ApplicationDbContext _context;

    public PaymentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Payment>> GetAllAsync() =>
        await _context.Payments
            .Include(p => p.Customer)
            .Include(p => p.Account)
            .Include(p => p.Allocations)
                .ThenInclude(a => a.Invoice)
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync();

    public async Task<Payment?> GetByIdAsync(Guid id) =>
        await _context.Payments
            .Include(p => p.Customer)
            .Include(p => p.Account)
            .Include(p => p.Allocations)
                .ThenInclude(a => a.Invoice)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<IReadOnlyList<Payment>> GetByCustomerAsync(Guid customerId) =>
        await _context.Payments
            .Include(p => p.Account)
            .Include(p => p.Allocations)
                .ThenInclude(a => a.Invoice)
            .Where(p => p.CustomerId == customerId)
            .OrderBy(p => p.PaymentDate)
            .ToListAsync();

    public async Task<IReadOnlyList<Payment>> GetByAccountAsync(Guid accountId, DateTime? throughDate = null)
    {
        var query = _context.Payments
            .Include(p => p.Customer)
            .Where(p => p.AccountId == accountId);

        if (throughDate.HasValue)
            query = query.Where(p => p.PaymentDate <= throughDate.Value);

        return await query
            .OrderBy(p => p.PaymentDate)
            .ThenBy(p => p.PaymentNumber)
            .ToListAsync();
    }

    public async Task<decimal> GetAccountBalanceAsync(Guid accountId, DateTime? throughDate = null)
    {
        var query = _context.Payments.Where(p => p.AccountId == accountId && !p.IsCancelled);
        if (throughDate.HasValue)
            query = query.Where(p => p.PaymentDate <= throughDate.Value);

        var incoming = await query
            .Where(p => p.Direction == PaymentDirection.Incoming)
            .SumAsync(p => (decimal?)p.Amount) ?? 0m;
        var outgoing = await query
            .Where(p => p.Direction == PaymentDirection.Outgoing)
            .SumAsync(p => (decimal?)p.Amount) ?? 0m;
        return incoming - outgoing;
    }

    public async Task AddAsync(Payment payment) => await _context.Payments.AddAsync(payment);

    public void Remove(Payment payment) => _context.Payments.Remove(payment);
}
