using MiniERP.Application.DTOs.ProductAttribute;
namespace MiniERP.Application.Services.Interfaces;

public interface IProductAttributeService
{
    Task<IEnumerable<ProductAttributeDto>> GetAllAsync();
    Task<ProductAttributeDto?> GetByIdAsync(Guid id);
    Task<ProductAttributeDto> CreateAsync(CreateProductAttributeDto dto);
    Task UpdateAsync(Guid id, UpdateProductAttributeDto dto);
    Task DeleteAsync(Guid id);
}