using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Product;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Application.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;

    public ProductService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }

    public async Task<IEnumerable<ProductDto>> GetAllProductsAsync()
    {
        var products = await _productRepository.GetAllAsync();
        
        return products.Select(p => new ProductDto
        {
            Id = p.Id,
            Name = p.Name,
            Sku = p.Sku,
            CategoryId = p.CategoryId,
            CategoryName = p.Category != null ? p.Category.Name : "Kategori Yok",
            Price = p.Price,
            CurrentStock = p.CurrentStock,
            CriticalStockLevel = p.CriticalStockLevel,
            
            // 🌟 YENİ: Dinamik Özellikleri Eşleştiriyoruz
            Attributes = p.AttributeValues.Select(av => new ProductAttributeValueDto
            {
                AttributeId = av.ProductAttributeId,
                AttributeName = av.ProductAttribute?.Name ?? "Bilinmiyor",
                Value = av.Value
            }).ToList()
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
            CategoryId = product.CategoryId,
            CategoryName = product.Category != null ? product.Category.Name : "Kategori Yok",
            Price = product.Price,
            CurrentStock = product.CurrentStock,
            CriticalStockLevel = product.CriticalStockLevel,
            
            // 🌟 YENİ
            Attributes = product.AttributeValues.Select(av => new ProductAttributeValueDto
            {
                AttributeId = av.ProductAttributeId,
                AttributeName = av.ProductAttribute?.Name ?? "Bilinmiyor",
                Value = av.Value
            }).ToList()
        };
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto dto)
    {
        var product = new Product
        {
            Name = dto.Name,
            Sku = dto.Sku,
            CategoryId = dto.CategoryId,
            Price = dto.Price,
            CriticalStockLevel = dto.CriticalStockLevel,
            CurrentStock = 0,
            
            // 🌟 YENİ: Gelen listeyi veritabanı objesine (Entity) çeviriyoruz
            AttributeValues = dto.Attributes.Select(a => new ProductAttributeValue
            {
                ProductAttributeId = a.AttributeId,
                Value = a.Value
            }).ToList()
        };

        await _productRepository.AddAsync(product);
        await _productRepository.SaveChangesAsync();

        return await GetProductByIdAsync(product.Id) ?? throw new Exception("Ürün oluşturulamadı.");
    }

    public async Task UpdateProductAsync(Guid id, UpdateProductDto dto)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product == null) throw new Exception("Ürün bulunamadı.");

        product.Name = dto.Name;
        product.CategoryId = dto.CategoryId;
        product.Price = dto.Price;
        product.CriticalStockLevel = dto.CriticalStockLevel;

        // 🌟 YENİ: Eski özellikleri temizleyip yenilerini ekliyoruz
        product.AttributeValues.Clear();
        foreach (var attr in dto.Attributes)
        {
            product.AttributeValues.Add(new ProductAttributeValue
            {
                ProductAttributeId = attr.AttributeId,
                Value = attr.Value
            });
        }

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