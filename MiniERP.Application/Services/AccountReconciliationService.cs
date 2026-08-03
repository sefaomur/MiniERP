using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Treasury;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class AccountReconciliationService : IAccountReconciliationService
{
    private readonly ITreasuryAccountRepository _accounts;
    private readonly IAccountReconciliationRepository _reconciliations;
    private readonly IPaymentRepository _payments;
    private readonly IAuditService _audit;
    private readonly IUnitOfWork _uow;

    public AccountReconciliationService(
        ITreasuryAccountRepository accounts,
        IAccountReconciliationRepository reconciliations,
        IPaymentRepository payments,
        IAuditService audit,
        IUnitOfWork uow)
    {
        _accounts = accounts;
        _reconciliations = reconciliations;
        _payments = payments;
        _audit = audit;
        _uow = uow;
    }

    public async Task<ReconciliationPreviewDto> PreviewAsync(Guid accountId, DateTime periodStart, DateTime periodEnd)
    {
        var account = await _accounts.GetByIdAsync(accountId)
            ?? throw new NotFoundException("Hesap bulunamadı.");

        NormalizeRange(ref periodStart, ref periodEnd);
        var opening = await ResolveOpeningBalanceAsync(accountId, periodStart);
        var movements = await LoadMovementsAsync(accountId, periodStart, periodEnd);
        var periodNet = movements.Sum(m => m.SignedAmount);

        return new ReconciliationPreviewDto
        {
            AccountId = account.Id,
            AccountName = account.Name,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            OpeningBalance = opening,
            PeriodNet = periodNet,
            SystemClosingBalance = opening + periodNet,
            Movements = movements
        };
    }

    public async Task<AccountReconciliationDto> CreateAsync(CreateReconciliationDto dto)
    {
        var account = await _accounts.GetByIdAsync(dto.AccountId)
            ?? throw new NotFoundException("Hesap bulunamadı.");

        var start = dto.PeriodStart;
        var end = dto.PeriodEnd;
        NormalizeRange(ref start, ref end);

        var preview = await PreviewAsync(dto.AccountId, start, end);
        var difference = dto.ExpectedClosingBalance - preview.SystemClosingBalance;
        var matched = Math.Abs(difference) < 0.01m;

        if (!matched && !dto.ForceReconcile)
            throw new BusinessRuleException(
                $"Sistem bakiyesi ({preview.SystemClosingBalance:N2}) ile ekstre ({dto.ExpectedClosingBalance:N2}) " +
                $"uyuşmuyor (fark {difference:N2}). Farkı kabul etmek için gerekçe ile zorla kaydedin.");

        if (!matched && string.IsNullOrWhiteSpace(dto.Notes))
            throw new BusinessRuleException("Farklı mutabakat için açıklama zorunludur.");

        var entity = new AccountReconciliation
        {
            AccountId = account.Id,
            PeriodStart = start,
            PeriodEnd = end,
            StatementDate = end,
            OpeningBalance = preview.OpeningBalance,
            ExpectedClosingBalance = dto.ExpectedClosingBalance,
            SystemClosingBalance = preview.SystemClosingBalance,
            Difference = difference,
            IsReconciled = true,
            ReconciledAt = DateTime.UtcNow,
            Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim()
        };

        await _reconciliations.AddAsync(entity);
        await _audit.LogAsync(
            AuditActions.Approved,
            "AccountReconciliation",
            entity.Id,
            account.Name,
            matched
                ? $"Mutabakat tamam ({start:d}–{end:d})."
                : $"Mutabakat farkla kaydedildi ({difference:N2}): {entity.Notes}");
        await _uow.SaveChangesAsync();

        return Map(entity, account.Name);
    }

    public async Task<IReadOnlyList<AccountReconciliationDto>> GetByAccountAsync(Guid accountId)
    {
        var account = await _accounts.GetByIdAsync(accountId)
            ?? throw new NotFoundException("Hesap bulunamadı.");
        var list = await _reconciliations.GetByAccountAsync(accountId);
        return list.Select(r => Map(r, account.Name)).ToList();
    }

    private async Task<decimal> ResolveOpeningBalanceAsync(Guid accountId, DateTime periodStart)
    {
        var last = await _reconciliations.GetLatestReconciledAsync(accountId);
        if (last != null && last.PeriodEnd.Date < periodStart.Date)
            return last.ExpectedClosingBalance;

        // Önceki gün sonu sistem bakiyesi
        var dayBefore = periodStart.Date.AddTicks(-1);
        return await _payments.GetAccountBalanceAsync(accountId, dayBefore);
    }

    private async Task<List<AccountMovementDto>> LoadMovementsAsync(
        Guid accountId, DateTime periodStart, DateTime periodEnd)
    {
        var payments = await _payments.GetByAccountAsync(accountId, periodEnd);
        return payments
            .Where(p => !p.IsCancelled &&
                        p.PaymentDate.Date >= periodStart.Date &&
                        p.PaymentDate.Date <= periodEnd.Date)
            .OrderBy(p => p.PaymentDate)
            .ThenBy(p => p.PaymentNumber)
            .Select(p => new AccountMovementDto
            {
                PaymentId = p.Id,
                PaymentNumber = p.PaymentNumber,
                PaymentDate = p.PaymentDate,
                Direction = p.Direction,
                CustomerName = p.Customer?.Name ?? "—",
                Amount = p.Amount,
                SignedAmount = p.Direction == PaymentDirection.Incoming ? p.Amount : -p.Amount,
                ReferenceNumber = p.ReferenceNumber,
                Description = p.Description
            })
            .ToList();
    }

    private static void NormalizeRange(ref DateTime start, ref DateTime end)
    {
        start = start.Date;
        end = end.Date;
        if (end < start)
            throw new BusinessRuleException("Dönem bitişi başlangıçtan önce olamaz.");
    }

    private static AccountReconciliationDto Map(AccountReconciliation r, string accountName) => new()
    {
        Id = r.Id,
        AccountId = r.AccountId,
        AccountName = accountName,
        PeriodStart = r.PeriodStart,
        PeriodEnd = r.PeriodEnd,
        StatementDate = r.StatementDate,
        OpeningBalance = r.OpeningBalance,
        ExpectedClosingBalance = r.ExpectedClosingBalance,
        SystemClosingBalance = r.SystemClosingBalance,
        Difference = r.Difference,
        IsReconciled = r.IsReconciled,
        ReconciledAt = r.ReconciledAt,
        Notes = r.Notes,
        CreatedAt = r.CreatedAt
    };
}
