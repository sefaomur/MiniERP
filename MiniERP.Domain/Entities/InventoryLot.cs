using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

/// <summary>Ürün parti (lot) stoğu — TrackLots açık ürünlerde kullanılır.</summary>
public class InventoryLot : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }

    public string LotNumber { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime? ExpiryDate { get; set; }
}
