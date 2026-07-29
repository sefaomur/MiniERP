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
    private readonly IInventoryLotRepository _lotRepository;
    private readonly IWarehouseService _warehouseService;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IProductAttributeRepository _attributeRepository;
    private readonly IProductStockRepository _stockRepository;

    public ProductService(
        IProductRepository productRepository,
        IStockMovementRepository stockMovementRepository,
        ICustomerProductPriceRepository customerProductPriceRepository,
        IBomRepository bomRepository,
        IInventoryLotRepository lotRepository,
        IWarehouseService warehouseService,
        ICategoryRepository categoryRepository,
        IProductAttributeRepository attributeRepository,
        IProductStockRepository stockRepository)
    {
        _productRepository = productRepository;
        _stockMovementRepository = stockMovementRepository;
        _customerProductPriceRepository = customerProductPriceRepository;
        _bomRepository = bomRepository;
        _lotRepository = lotRepository;
        _warehouseService = warehouseService;
        _categoryRepository = categoryRepository;
        _attributeRepository = attributeRepository;
        _stockRepository = stockRepository;
    }

    /// <summary>
    /// Kategori/üst ürün/özellik kimliklerini tenant kapsamında doğrular.
    /// Repository'ler global query filter kullandığından başka tenantın kaydı null döner.
    /// </summary>
    private async Task ValidateReferencesAsync(
        Guid categoryId,
        Guid? parentProductId,
        IEnumerable<Guid> attributeIds,
        Guid? selfId = null)
    {
        if (await _categoryRepository.GetByIdAsync(categoryId) == null)
            throw new NotFoundException("Kategori bulunamadı.");

        if (parentProductId.HasValue)
        {
            if (selfId.HasValue && parentProductId.Value == selfId.Value)
                throw new BusinessRuleException("Ürün kendisinin varyantı olamaz.");

            var parent = await _productRepository.GetByIdAsync(parentProductId.Value)
                ?? throw new NotFoundException("Ana ürün bulunamadı.");

            if (parent.ParentProductId.HasValue)
                throw new BusinessRuleException("Varyantın altına varyant eklenemez.");
        }

        foreach (var attributeId in attributeIds.Distinct())
        {
            if (await _attributeRepository.GetByIdAsync(attributeId) == null)
                throw new NotFoundException($"Ürün özelliği bulunamadı: {attributeId}");
        }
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
        await ValidateReferencesAsync(
            dto.CategoryId,
            dto.ParentProductId,
            dto.Attributes.Select(a => a.AttributeId));

        var product = new Product
        {
            Name = dto.Name,
            Sku = dto.Sku,
            CategoryId = dto.CategoryId,
            ProductType = dto.ProductType,
            Price = dto.Price,
            CriticalStockLevel = dto.CriticalStockLevel,
            CurrentStock = 0,
            TrackLots = dto.TrackLots,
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

        await ValidateReferencesAsync(
            dto.CategoryId,
            dto.ParentProductId,
            dto.Attributes.Select(a => a.AttributeId),
            id);

        var losingBomEligibility = product.ProductType != dto.ProductType
            && (dto.ProductType is ProductType.RawMaterial or ProductType.Consumable);

        var enablingLots = !product.TrackLots && dto.TrackLots;
        product.Name = dto.Name;
        product.Sku = dto.Sku;
        product.CategoryId = dto.CategoryId;
        product.ProductType = dto.ProductType;
        product.Price = dto.Price;
        product.CriticalStockLevel = dto.CriticalStockLevel;
        product.TrackLots = dto.TrackLots;
        product.ParentProductId = dto.ParentProductId;

        if (enablingLots && product.CurrentStock > 0)
        {
            var existing = await _lotRepository.GetByProductIdAsync(product.Id);
            if (existing.Count == 0)
            {
                // Açılış lotu depo bazında açılmalı; tek depoya toplanırsa diğer
                // depoların lot bakiyesi fiziksel stokla uyuşmaz.
                var balances = (await _stockRepository.GetByProductAsync(product.Id))
                    .Where(s => s.Quantity > 0)
                    .ToList();

                if (balances.Count == 0)
                {
                    var warehouseId = await _warehouseService.ResolveWarehouseIdAsync(null);
                    balances.Add(new ProductStock
                    {
                        ProductId = product.Id,
                        WarehouseId = warehouseId,
                        Quantity = product.CurrentStock
                    });
                }

                foreach (var balance in balances)
                {
                    await _lotRepository.AddAsync(new InventoryLot
                    {
                        ProductId = product.Id,
                        WarehouseId = balance.WarehouseId,
                        LotNumber = "ACILIS",
                        Quantity = balance.Quantity
                    });
                }
            }
        }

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

    public async Task<IReadOnlyList<InventoryLotDto>> GetLotsAsync(Guid productId)
    {
        var product = await _productRepository.GetByIdAsync(productId);
        if (product == null)
            throw new NotFoundException("Ürün bulunamadı.");

        var lots = await _lotRepository.GetByProductIdAsync(productId);
        return lots.Select(l => new InventoryLotDto
        {
            Id = l.Id,
            ProductId = l.ProductId,
            WarehouseId = l.WarehouseId,
            WarehouseName = l.Warehouse?.Name ?? "",
            LotNumber = l.LotNumber,
            Quantity = l.Quantity,
            ExpiryDate = l.ExpiryDate,
            CreatedAt = l.CreatedAt
        }).ToList();
    }

    public async Task DeleteProductAsync(Guid id)
    {
        var product = await _productRepository.GetByIdAsync(id);
        if (product == null) throw new NotFoundException("Ürün bulunamadı.");

        var idsToDelete = new List<Guid> { product.Id };
        idsToDelete.AddRange(product.Variants.Select(v => v.Id));

        foreach (var productId in idsToDelete)
        {
            if (await _stockMovementRepository.ExistsForProductAsync(productId))
                throw new BusinessRuleException(
                    "Stok hareketi olan ürün silinemez. Geçmişi korumak için ürünü pasif bırakın veya hareketleri geri alın.");
        }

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
            TrackLots = p.TrackLots,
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
