using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Product;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Application.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;

    // Dependency Injection ile Repository'i içeri alıyoruz
    public ProductService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<IEnumerable<ProductDto>> GetAllProductsAsync()
    {
        var products = await _productRepository.GetAllAsync();
        
        // Entity listesini DTO listesine çeviriyoruz (Mapping)
        return products.Select(p => new ProductDto
        {
            Id = p.Id,
            Name = p.Name,
            Sku = p.Sku,
            Category = p.Category,
            Price = p.Price,
            CurrentStock = p.CurrentStock,
            CriticalStockLevel = p.CriticalStockLevel,
            AdditionalProperties = p.AdditionalProperties
        });
    }

    public async Task<ProductDto?> GetProductByIdAsync(Guid id)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product == null) return null;

        return new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Sku = product.Sku,
            Category = product.Category,
            Price = product.Price,
            CurrentStock = product.CurrentStock,
            CriticalStockLevel = product.CriticalStockLevel,
            AdditionalProperties = product.AdditionalProperties
        };
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto dto)
    {
        // DTO'dan gelen verilerle yeni bir Entity (Varlık) oluşturuyoruz
        var product = new Product
        {
            Name = dto.Name,
            Sku = dto.Sku,
            Category = dto.Category,
            Price = dto.Price,
            CriticalStockLevel = dto.CriticalStockLevel,
            AdditionalProperties = dto.AdditionalProperties,
            CurrentStock = 0 // Yeni eklenen ürünün stoğu başlangıçta 0'dır
        };

        await _productRepository.AddAsync(product);
        await _productRepository.SaveChangesAsync();

        return await GetProductByIdAsync(product.Id) ?? throw new Exception("Ürün oluşturulamadı.");
    }

    public async Task UpdateProductAsync(Guid id, UpdateProductDto dto)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product == null) throw new Exception("Ürün bulunamadı.");

        // Sadece güncellenmesine izin verdiğimiz alanları değiştiriyoruz (Örn: SKU değişmez)
        product.Name = dto.Name;
        product.Category = dto.Category;
        product.Price = dto.Price;
        product.CriticalStockLevel = dto.CriticalStockLevel;
        product.AdditionalProperties = dto.AdditionalProperties;

        _productRepository.Update(product);
        await _productRepository.SaveChangesAsync();
    }

    public async Task DeleteProductAsync(Guid id)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product == null) throw new Exception("Ürün bulunamadı.");

        _productRepository.Delete(product);
        await _productRepository.SaveChangesAsync();
    }
}