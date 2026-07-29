using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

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
            .Include(p => p.Allocations)
                .ThenInclude(a => a.Invoice)
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync();

    public async Task<Payment?> GetByIdAsync(Guid id) =>
        await _context.Payments
            .Include(p => p.Customer)
            .Include(p => p.Allocations)
                .ThenInclude(a => a.Invoice)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<IReadOnlyList<Payment>> GetByCustomerAsync(Guid customerId) =>
        await _context.Payments
            .Include(p => p.Allocations)
            .Where(p => p.CustomerId == customerId)
            .OrderBy(p => p.PaymentDate)
            .ToListAsync();

    public async Task AddAsync(Payment payment) => await _context.Payments.AddAsync(payment);

    public void Remove(Payment payment) => _context.Payments.Remove(payment);
}
