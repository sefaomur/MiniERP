namespace MiniERP.Application.DTOs.ProductAttribute;

public class CreateProductAttributeDto
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}