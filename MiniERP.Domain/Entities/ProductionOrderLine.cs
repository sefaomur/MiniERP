using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

/// <summary>Üretim emri bileşen satırı (BOM snapshot).</summary>
public class ProductionOrderLine : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public Guid ProductionOrderId { get; set; }
    public ProductionOrder? ProductionOrder { get; set; }

    public Guid ComponentProductId { get; set; }
    public Product? ComponentProduct { get; set; }

    public string ComponentProductName { get; set; } = string.Empty;

    /// <summary>Bir birim mamül için reçetedeki miktar.</summary>
    public decimal QuantityPerUnit { get; set; }

    /// <summary>Üretim miktarı için gereken stok adedi (yukarı yuvarlanmış).</summary>
    public int RequiredQuantity { get; set; }
}
