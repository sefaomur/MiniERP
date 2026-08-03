using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Domain.Enums;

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
    public DocumentKind DocumentKind { get; set; } = DocumentKind.Invoice;
    // Tedarikçinin fatura veya irsaliye numarası.
    public string ExternalDocumentNumber { get; set; } = string.Empty;
    public DateTime? IssueDate { get; set; }
    public string? Description { get; set; }
    public List<CreateTradeDocumentLineDto> Lines { get; set; } = new();
    /// <summary>PO mal kabulünden üretilen irsaliyede kaynak sipariş.</summary>
    public Guid? SourcePurchaseOrderId { get; set; }
    /// <summary>Belge vadesi için; boşsa carinin varsayılanı kullanılır.</summary>
    public int? PaymentTermDays { get; set; }
}

public class CreateSalesDocumentDto
{
    public Guid CustomerId { get; set; }
    public DocumentKind DocumentKind { get; set; } = DocumentKind.Invoice;
    public DateTime? IssueDate { get; set; }
    public string? Description { get; set; }
    public List<CreateTradeDocumentLineDto> Lines { get; set; } = new();
    /// <summary>SO sevk irsaliyesinde kaynak satış siparişi.</summary>
    public Guid? SourceSalesOrderId { get; set; }
    /// <summary>Belge vadesi için; boşsa carinin varsayılanı kullanılır.</summary>
    public int? PaymentTermDays { get; set; }
}

public class TradeDocumentDto
{
    public Guid InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string? ExternalInvoiceNumber { get; set; }
    public DocumentKind DocumentKind { get; set; }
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
    public Guid? StockMovementId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public List<AppliedTaxDto> Taxes { get; set; } = new();
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
}
