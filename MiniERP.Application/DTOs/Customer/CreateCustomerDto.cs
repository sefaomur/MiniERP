using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.Customer;

public class CreateCustomerDto
{
    public string Name { get; set; } = string.Empty;
    public string? TaxNumber { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public CustomerType Type { get; set; }
}