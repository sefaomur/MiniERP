namespace MiniERP.Application.DTOs.CustomerProductPrice;

public class CreateCustomerProductPriceDto
{
    public Guid CustomerId { get; set; }
    public Guid ProductId { get; set; }
    public decimal SpecialPrice { get; set; }
}