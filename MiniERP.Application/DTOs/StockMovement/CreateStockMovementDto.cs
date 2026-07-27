using MiniERP.Domain.Enums;
using MiniERP.Application.DTOs.TaxDefinition;

namespace MiniERP.Application.DTOs.StockMovement;

public class CreateStockMovementDto
{
    public Guid ProductId { get; set; }
    public Guid? CustomerId { get; set; }

    // İş kategorisi. Purchase → giriş, Sales → çıkış, Adjustment → Type ile yön belirlenir.
    public StockMovementCategory Category { get; set; }

    // Yalnızca Adjustment (Depo Sayım) için anlamlıdır; Purchase/Sales'te kategoriden türetilir.
    public StockMovementType Type { get; set; }

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; } // KDV hariç birim fiyat
    public List<SelectedTaxDto> Taxes { get; set; } = new();
    public string? SupplierInvoiceNumber { get; set; } // Yalnızca satın almada tedarikçinin fatura no'su
    public string? Description { get; set; }
    /// <summary>Lot takibi açık üründe giriş/çıkış için lot numarası (çıkışta boş = FEFO).</summary>
    public string? LotNumber { get; set; }
    public DateTime? ExpiryDate { get; set; }
    /// <summary>Boşsa varsayılan depo kullanılır.</summary>
    public Guid? WarehouseId { get; set; }
}
