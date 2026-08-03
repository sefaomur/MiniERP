using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class TreasuryAccountRepository : ITreasuryAccountRepository
{
    private readonly ApplicationDbContext _context;

    public TreasuryAccountRepository(ApplicationDbContext context) => _context = context;

    public async Task<IReadOnlyList<TreasuryAccount>> GetAllAsync(bool activeOnly = false)
    {
        var q = _context.TreasuryAccounts.AsQueryable();
        if (activeOnly)
            q = q.Where(a => a.IsActive);
        return await q.OrderBy(a => a.Type).ThenBy(a => a.Name).ToListAsync();
    }

    public async Task<TreasuryAccount?> GetByIdAsync(Guid id) =>
        await _context.TreasuryAccounts.FirstOrDefaultAsync(a => a.Id == id);

    public async Task<TreasuryAccount?> GetDefaultAsync(TreasuryAccountType type) =>
        await _context.TreasuryAccounts
            .Where(a => a.Type == type && a.IsActive)
            .OrderBy(a => a.CreatedAt)
            .FirstOrDefaultAsync();

    public async Task AddAsync(TreasuryAccount account) =>
        await _context.TreasuryAccounts.AddAsync(account);
}

public class AccountReconciliationRepository : IAccountReconciliationRepository
{
    private readonly ApplicationDbContext _context;

    public AccountReconciliationRepository(ApplicationDbContext context) => _context = context;

    public async Task<IReadOnlyList<AccountReconciliation>> GetByAccountAsync(Guid accountId) =>
        await _context.AccountReconciliations
            .Where(r => r.AccountId == accountId)
            .OrderByDescending(r => r.PeriodEnd)
            .ThenByDescending(r => r.CreatedAt)
            .ToListAsync();

    public async Task<AccountReconciliation?> GetLatestReconciledAsync(Guid accountId) =>
        await _context.AccountReconciliations
            .Where(r => r.AccountId == accountId && r.IsReconciled)
            .OrderByDescending(r => r.PeriodEnd)
            .ThenByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync();

    public async Task AddAsync(AccountReconciliation reconciliation) =>
        await _context.AccountReconciliations.AddAsync(reconciliation);
}
