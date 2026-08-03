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

    /// <summary>Malzeme çıkış / mamül giriş deposu.</summary>
    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }

    public int Quantity { get; set; }
    public ProductionOrderStatus Status { get; set; } = ProductionOrderStatus.Draft;

    /// <summary>Son adımda stoka giren iyi mamül adedi.</summary>
    public int ProducedQuantity { get; set; }

    /// <summary>Tüm operasyonlarda bildirilen toplam fire.</summary>
    public int ScrappedQuantity { get; set; }

    /// <summary>Önceki operasyona geri gönderilen toplam yeniden iş miktarı.</summary>
    public int ReworkedQuantity { get; set; }

    /// <summary>Sipariş eksikliğinden oluşturulduysa kaynak satış siparişi.</summary>
    public Guid? SalesOrderId { get; set; }
    public SalesOrder? SalesOrder { get; set; }

    /// <summary>Bölünerek oluşan emirde kaynak emir.</summary>
    public Guid? ParentProductionOrderId { get; set; }
    public ProductionOrder? ParentProductionOrder { get; set; }

    public string? Description { get; set; }
    public DateTime? PlannedStart { get; set; }
    public DateTime? PlannedEnd { get; set; }
    public DateTime? CompletedAt { get; set; }

    /// <summary>Oluşturma anındaki reçete toplam süre (dk) × miktar; bilgilendirme.</summary>
    public int EstimatedDurationMinutes { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<ProductionOrderLine> Lines { get; set; } = new List<ProductionOrderLine>();
    public ICollection<ProductionOrderOperation> Operations { get; set; } = new List<ProductionOrderOperation>();
    public ICollection<ProductionOrderConfirmation> Confirmations { get; set; } = new List<ProductionOrderConfirmation>();
}
