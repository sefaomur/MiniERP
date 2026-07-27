using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

public class Product : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;

    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }

    public ProductType ProductType { get; set; } = ProductType.Finished;

    public decimal Price { get; set; }
    public int CriticalStockLevel { get; set; }
    public int CurrentStock { get; set; }

    /// <summary>true ise stok giriş/çıkış lot (parti) bazlıdır.</summary>
    public bool TrackLots { get; set; }

    /// <summary>Optimistic concurrency token — concurrent stock updates cannot silently overwrite each other.</summary>
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<ProductAttributeValue> AttributeValues { get; set; } = new List<ProductAttributeValue>();

    public Guid? ParentProductId { get; set; }
    public Product? ParentProduct { get; set; }
    public ICollection<Product> Variants { get; set; } = new List<Product>();

    public Bom? Bom { get; set; }
    public ICollection<InventoryLot> Lots { get; set; } = new List<InventoryLot>();
}
