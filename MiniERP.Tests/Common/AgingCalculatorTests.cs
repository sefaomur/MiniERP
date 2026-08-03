using MiniERP.Application.Common;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Tests.Common;

public class AgingCalculatorTests
{
    private static readonly DateTime AsOf = new(2026, 7, 30);

    private static Invoice OpenInvoice(
        Guid customerId,
        string customerName,
        decimal grandTotal,
        decimal paid,
        DateTime? dueDate,
        DateTime? issueDate = null) => new()
        {
            Id = Guid.NewGuid(),
            InvoiceNumber = $"SAT-{Guid.NewGuid().ToString("N")[..4]}",
            CustomerId = customerId,
            Customer = new Customer { Id = customerId, Name = customerName },
            Type = InvoiceType.Sales,
            DocumentKind = DocumentKind.Invoice,
            Status = InvoiceStatus.Issued,
            IssueDate = issueDate ?? new DateTime(2026, 1, 1),
            DueDate = dueDate,
            GrandTotal = grandTotal,
            PaidAmount = paid
        };

    [Fact]
    public void Build_AssignsInvoicesToDueDateBuckets()
    {
        var customerId = Guid.NewGuid();
        var invoices = new[]
        {
            OpenInvoice(customerId, "Müşteri", 100, 0, AsOf.AddDays(10)),   // vadesi gelmemiş
            OpenInvoice(customerId, "Müşteri", 200, 0, AsOf.AddDays(-5)),   // 1-30
            OpenInvoice(customerId, "Müşteri", 300, 0, AsOf.AddDays(-45)),  // 31-60
            OpenInvoice(customerId, "Müşteri", 400, 0, AsOf.AddDays(-75)),  // 61-90
            OpenInvoice(customerId, "Müşteri", 500, 0, AsOf.AddDays(-200))  // 90+
        };

        var report = AgingCalculator.Build(invoices, PaymentDirection.Incoming, AsOf);

        Assert.Equal(new[] { 100m, 200m, 300m, 400m, 500m }, report.Buckets.Select(b => b.Amount));
        Assert.Equal(1500m, report.Total);
        Assert.Equal(1400m, report.OverdueTotal);
        Assert.All(report.Buckets, b => Assert.Equal(1, b.InvoiceCount));
    }

    [Fact]
    public void Build_UsesRemainingAmountNotGrandTotal()
    {
        var customerId = Guid.NewGuid();
        var invoices = new[] { OpenInvoice(customerId, "Müşteri", 1000, 400, AsOf.AddDays(-10)) };

        var report = AgingCalculator.Build(invoices, PaymentDirection.Incoming, AsOf);

        Assert.Equal(600m, report.Total);
        Assert.Equal(600m, report.Buckets[1].Amount);
        Assert.Equal(10, report.Customers.Single().Invoices.Single().DaysOverdue);
    }

    [Fact]
    public void Build_WithoutDueDate_FallsBackToIssueDate()
    {
        var customerId = Guid.NewGuid();
        var invoices = new[]
        {
            OpenInvoice(customerId, "Müşteri", 250, 0, dueDate: null, issueDate: AsOf.AddDays(-40))
        };

        var report = AgingCalculator.Build(invoices, PaymentDirection.Incoming, AsOf);

        Assert.Equal(250m, report.Buckets[2].Amount);
        Assert.Equal(40, report.Customers.Single().Invoices.Single().DaysOverdue);
    }

    [Fact]
    public void Build_OrdersCustomersByOverdueExposure()
    {
        var lowRisk = Guid.NewGuid();
        var highRisk = Guid.NewGuid();
        var invoices = new[]
        {
            OpenInvoice(lowRisk, "Az riskli", 5000, 0, AsOf.AddDays(30)),
            OpenInvoice(highRisk, "Riskli", 800, 0, AsOf.AddDays(-120))
        };

        var report = AgingCalculator.Build(invoices, PaymentDirection.Incoming, AsOf);

        Assert.Equal("Riskli", report.Customers.First().CustomerName);
        Assert.Equal(800m, report.Customers.First().OverdueTotal);
        Assert.Equal(0m, report.Customers.Last().OverdueTotal);
    }
}
