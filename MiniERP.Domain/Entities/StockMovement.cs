using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

public class StockMovement : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    // 1. Hangi Ürün/Varyant işlem görüyor?
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }

    // 2. Bu işlem hangi Cari ile yapıldı? (İsteğe bağlı, sayım firesi falan olabilir diye nullable yapıyoruz)
    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    // 3. İşlem Detayları
    public StockMovementType Type { get; set; } // Fiziksel yön: Giriş mi Çıkış mı?
    public StockMovementCategory Category { get; set; } // İş kategorisi: Satın Alma / Satış / Sayım
    public int Quantity { get; set; } // Adet
    public decimal UnitPrice { get; set; } // KDV hariç birim fiyat (Geçmişe dönük raporlama için çok önemli!)

    /// <summary>Hareket anındaki birim maliyet. Girişte alış/üretim maliyeti, çıkışta hareketli ortalama (COGS).</summary>
    public decimal UnitCost { get; set; }

    public decimal CostTotal => Quantity * UnitCost;

    // 4. Vergilendirme (KDV hariç UnitPrice üzerinden hesaplanır)
    public decimal TaxAmount { get; set; } // Hesaplanan toplam vergi tutarı
    public decimal LineTotal { get; set; } // KDV dahil satır toplamı

    public string? Description { get; set; } // İrsaliye no, notlar vs.

    public Guid? ProductionOrderId { get; set; }
    public ProductionOrder? ProductionOrder { get; set; }

    public Guid? ProductionOrderConfirmationId { get; set; }
    public ProductionOrderConfirmation? ProductionOrderConfirmation { get; set; }

    /// <summary>Bu hareket bir iptal/iade ters kaydıysa, geri aldığı özgün hareket.</summary>
    public Guid? ReversalOfStockMovementId { get; set; }
    public StockMovement? ReversalOfStockMovement { get; set; }

    public ICollection<StockMovementTax> Taxes { get; set; } = new List<StockMovementTax>();
    public ICollection<StockMovementLot> Lots { get; set; } = new List<StockMovementLot>();
}