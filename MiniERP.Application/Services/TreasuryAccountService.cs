using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Treasury;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class TreasuryAccountService : ITreasuryAccountService
{
    private readonly ITreasuryAccountRepository _accounts;
    private readonly IPaymentRepository _payments;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;

    public TreasuryAccountService(
        ITreasuryAccountRepository accounts,
        IPaymentRepository payments,
        IAuditService audit,
        IUnitOfWork uow)
    {
        _accounts = accounts;
        _payments = payments;
        _audit = audit;
        _uow = uow;
    }

    public async Task EnsureDefaultsAsync()
    {
        var existing = await _accounts.GetAllAsync();
        if (existing.Any(a => a.Type == TreasuryAccountType.Cash) &&
            existing.Any(a => a.Type == TreasuryAccountType.Bank))
            return;

        if (existing.All(a => a.Type != TreasuryAccountType.Cash))
            await _accounts.AddAsync(new TreasuryAccount { Name = "Kasa", Type = TreasuryAccountType.Cash });
        if (existing.All(a => a.Type != TreasuryAccountType.Bank))
            await _accounts.AddAsync(new TreasuryAccount { Name = "Banka", Type = TreasuryAccountType.Bank });

        await _uow.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<TreasuryAccountDto>> GetAllAsync(bool activeOnly = false)
    {
        await EnsureDefaultsAsync();
        var accounts = await _accounts.GetAllAsync(activeOnly);
        var result = new List<TreasuryAccountDto>();
        foreach (var a in accounts)
        {
            var balance = await _payments.GetAccountBalanceAsync(a.Id);
            result.Add(Map(a, balance));
        }
        return result;
    }

    public async Task<TreasuryAccountDto> CreateAsync(CreateTreasuryAccountDto dto)
    {
        var name = dto.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException("Hesap adı zorunludur.");

        var account = new TreasuryAccount
        {
            Name = name,
            Type = dto.Type,
            AccountNumber = string.IsNullOrWhiteSpace(dto.AccountNumber) ? null : dto.AccountNumber.Trim(),
            Iban = string.IsNullOrWhiteSpace(dto.Iban) ? null : dto.Iban.Trim(),
            IsActive = true
        };
        await _accounts.AddAsync(account);
        await _audit.LogAsync(AuditActions.Created, "TreasuryAccount", account.Id, account.Name, "Hazine hesabı oluşturuldu.");
        await _uow.SaveChangesAsync();
        return Map(account, 0);
    }

    public async Task<TreasuryAccountDto> UpdateAsync(Guid id, UpdateTreasuryAccountDto dto)
    {
        var account = await _accounts.GetByIdAsync(id)
            ?? throw new NotFoundException("Hesap bulunamadı.");
        var name = dto.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleException("Hesap adı zorunludur.");

        account.Name = name;
        account.AccountNumber = string.IsNullOrWhiteSpace(dto.AccountNumber) ? null : dto.AccountNumber.Trim();
        account.Iban = string.IsNullOrWhiteSpace(dto.Iban) ? null : dto.Iban.Trim();
        account.IsActive = dto.IsActive;
        account.UpdatedAt = DateTime.UtcNow;

        await _audit.LogAsync(AuditActions.Updated, "TreasuryAccount", account.Id, account.Name, "Hazine hesabı güncellendi.");
        await _uow.SaveChangesAsync();
        var balance = await _payments.GetAccountBalanceAsync(account.Id);
        return Map(account, balance);
    }

    private static TreasuryAccountDto Map(TreasuryAccount a, decimal balance) => new()
    {
        Id = a.Id,
        Name = a.Name,
        Type = a.Type,
        AccountNumber = a.AccountNumber,
        Iban = a.Iban,
        IsActive = a.IsActive,
        Balance = balance
    };
}
