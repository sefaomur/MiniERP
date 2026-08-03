using MiniERP.Application.DTOs.Payment;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Common;

/// <summary>
/// Açık faturaları vade gününe göre yaşlandırma kovalarına dağıtır.
/// Vade yoksa belge tarihi esas alınır.
/// </summary>
public static class AgingCalculator
{
    private static readonly (string Label, int? From, int? To)[] BucketDefinitions =
    [
        ("Vadesi gelmemiş", null, null),
        ("1-30 gün", 1, 30),
        ("31-60 gün", 31, 60),
        ("61-90 gün", 61, 90),
        ("90+ gün", 91, null)
    ];

    public static AgingReportDto Build(
        IEnumerable<Invoice> openInvoices,
        PaymentDirection direction,
        DateTime asOf)
    {
        var reference = asOf.Date;
        var buckets = BucketDefinitions
            .Select(d => new AgingBucketDto { Label = d.Label, FromDay = d.From, ToDay = d.To })
            .ToList();

        var customers = new List<AgingCustomerDto>();

        foreach (var group in openInvoices.GroupBy(i => i.CustomerId))
        {
            var customer = new AgingCustomerDto
            {
                CustomerId = group.Key,
                CustomerName = group.First().Customer?.Name ?? "Bilinmiyor",
                BucketAmounts = Enumerable.Repeat(0m, buckets.Count).ToList()
            };

            foreach (var invoice in group.OrderBy(i => i.DueDate ?? i.IssueDate))
            {
                var dueDate = (invoice.DueDate ?? invoice.IssueDate).Date;
                var daysOverdue = Math.Max(0, (reference - dueDate).Days);
                var bucketIndex = ResolveBucketIndex(daysOverdue);
                var remaining = invoice.RemainingAmount;

                customer.BucketAmounts[bucketIndex] += remaining;
                customer.Total += remaining;
                if (bucketIndex > 0)
                    customer.OverdueTotal += remaining;

                buckets[bucketIndex].Amount += remaining;
                buckets[bucketIndex].InvoiceCount++;

                customer.Invoices.Add(new AgingInvoiceDto
                {
                    InvoiceId = invoice.Id,
                    InvoiceNumber = invoice.InvoiceNumber,
                    ExternalInvoiceNumber = invoice.ExternalInvoiceNumber,
                    IssueDate = invoice.IssueDate,
                    DueDate = invoice.DueDate,
                    DaysOverdue = daysOverdue,
                    GrandTotal = invoice.GrandTotal,
                    PaidAmount = invoice.PaidAmount,
                    RemainingAmount = remaining,
                    BucketIndex = bucketIndex
                });
            }

            customers.Add(customer);
        }

        return new AgingReportDto
        {
            Direction = direction,
            AsOf = reference,
            Total = customers.Sum(c => c.Total),
            OverdueTotal = customers.Sum(c => c.OverdueTotal),
            Buckets = buckets,
            Customers = customers
                .OrderByDescending(c => c.OverdueTotal)
                .ThenByDescending(c => c.Total)
                .ToList()
        };
    }

    private static int ResolveBucketIndex(int daysOverdue)
    {
        if (daysOverdue <= 0)
            return 0;

        for (var i = 1; i < BucketDefinitions.Length; i++)
        {
            var (_, _, to) = BucketDefinitions[i];
            if (to is null || daysOverdue <= to)
                return i;
        }

        return BucketDefinitions.Length - 1;
    }
}
