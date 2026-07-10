using MiniERP.Application.DTOs.CustomerProductPrice;
namespace MiniERP.Application.Services.Interfaces;

public interface ICustomerProductPriceService
{
    Task<IEnumerable<CustomerProductPriceDto>> GetAllAsync();
    Task<CustomerProductPriceDto?> GetByIdAsync(Guid id);
    Task<CustomerProductPriceDto> CreateAsync(CreateCustomerProductPriceDto dto);
    Task UpdateAsync(Guid id, UpdateCustomerProductPriceDto dto);
    Task DeleteAsync(Guid id);
}