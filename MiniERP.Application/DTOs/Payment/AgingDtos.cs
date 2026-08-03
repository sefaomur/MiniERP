using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.Payment;

public class AgingInvoiceDto
{
    public Guid InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string? ExternalInvoiceNumber { get; set; }
    public DateTime IssueDate { get; set; }
    public DateTime? DueDate { get; set; }

    /// <summary>Vadesi geçen gün sayısı; vadesi gelmemişse 0.</summary>
    public int DaysOverdue { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public int BucketIndex { get; set; }
}

public class AgingCustomerDto
{
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public decimal OverdueTotal { get; set; }

    /// <summary>Rapordaki kova sırasıyla tutarlar.</summary>
    public List<decimal> BucketAmounts { get; set; } = new();
    public List<AgingInvoiceDto> Invoices { get; set; } = new();
}

public class AgingBucketDto
{
    public string Label { get; set; } = string.Empty;

    /// <summary>Kovanın alt sınırı (gün); vadesi gelmemiş kovada null.</summary>
    public int? FromDay { get; set; }

    /// <summary>Kovanın üst sınırı (gün); son kovada null (ve üzeri).</summary>
    public int? ToDay { get; set; }
    public decimal Amount { get; set; }
    public int InvoiceCount { get; set; }
}

public class AgingReportDto
{
    public PaymentDirection Direction { get; set; }
    public DateTime AsOf { get; set; }
    public decimal Total { get; set; }
    public decimal OverdueTotal { get; set; }
    public List<AgingBucketDto> Buckets { get; set; } = new();
    public List<AgingCustomerDto> Customers { get; set; } = new();
}
