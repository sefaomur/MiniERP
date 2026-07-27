using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

/// <summary>Üretim emri — reçeteye göre bileşen tüketip mamül/yarı mamül üretir.</summary>
public class ProductionOrder : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public string OrderNumber { get; set; } = string.Empty;

    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    public int Quantity { get; set; }
    public ProductionOrderStatus Status { get; set; } = ProductionOrderStatus.Draft;

    /// <summary>Sipariş eksikliğinden oluşturulduysa kaynak satış siparişi.</summary>
    public Guid? SalesOrderId { get; set; }
    public SalesOrder? SalesOrder { get; set; }

    public string? Description { get; set; }
    public DateTime? CompletedAt { get; set; }

    /// <summary>Oluşturma anındaki reçete toplam süre (dk) × miktar; bilgilendirme.</summary>
    public int EstimatedDurationMinutes { get; set; }

    public ICollection<ProductionOrderLine> Lines { get; set; } = new List<ProductionOrderLine>();
    public ICollection<ProductionOrderOperation> Operations { get; set; } = new List<ProductionOrderOperation>();
}
