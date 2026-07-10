namespace MiniERP.Application.DTOs.ProductAttribute;

public class UpdateProductAttributeDto
{
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}