namespace MiniERP.Application.DTOs.Product;

public class ProductAttributeValueDto
{
    // Hangi özellik seçildi? (Örn: "Renk" özelliğinin ID'si)
    public Guid AttributeId { get; set; } 
    
    // Özelliğin adı (Listelerken işimize yarayacak)
    public string AttributeName { get; set; } = string.Empty; 
    
    // Verilen değer (Örn: "Mavi", "XL", "16GB")
    public string Value { get; set; } = string.Empty;
}