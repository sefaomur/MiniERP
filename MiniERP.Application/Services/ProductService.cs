using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Product;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly IStockMovementRepository _stockMovementRepository;
    private readonly ICustomerProductPriceRepository _customerProductPriceRepository;
    private readonly IBomRepository _bomRepository;

    public ProductService(
        IProductRepository productRepository,
        IStockMovementRepository stockMovementRepository,
        ICustomerProductPriceRepository customerProductPriceRepository,
        IBomRepository bomRepository)
    {
        _productRepository = productRepository;
        _stockMovementRepository = stockMovementRepository;
        _customerProductPriceRepository = customerProductPriceRepository;
        _bomRepository = bomRepository;
    }

    public async Task<IEnumerable<ProductDto>> GetAllProductsAsync()
    {
        var allProducts = await _productRepository.GetAllAsync();
        var mainProducts = allProducts.Where(p => p.ParentProductId == null);
        return mainProducts.Select(p => MapToDto(p)).ToList();
    }

    public async Task<ProductDto?> GetProductByIdAsync(Guid id)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product == null) return null;
        return MapToDto(product);
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto dto)
    {
        var product = new Product
        {
            Name = dto.Name,
            Sku = dto.Sku,
            CategoryId = dto.CategoryId,
            ProductType = dto.ProductType,
            Price = dto.Price,
            CriticalStockLevel = dto.CriticalStockLevel,
            CurrentStock = 0,
            ParentProductId = dto.ParentProductId,
            AttributeValues = dto.Attributes.Select(a => new ProductAttributeValue
            {
                ProductAttributeId = a.AttributeId,
                Value = a.Value
            }).ToList()
        };

        await _productRepository.AddAsync(product);
        await _productRepository.SaveChangesAsync();

        return await GetProductByIdAsync(product.Id) ?? throw new NotFoundException("Ürün oluşturulamadı.");
    }

    public async Task UpdateProductAsync(Guid id, UpdateProductDto dto)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product == null) throw new NotFoundException("Ürün bulunamadı.");

        var losingBomEligibility = product.ProductType != dto.ProductType
            && (dto.ProductType is ProductType.RawMaterial or ProductType.Consumable);

        product.Name = dto.Name;
        product.Sku = dto.Sku;
        product.CategoryId = dto.CategoryId;
        product.ProductType = dto.ProductType;
        product.Price = dto.Price;
        product.CriticalStockLevel = dto.CriticalStockLevel;
        product.ParentProductId = dto.ParentProductId;

        _productRepository.RemoveAttributes(product.AttributeValues.ToList());
        product.AttributeValues.Clear();

        foreach (var attr in dto.Attributes)
        {
            await _productRepository.AddAttributeValueAsync(new ProductAttributeValue
            {
                ProductId = product.Id,
                ProductAttributeId = attr.AttributeId,
                Value = attr.Value
            });
        }

        if (losingBomEligibility)
        {
            var bom = await _bomRepository.GetByProductIdAsync(id);
            if (bom != null)
                _bomRepository.Remove(bom);
        }

        await _productRepository.SaveChangesAsync();
    }

    public async Task DeleteProductAsync(Guid id)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product == null) throw new NotFoundException("Ürün bulunamadı.");

        var idsToDelete = new List<Guid> { product.Id };
        idsToDelete.AddRange(product.Variants.Select(v => v.Id));

        await _stockMovementRepository.DeleteByProductIdsAsync(idsToDelete);
        await _customerProductPriceRepository.DeleteByProductIdsAsync(idsToDelete);

        foreach (var variant in product.Variants.ToList())
        {
            _productRepository.Delete(variant);
        }

        _productRepository.Delete(product);
        await _productRepository.SaveChangesAsync();
    }

    private static ProductDto MapToDto(Product p)
    {
        return new ProductDto
        {
            Id = p.Id,
            Name = p.Name,
            Sku = p.Sku,
            CategoryId = p.CategoryId,
            CategoryName = p.Category?.Name ?? "Kategori Yok",
            ProductType = p.ProductType,
            Price = p.Price,
            CurrentStock = p.CurrentStock,
            CriticalStockLevel = p.CriticalStockLevel,
            ParentProductId = p.ParentProductId,
            Attributes = p.AttributeValues.Select(av => new ProductAttributeValueDto
            {
                AttributeId = av.ProductAttributeId,
                AttributeName = av.ProductAttribute?.Name ?? "Bilinmiyor",
                Value = av.Value
            }).ToList(),
            Variants = p.Variants.Select(MapToDto).ToList()
        };
    }
}
