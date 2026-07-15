using MiniERP.Domain.Enums;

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
    public decimal TaxRate { get; set; }   // Yüzde KDV oranı (örn. 20 = %20)
    public string? Description { get; set; }
}
