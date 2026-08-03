using MiniERP.Application.DTOs.TradeDocument;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.AdjustmentDocument;

public class CreateAdjustmentDocumentDto
{
    public Guid CustomerId { get; set; }
    public InvoiceType Type { get; set; }
    public DocumentKind DocumentKind { get; set; } = DocumentKind.CreditNote;

    /// <summary>Kaynak fatura; mal iadesinde zorunlu, fiyat farkında önerilir.</summary>
    public Guid? SourceInvoiceId { get; set; }

    /// <summary>true = mal iadesi (depo onayı + stok); false = yalnızca fiyat/tutar farkı.</summary>
    public bool AffectsStock { get; set; }

    public string? ExternalDocumentNumber { get; set; }
    public DateTime? IssueDate { get; set; }
    public string? Description { get; set; }
    public List<CreateTradeDocumentLineDto> Lines { get; set; } = new();
}

public class AdjustmentDocumentDto
{
    public Guid InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public DocumentKind DocumentKind { get; set; }
    public InvoiceType Type { get; set; }
    public InvoiceStatus Status { get; set; }
    public bool AffectsStock { get; set; }
    public Guid? SourceInvoiceId { get; set; }
    public string? SourceInvoiceNumber { get; set; }
    public decimal AppliedToSourceAmount { get; set; }
    public decimal SubTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal GrandTotal { get; set; }
}
