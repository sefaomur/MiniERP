namespace MiniERP.Application.DTOs.Product;

public class CreateProductDto
{
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;

    // 🌟 DÜZELTİLEN KISIM
    public Guid CategoryId { get; set; }

    public decimal Price { get; set; }
    public int CriticalStockLevel { get; set; }
    public List<ProductAttributeValueDto> Attributes { get; set; } = new();
    // 🌟 YENİ: Eğer bu bir varyant olarak ekleniyorsa, bağlı olduğu ana ürünün ID'si
    public Guid? ParentProductId { get; set; }
}