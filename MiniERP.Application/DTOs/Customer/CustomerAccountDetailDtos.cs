using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.Customer;

public class CustomerAccountSideDto
{
    public decimal GrossInvoiceAmount { get; set; }
    public decimal CreditNoteAmount { get; set; }
    public decimal PaymentAmount { get; set; }
    public decimal AllocatedPaymentAmount { get; set; }
    public decimal AdvanceAmount { get; set; }
    public decimal LedgerBalance { get; set; }
    public decimal OpenInvoiceBalance { get; set; }
    public decimal OverdueAmount { get; set; }
    public int OpenInvoiceCount { get; set; }
}

public class CustomerAccountDocumentDto
{
    public Guid Id { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public string? ExternalDocumentNumber { get; set; }
    public InvoiceType Type { get; set; }
    public DocumentKind DocumentKind { get; set; }
    public InvoiceStatus Status { get; set; }
    public DateTime IssueDate { get; set; }
    public DateTime? DueDate { get; set; }
    public int DaysOverdue { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public Guid? SourceWaybillId { get; set; }
    public string? SourceWaybillNumber { get; set; }
    public Guid? SourceSalesOrderId { get; set; }
    public string? SourceSalesOrderNumber { get; set; }
    public Guid? SourcePurchaseOrderId { get; set; }
    public string? SourcePurchaseOrderNumber { get; set; }
    public Guid? SourceInvoiceId { get; set; }
    public string? SourceInvoiceNumber { get; set; }
}

public class CustomerAccountPaymentDto
{
    public Guid Id { get; set; }
    public string PaymentNumber { get; set; } = string.Empty;
    public PaymentDirection Direction { get; set; }
    public PaymentMethod Method { get; set; }
    public string AccountName { get; set; } = string.Empty;
    public DateTime PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public decimal AllocatedAmount { get; set; }
    public decimal AdvanceAmount { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Description { get; set; }
    public bool IsCancelled { get; set; }
}

public class CustomerAccountEntryDto
{
    public DateTime Date { get; set; }
    public string EntryType { get; set; } = string.Empty;
    public string DocumentNumber { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal ReceivableChange { get; set; }
    public decimal PayableChange { get; set; }
    public decimal NetChange { get; set; }
    public decimal RunningNetPosition { get; set; }
    public Guid? InvoiceId { get; set; }
    public Guid? PaymentId { get; set; }
}

public class CustomerOrderLineProgressDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int OrderedQuantity { get; set; }
    public int DeliveredQuantity { get; set; }
    public int InvoicedQuantity { get; set; }
    public int RemainingDeliveryQuantity { get; set; }
    public int RemainingInvoiceQuantity { get; set; }
    public int DeliveryVarianceQuantity { get; set; }
    public int InvoiceVarianceQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal OrderedNetAmount { get; set; }
    public decimal InvoicedAmount { get; set; }
}

public class CustomerOrderProgressDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public InvoiceType Type { get; set; }
    public DateTime OrderDate { get; set; }
    public int Status { get; set; }
    public decimal OrderedNetAmount { get; set; }
    public decimal InvoicedAmount { get; set; }
    public int OrderedQuantity { get; set; }
    public int DeliveredQuantity { get; set; }
    public int InvoicedQuantity { get; set; }
    public int RemainingDeliveryQuantity { get; set; }
    public int RemainingInvoiceQuantity { get; set; }
    public List<CustomerOrderLineProgressDto> Lines { get; set; } = new();
    public List<CustomerAccountDocumentDto> Documents { get; set; } = new();
}

public class CustomerAccountDetailDto
{
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public CustomerType CustomerType { get; set; }
    public string? TaxNumber { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public int? DefaultPaymentTermDays { get; set; }
    public decimal? CreditLimit { get; set; }
    public DateTime AsOf { get; set; }

    public CustomerAccountSideDto Sales { get; set; } = new();
    public CustomerAccountSideDto Purchase { get; set; } = new();

    /// <summary>Pozitif = net alacak, negatif = net borç.</summary>
    public decimal NetPosition { get; set; }

    public List<CustomerAccountDocumentDto> Documents { get; set; } = new();
    public List<CustomerAccountPaymentDto> Payments { get; set; } = new();
    public List<CustomerAccountEntryDto> Entries { get; set; } = new();
    public List<CustomerOrderProgressDto> Orders { get; set; } = new();
}
