using MiniERP.Application.DTOs.Product;

namespace MiniERP.Application.Services.Interfaces;

public interface IProductService
{
    Task<IEnumerable<ProductDto>> GetAllProductsAsync();
    Task<ProductDto?> GetProductByIdAsync(Guid id);
    Task<ProductDto> CreateProductAsync(CreateProductDto createProductDto);
    Task UpdateProductAsync(Guid id, UpdateProductDto updateProductDto);
    Task<IReadOnlyList<InventoryLotDto>> GetLotsAsync(Guid productId);
    Task DeleteProductAsync(Guid id);
}