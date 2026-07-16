using MiniERP.Application.DTOs.TaxDefinition;

namespace MiniERP.Application.DTOs.TradeDocument;

public class CreateTradeDocumentLineDto
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public List<SelectedTaxDto> Taxes { get; set; } = new();
}

public class CreatePurchaseDocumentDto
{
    public Guid SupplierId { get; set; }
    public string SupplierInvoiceNumber { get; set; } = string.Empty;
    public DateTime? IssueDate { get; set; }
    public string? Description { get; set; }
    public List<CreateTradeDocumentLineDto> Lines { get; set; } = new();
}

public class CreateSalesDocumentDto
{
    public Guid CustomerId { get; set; }
    public DateTime? IssueDate { get; set; }
    public string? Description { get; set; }
    public List<CreateTradeDocumentLineDto> Lines { get; set; } = new();
}

public class TradeDocumentDto
{
    public Guid InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string? ExternalInvoiceNumber { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTime IssueDate { get; set; }
    public decimal SubTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public string? Description { get; set; }
    public List<TradeDocumentLineDto> Lines { get; set; } = new();
    public List<Guid> StockMovementIds { get; set; } = new();
}

public class TradeDocumentLineDto
{
    public Guid StockMovementId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public List<AppliedTaxDto> Taxes { get; set; } = new();
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
}
