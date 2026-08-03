using MiniERP.Domain.Enums;
using MiniERP.Application.DTOs.TaxDefinition;

namespace MiniERP.Application.DTOs.Invoice;

public class InvoiceDto
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string? ExternalInvoiceNumber { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public InvoiceType Type { get; set; }
    public DocumentKind DocumentKind { get; set; }
    public InvoiceStatus Status { get; set; }
    public DateTime IssueDate { get; set; }
    public DateTime? DueDate { get; set; }
    public ThreeWayMatchStatus MatchStatus { get; set; }
    public string? MatchNote { get; set; }
    public string? MatchOverrideReason { get; set; }
    public DateTime? MatchedAt { get; set; }
    public Guid? SourcePurchaseOrderId { get; set; }
    public string? SourcePurchaseOrderNumber { get; set; }
    public Guid? SourceSalesOrderId { get; set; }
    public string? SourceSalesOrderNumber { get; set; }
    public Guid? SourceInvoiceId { get; set; }
    public string? SourceInvoiceNumber { get; set; }
    public decimal AppliedToSourceAmount { get; set; }
    public bool AffectsStock { get; set; }
    public decimal SubTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public string? Description { get; set; }
    public Guid? SourceWaybillId { get; set; }
    public string? SourceWaybillNumber { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<InvoiceLineDto> Lines { get; set; } = new();
}

public class InvoiceLineDto
{
    public Guid Id { get; set; }
    public Guid? StockMovementId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal? OrderedUnitPrice { get; set; }
    public List<AppliedTaxDto> Taxes { get; set; } = new();
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
}
