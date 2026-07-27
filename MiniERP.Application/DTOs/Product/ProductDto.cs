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
    public bool TrackLots { get; set; }
    public List<ProductAttributeValueDto> Attributes { get; set; } = new();
    public Guid? ParentProductId { get; set; }
    public List<ProductDto> Variants { get; set; } = new();
}

public class InventoryLotDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public Guid WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public string LotNumber { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public DateTime CreatedAt { get; set; }
}
