using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Treasury;
using MiniERP.Application.Services;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class AccountReconciliationServiceTests
{
    private readonly Mock<ITreasuryAccountRepository> _accounts = new();
    private readonly Mock<IAccountReconciliationRepository> _recons = new();
    private readonly Mock<IPaymentRepository> _payments = new();
    private readonly Mock<IAuditService> _audit = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    private AccountReconciliationService CreateService()
    {
        _audit.Setup(a => a.LogAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        _uow.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);
        return new(_accounts.Object, _recons.Object, _payments.Object, _audit.Object, _uow.Object);
    }

    [Fact]
    public async Task CreateAsync_MatchingBalances_Reconciles()
    {
        var accountId = Guid.NewGuid();
        _accounts.Setup(a => a.GetByIdAsync(accountId))
            .ReturnsAsync(new TreasuryAccount { Id = accountId, Name = "Kasa", Type = TreasuryAccountType.Cash });
        _recons.Setup(r => r.GetLatestReconciledAsync(accountId)).ReturnsAsync((AccountReconciliation?)null);
        _payments.Setup(p => p.GetAccountBalanceAsync(accountId, It.IsAny<DateTime?>())).ReturnsAsync(0m);
        _payments.Setup(p => p.GetByAccountAsync(accountId, It.IsAny<DateTime?>()))
            .ReturnsAsync(new List<Payment>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    PaymentNumber = "THS-1",
                    Direction = PaymentDirection.Incoming,
                    Amount = 100,
                    PaymentDate = new DateTime(2026, 7, 15),
                    Customer = new Customer { Name = "Müşteri" }
                }
            });
        _recons.Setup(r => r.AddAsync(It.IsAny<AccountReconciliation>())).Returns(Task.CompletedTask);

        var result = await CreateService().CreateAsync(new CreateReconciliationDto
        {
            AccountId = accountId,
            PeriodStart = new DateTime(2026, 7, 1),
            PeriodEnd = new DateTime(2026, 7, 31),
            ExpectedClosingBalance = 100m
        });

        Assert.True(result.IsReconciled);
        Assert.Equal(0, result.Difference);
        Assert.Equal(100, result.SystemClosingBalance);
    }

    [Fact]
    public async Task CreateAsync_MismatchWithoutForce_Throws()
    {
        var accountId = Guid.NewGuid();
        _accounts.Setup(a => a.GetByIdAsync(accountId))
            .ReturnsAsync(new TreasuryAccount { Id = accountId, Name = "Banka" });
        _recons.Setup(r => r.GetLatestReconciledAsync(accountId)).ReturnsAsync((AccountReconciliation?)null);
        _payments.Setup(p => p.GetAccountBalanceAsync(accountId, It.IsAny<DateTime?>())).ReturnsAsync(0m);
        _payments.Setup(p => p.GetByAccountAsync(accountId, It.IsAny<DateTime?>()))
            .ReturnsAsync(new List<Payment>());

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().CreateAsync(new CreateReconciliationDto
            {
                AccountId = accountId,
                PeriodStart = new DateTime(2026, 7, 1),
                PeriodEnd = new DateTime(2026, 7, 31),
                ExpectedClosingBalance = 50m
            }));
    }
}
