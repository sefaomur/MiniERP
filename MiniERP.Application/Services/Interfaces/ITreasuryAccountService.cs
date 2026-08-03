using MiniERP.Application.DTOs.Treasury;

namespace MiniERP.Application.Services.Interfaces;

public interface ITreasuryAccountService
{
    Task EnsureDefaultsAsync();
    Task<IReadOnlyList<TreasuryAccountDto>> GetAllAsync(bool activeOnly = false);
    Task<TreasuryAccountDto> CreateAsync(CreateTreasuryAccountDto dto);
    Task<TreasuryAccountDto> UpdateAsync(Guid id, UpdateTreasuryAccountDto dto);
}

public interface IAccountReconciliationService
{
    Task<ReconciliationPreviewDto> PreviewAsync(Guid accountId, DateTime periodStart, DateTime periodEnd);
    Task<AccountReconciliationDto> CreateAsync(CreateReconciliationDto dto);
    Task<IReadOnlyList<AccountReconciliationDto>> GetByAccountAsync(Guid accountId);
}
