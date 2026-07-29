using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

/// <summary>Ürün × depo stok bakiyesi — fiziksel stokun kaynağı.</summary>
public class ProductStock : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    /// <summary>Fiziksel stok (on-hand).</summary>
    public int Quantity { get; set; }
    /// <summary>Onaylı sipariş rezervasyonu; ATP = Quantity - ReservedQuantity.</summary>
    public int ReservedQuantity { get; set; }

    /// <summary>Hareketli ortalama birim maliyet; her girişte yeniden hesaplanır.</summary>
    public decimal AverageCost { get; set; }

    /// <summary>Optimistic concurrency token — eşzamanlı rezervasyon/stok güncellemeleri birbirini ezemez.</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public int AvailableQuantity => Quantity - ReservedQuantity;

    public decimal StockValue => Quantity * AverageCost;
}
