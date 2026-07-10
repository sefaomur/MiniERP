using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class ProductAttributeValue : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    // Hangi Ürün?
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    // Hangi Özellik?
    public Guid ProductAttributeId { get; set; }
    public ProductAttribute? ProductAttribute { get; set; }

    // Değeri Ne? (Örn: "Mavi", "XL", "2.0 Motor")
    public string Value { get; set; } = string.Empty; 
}