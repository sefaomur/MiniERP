namespace MiniERP.Application.DTOs.CustomerProductPrice;

public class CustomerProductPriceDto
{
    public Guid Id { get; set; }
    
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty; // Ekranda müşterinin adını göstermek için
    
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty; // Ekranda ürünün adını göstermek için
    
    public decimal SpecialPrice { get; set; }
}