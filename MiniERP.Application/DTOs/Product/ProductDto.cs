using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.Product;

public class ProductDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;

    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;

    public ProductType ProductType { get; set; }
    public decimal Price { get; set; }
    public int CurrentStock { get; set; }
    public int CriticalStockLevel { get; set; }
    public List<ProductAttributeValueDto> Attributes { get; set; } = new();
    public Guid? ParentProductId { get; set; }
    public List<ProductDto> Variants { get; set; } = new();
}
