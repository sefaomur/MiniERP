namespace MiniERP.Application.DTOs.Invoice;

public class CreateInvoiceFromWaybillDto
{
    /// <summary>
    /// Tedarikçinin fatura numarası. Alış faturalarında zorunludur; satışta kullanılmaz.
    /// </summary>
    public string? ExternalInvoiceNumber { get; set; }

    /// <summary>Tedarikçi fatura tarihi; boşsa bugün kullanılır.</summary>
    public DateTime? IssueDate { get; set; }

    /// <summary>
    /// Tedarikçi faturasındaki kalemler. Boşsa irsaliye miktar/fiyatı kullanılır (geriye uyum).
    /// </summary>
    public List<SupplierInvoiceLineDto> Lines { get; set; } = new();

    /// <summary>Fiyat (veya istisnai miktar) sapması kabul gerekçesi.</summary>
    public string? MatchOverrideReason { get; set; }
}

public class SupplierInvoiceLineDto
{
    public Guid InvoiceLineId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
