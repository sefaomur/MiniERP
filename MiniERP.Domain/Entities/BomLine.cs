using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class BomLine : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    public Guid BomId { get; set; }
    public Bom? Bom { get; set; }

    public Guid ComponentProductId { get; set; }
    public Product? ComponentProduct { get; set; }

    /// <summary>Bir birim parent ürün için gereken bileşen miktarı.</summary>
    public decimal Quantity { get; set; }
}
