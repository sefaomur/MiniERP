using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.Product;

public class UpdateProductDto
{
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public ProductType ProductType { get; set; } = ProductType.Finished;
    public decimal Price { get; set; }
    public int CriticalStockLevel { get; set; }
    public bool TrackLots { get; set; }
    public List<ProductAttributeValueDto> Attributes { get; set; } = new();
    public Guid? ParentProductId { get; set; }
}
