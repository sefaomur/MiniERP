using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

/// <summary>Üretim emri operasyon teyidi (iyi ürün, fire, yeniden iş).</summary>
public class ProductionOrderConfirmation : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public Guid ProductionOrderId { get; set; }
    public ProductionOrder? ProductionOrder { get; set; }

    public Guid ProductionOrderOperationId { get; set; }
    public ProductionOrderOperation? ProductionOrderOperation { get; set; }

    public int Quantity { get; set; }
    public int ScrapQuantity { get; set; }
    public int ReworkQuantity { get; set; }

    public Guid? UserId { get; set; }
    public string? ScrapReason { get; set; }
    public string? ReworkReason { get; set; }
    public bool IsReversed { get; set; }

    public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
}
