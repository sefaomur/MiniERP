using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

/// <summary>Stok hareketinin hangi lottan/ne kadar etkilendiği.</summary>
public class StockMovementLot : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public Guid StockMovementId { get; set; }
    public StockMovement? StockMovement { get; set; }

    public Guid InventoryLotId { get; set; }
    public InventoryLot? InventoryLot { get; set; }

    public int Quantity { get; set; }
}
