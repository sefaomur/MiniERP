using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.Customer;

public class CustomerDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? TaxNumber { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public int? DefaultPaymentTermDays { get; set; }
    public decimal? CreditLimit { get; set; }
    public CustomerType Type { get; set; }
}
