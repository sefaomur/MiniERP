using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.Payment;

public class PaymentAllocationDto
{
    public Guid Id { get; set; }
    public Guid InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public decimal InvoiceGrandTotal { get; set; }
    public decimal Amount { get; set; }
}

public class PaymentDto
{
    public Guid Id { get; set; }
    public string PaymentNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public PaymentDirection Direction { get; set; }
    public PaymentMethod Method { get; set; }
    public Guid AccountId { get; set; }
    public string AccountName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal AllocatedAmount { get; set; }
    public decimal UnallocatedAmount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsCancelled { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }
    public List<PaymentAllocationDto> Allocations { get; set; } = new();
}

public class CancelPaymentDto
{
    /// <summary>Denetim izi için zorunlu iptal gerekçesi.</summary>
    public string Reason { get; set; } = string.Empty;
}

public class CreatePaymentAllocationDto
{
    public Guid InvoiceId { get; set; }
    public decimal Amount { get; set; }
}

public class CreatePaymentDto
{
    public Guid CustomerId { get; set; }
    public PaymentDirection Direction { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    /// <summary>Boşsa yönteme göre varsayılan kasa/banka seçilir.</summary>
    public Guid? AccountId { get; set; }
    public decimal Amount { get; set; }
    public DateTime? PaymentDate { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Description { get; set; }

    /// <summary>Boş bırakılırsa tutar en eski açık faturadan başlayarak otomatik mahsup edilir.</summary>
    public List<CreatePaymentAllocationDto>? Allocations { get; set; }
}

/// <summary>Mahsup ekranı için açık (kalanı olan) fatura.</summary>
public class OpenInvoiceDto
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string? ExternalInvoiceNumber { get; set; }
    public InvoiceType Type { get; set; }
    public DateTime IssueDate { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }
}

public class CustomerBalanceDto
{
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public CustomerType CustomerType { get; set; }

    /// <summary>Kesilen fatura toplamı (taslak hariç).</summary>
    public decimal TotalInvoiced { get; set; }
    public decimal TotalPaid { get; set; }

    public decimal ReceivableBalance { get; set; }
    public decimal PayableBalance { get; set; }

    /// <summary>Pozitif = net alacak, negatif = net borç.</summary>
    public decimal Balance { get; set; }
    public int OpenInvoiceCount { get; set; }
}

public class CustomerStatementLineDto
{
    public DateTime Date { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public string DocumentNumber { get; set; } = string.Empty;
    public string? Description { get; set; }

    /// <summary>Fatura tutarı (bakiyeyi artıran).</summary>
    public decimal Debit { get; set; }

    /// <summary>Tahsilat/ödeme tutarı (bakiyeyi azaltan).</summary>
    public decimal Credit { get; set; }
    public decimal RunningBalance { get; set; }
    public Guid? InvoiceId { get; set; }
    public Guid? PaymentId { get; set; }
}

public class CustomerStatementDto
{
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public CustomerType CustomerType { get; set; }
    public decimal TotalDebit { get; set; }
    public decimal TotalCredit { get; set; }
    public decimal Balance { get; set; }
    public List<CustomerStatementLineDto> Lines { get; set; } = new();
}
