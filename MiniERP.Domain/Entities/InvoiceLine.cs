using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class InvoiceLine : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public Guid InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }

    // Otomatik üretilen faturalarda kalemin kaynağı olan stok hareketi.
    public Guid? StockMovementId { get; set; }
    public StockMovement? StockMovement { get; set; }

    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    // Fatura anındaki ürün adı (geçmişe dönük tutarlılık için anlık kopya)
    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; } // KDV hariç

    /// <summary>Alış faturasında PO birim fiyatı anlık kopyası; 3-way match için.</summary>
    public decimal? OrderedUnitPrice { get; set; }

    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; } // KDV dahil
    public ICollection<InvoiceLineTax> Taxes { get; set; } = new List<InvoiceLineTax>();
}
