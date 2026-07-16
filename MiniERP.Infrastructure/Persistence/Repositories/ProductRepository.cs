using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;


namespace MiniERP.Infrastructure.Persistence.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly ApplicationDbContext _context;

    public ProductRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Product>> GetAllAsync()
    {
        return await _context.Products
            .Include(p => p.Category)
            .Include(p => p.AttributeValues)
                .ThenInclude(av => av.ProductAttribute)
            // 🌟 YENİ: Alt varyantları ve varyantlara ait özellikleri de çekiyoruz
            .Include(p => p.Variants)
                .ThenInclude(v => v.AttributeValues)
                    .ThenInclude(av => av.ProductAttribute)
            .ToListAsync();
    }

    public async Task<Product?> GetByIdAsync(Guid id)
    {
        return await _context.Products
            .Include(p => p.Category)
            .Include(p => p.AttributeValues)
                .ThenInclude(av => av.ProductAttribute)
            // 🌟 YENİ: Alt varyantları ve varyantlara ait özellikleri de çekiyoruz
            .Include(p => p.Variants)
                .ThenInclude(v => v.AttributeValues)
                    .ThenInclude(av => av.ProductAttribute)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task AddAsync(Product product)
    {
        await _context.Products.AddAsync(product);
    }

    public void Update(Product product)
    {
        _context.Products.Update(product);
    }

    public void Delete(Product product)
    {
        _context.Products.Remove(product);
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync() > 0;
    }

    // ProductRepository.cs içine eklenecek yeni metot:
    public void RemoveAttributes(IEnumerable<ProductAttributeValue> attributes)
    {
        _context.Set<ProductAttributeValue>().RemoveRange(attributes);
    }

    public async Task AddAttributeValueAsync(ProductAttributeValue attribute)
    {
        await _context.Set<ProductAttributeValue>().AddAsync(attribute);
    }
}