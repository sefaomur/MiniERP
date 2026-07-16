namespace MiniERP.Application.DTOs.Product;

public class ProductDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;

    // 🌟 DÜZELTİLEN KISIM: CategoryId (Guid) ve CategoryName (string) olarak ayırdık
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;

    public decimal Price { get; set; }
    public int CurrentStock { get; set; }
    public int CriticalStockLevel { get; set; }
    public List<ProductAttributeValueDto> Attributes { get; set; } = new();
    public Guid? ParentProductId { get; set; }
    public List<ProductDto> Variants { get; set; } = new();
}