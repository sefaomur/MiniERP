namespace MiniERP.Application.DTOs.Product;

public class UpdateProductDto
{
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int CriticalStockLevel { get; set; }
    public string? AdditionalProperties { get; set; }
}