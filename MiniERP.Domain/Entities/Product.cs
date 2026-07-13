using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class Product : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;

    // 🌟 DÜZELTİLEN KISIM: string değil Guid olmalı!
    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }

    public decimal Price { get; set; }
    public int CriticalStockLevel { get; set; }
    public int CurrentStock { get; set; }
    public ICollection<ProductAttributeValue> AttributeValues { get; set; } = new List<ProductAttributeValue>();

    public Guid? ParentProductId { get; set; } // Boşsa (null) bu bir Ana Üründür. Doluysa Varyanttır.
    public Product? ParentProduct { get; set; } // Bağlı olduğu Ana Ürün
    public ICollection<Product> Variants { get; set; } = new List<Product>();

}