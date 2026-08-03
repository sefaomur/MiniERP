using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Common.Interfaces;

public interface ITreasuryAccountRepository
{
    Task<IReadOnlyList<TreasuryAccount>> GetAllAsync(bool activeOnly = false);
    Task<TreasuryAccount?> GetByIdAsync(Guid id);
    Task<TreasuryAccount?> GetDefaultAsync(TreasuryAccountType type);
    Task AddAsync(TreasuryAccount account);
}

public interface IAccountReconciliationRepository
{
    Task<IReadOnlyList<AccountReconciliation>> GetByAccountAsync(Guid accountId);
    Task<AccountReconciliation?> GetLatestReconciledAsync(Guid accountId);
    Task AddAsync(AccountReconciliation reconciliation);
}
