using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Payment;
using MiniERP.Application.Services;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class PaymentServiceTests
{
    private readonly Mock<IPaymentRepository> _paymentRepo = new();
    private readonly Mock<IInvoiceRepository> _invoiceRepo = new();
    private readonly Mock<ICustomerRepository> _customerRepo = new();
    private readonly Mock<ITreasuryAccountRepository> _treasuryRepo = new();
    private readonly Mock<IDocumentNumberService> _docNumbers = new();
    private readonly Mock<IAuditService> _audit = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private readonly Guid _cashAccountId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    private PaymentService CreateService()
    {
        _docNumbers.Setup(d => d.NextAsync(It.IsAny<string>()))
            .ReturnsAsync((string t) => $"{t}-2026-000001");
        _audit.Setup(a => a.LogAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);
        _treasuryRepo.Setup(t => t.GetDefaultAsync(TreasuryAccountType.Cash))
            .ReturnsAsync(new TreasuryAccount { Id = _cashAccountId, Name = "Kasa", Type = TreasuryAccountType.Cash, IsActive = true });
        _treasuryRepo.Setup(t => t.GetDefaultAsync(TreasuryAccountType.Bank))
            .ReturnsAsync(new TreasuryAccount { Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"), Name = "Banka", Type = TreasuryAccountType.Bank, IsActive = true });
        _treasuryRepo.Setup(t => t.GetByIdAsync(_cashAccountId))
            .ReturnsAsync(new TreasuryAccount { Id = _cashAccountId, Name = "Kasa", Type = TreasuryAccountType.Cash, IsActive = true });

        return new(
            _paymentRepo.Object,
            _invoiceRepo.Object,
            _customerRepo.Object,
            _treasuryRepo.Object,
            _docNumbers.Object,
            _audit.Object,
            _unitOfWork.Object);
    }

    private static Customer Customer(Guid id) => new() { Id = id, Name = "Müşteri", Type = CustomerType.Customer };

    private static Invoice SalesInvoice(decimal total, decimal paid = 0, DateTime? date = null) => new()
    {
        Id = Guid.NewGuid(),
        InvoiceNumber = $"SAT-2026-{Guid.NewGuid().ToString("N")[..6]}",
        Type = InvoiceType.Sales,
        DocumentKind = DocumentKind.Invoice,
        Status = InvoiceStatus.Issued,
        GrandTotal = total,
        PaidAmount = paid,
        IssueDate = date ?? DateTime.UtcNow
    };

    [Fact]
    public async Task CreateAsync_AutoAllocates_OldestInvoiceFirst()
    {
        var customerId = Guid.NewGuid();
        var older = SalesInvoice(300, date: DateTime.UtcNow.AddDays(-10));
        var newer = SalesInvoice(500, date: DateTime.UtcNow.AddDays(-2));

        _customerRepo.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync(Customer(customerId));
        _invoiceRepo.Setup(r => r.GetOpenByCustomerAsync(customerId, InvoiceType.Sales))
            .ReturnsAsync(new List<Invoice> { older, newer });

        Payment? saved = null;
        _paymentRepo.Setup(r => r.AddAsync(It.IsAny<Payment>()))
            .Callback<Payment>(p => saved = p)
            .Returns(Task.CompletedTask);
        _paymentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(() => saved);

        var result = await CreateService().CreateAsync(new CreatePaymentDto
        {
            CustomerId = customerId,
            Direction = PaymentDirection.Incoming,
            Amount = 400
        });

        Assert.StartsWith("THS-", result.PaymentNumber);
        Assert.Equal(2, saved!.Allocations.Count);
        Assert.Equal(300, saved.Allocations.First(a => a.InvoiceId == older.Id).Amount);
        Assert.Equal(100, saved.Allocations.First(a => a.InvoiceId == newer.Id).Amount);

        // Eski fatura kapandı, yenisi kısmi kaldı.
        Assert.Equal(InvoiceStatus.Paid, older.Status);
        Assert.Equal(0, older.RemainingAmount);
        Assert.Equal(InvoiceStatus.Issued, newer.Status);
        Assert.Equal(400, newer.RemainingAmount);
    }

    [Fact]
    public async Task CreateAsync_AmountAboveOpenTotal_KeepsRestAsAdvance()
    {
        var customerId = Guid.NewGuid();
        var invoice = SalesInvoice(200);

        _customerRepo.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync(Customer(customerId));
        _invoiceRepo.Setup(r => r.GetOpenByCustomerAsync(customerId, InvoiceType.Sales))
            .ReturnsAsync(new List<Invoice> { invoice });

        Payment? saved = null;
        _paymentRepo.Setup(r => r.AddAsync(It.IsAny<Payment>()))
            .Callback<Payment>(p => saved = p)
            .Returns(Task.CompletedTask);
        _paymentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(() => saved);

        var result = await CreateService().CreateAsync(new CreatePaymentDto
        {
            CustomerId = customerId,
            Direction = PaymentDirection.Incoming,
            Amount = 500
        });

        Assert.Equal(200, result.AllocatedAmount);
        Assert.Equal(300, result.UnallocatedAmount);
        Assert.Equal(InvoiceStatus.Paid, invoice.Status);
    }

    [Fact]
    public async Task CreateAsync_ExplicitAllocationAboveRemaining_Throws()
    {
        var customerId = Guid.NewGuid();
        var invoice = SalesInvoice(200, paid: 150);

        _customerRepo.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync(Customer(customerId));
        _invoiceRepo.Setup(r => r.GetByIdAsync(invoice.Id)).ReturnsAsync(invoice);

        var service = CreateService();

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new CreatePaymentDto
        {
            CustomerId = customerId,
            Direction = PaymentDirection.Incoming,
            Amount = 100,
            Allocations = [new CreatePaymentAllocationDto { InvoiceId = invoice.Id, Amount = 100 }]
        }));

        Assert.Equal(150, invoice.PaidAmount);
    }

    [Fact]
    public async Task CreateAsync_IncomingToSupplier_Throws()
    {
        var supplierId = Guid.NewGuid();
        _customerRepo.Setup(r => r.GetByIdAsync(supplierId))
            .ReturnsAsync(new Customer { Id = supplierId, Name = "Tedarikçi", Type = CustomerType.Supplier });

        var service = CreateService();

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new CreatePaymentDto
        {
            CustomerId = supplierId,
            Direction = PaymentDirection.Incoming,
            Amount = 100
        }));
    }

    [Fact]
    public async Task CancelAsync_ReversesAllocationsAndReopensInvoice()
    {
        var invoice = SalesInvoice(400, paid: 400);
        invoice.Status = InvoiceStatus.Paid;

        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            PaymentNumber = "THS-2026-000001",
            CustomerId = Guid.NewGuid(),
            Direction = PaymentDirection.Incoming,
            Amount = 400,
            Allocations = [new PaymentAllocation { InvoiceId = invoice.Id, Amount = 400 }]
        };

        _paymentRepo.Setup(r => r.GetByIdAsync(payment.Id)).ReturnsAsync(payment);
        _invoiceRepo.Setup(r => r.GetByIdAsync(invoice.Id)).ReturnsAsync(invoice);

        await CreateService().CancelAsync(payment.Id, new CancelPaymentDto { Reason = "Yanlış cari" });

        Assert.Equal(0, invoice.PaidAmount);
        Assert.Equal(InvoiceStatus.Issued, invoice.Status);
        Assert.True(payment.IsCancelled);
        Assert.Equal("Yanlış cari", payment.CancellationReason);
        _paymentRepo.Verify(r => r.Remove(It.IsAny<Payment>()), Times.Never);
    }

    [Fact]
    public async Task CancelAsync_AlreadyCancelled_Throws()
    {
        var payment = new Payment
        {
            Id = Guid.NewGuid(),
            PaymentNumber = "THS-2026-000002",
            CustomerId = Guid.NewGuid(),
            Direction = PaymentDirection.Incoming,
            Amount = 100,
            IsCancelled = true
        };

        _paymentRepo.Setup(r => r.GetByIdAsync(payment.Id)).ReturnsAsync(payment);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().CancelAsync(payment.Id, new CancelPaymentDto { Reason = "Tekrar" }));
    }

    [Fact]
    public async Task CancelAsync_EmptyReason_Throws()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().CancelAsync(Guid.NewGuid(), new CancelPaymentDto { Reason = "  " }));
    }

    [Fact]
    public async Task GetStatementAsync_BuildsRunningBalance()
    {
        var customerId = Guid.NewGuid();
        var invoice = SalesInvoice(1000, paid: 400, date: DateTime.UtcNow.AddDays(-5));

        _customerRepo.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync(Customer(customerId));
        _invoiceRepo.Setup(r => r.GetByCustomerAsync(customerId))
            .ReturnsAsync(new List<Invoice> { invoice });
        _paymentRepo.Setup(r => r.GetByCustomerAsync(customerId))
            .ReturnsAsync(new List<Payment>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    PaymentNumber = "THS-2026-000001",
                    CustomerId = customerId,
                    Direction = PaymentDirection.Incoming,
                    Amount = 400,
                    PaymentDate = DateTime.UtcNow.AddDays(-1)
                }
            });

        var statement = await CreateService().GetStatementAsync(customerId);

        Assert.Equal(2, statement.Lines.Count);
        Assert.Equal(1000, statement.TotalDebit);
        Assert.Equal(400, statement.TotalCredit);
        Assert.Equal(600, statement.Balance);
        Assert.Equal(1000, statement.Lines[0].RunningBalance);
        Assert.Equal(600, statement.Lines[1].RunningBalance);
    }

    [Fact]
    public async Task GetBalancesAsync_IgnoresDraftInvoices()
    {
        var customerId = Guid.NewGuid();
        var draft = SalesInvoice(900);
        draft.Status = InvoiceStatus.Draft;
        draft.CustomerId = customerId;

        var issued = SalesInvoice(500);
        issued.CustomerId = customerId;

        _customerRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Customer> { Customer(customerId) });
        _invoiceRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Invoice> { draft, issued });
        _paymentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Payment>
        {
            new()
            {
                CustomerId = customerId,
                Direction = PaymentDirection.Incoming,
                Amount = 200
            }
        });

        var balances = await CreateService().GetBalancesAsync();
        var balance = Assert.Single(balances);

        Assert.Equal(500, balance.TotalInvoiced);
        Assert.Equal(200, balance.TotalPaid);
        Assert.Equal(300, balance.Balance);
        Assert.Equal(1, balance.OpenInvoiceCount);
    }
}
