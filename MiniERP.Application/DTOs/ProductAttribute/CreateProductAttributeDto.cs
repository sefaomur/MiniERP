namespace MiniERP.Application.DTOs.ProductAttribute;

public class CreateProductAttributeDto
{
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = "v1";
    public bool IsActive { get; set; } = true;
}