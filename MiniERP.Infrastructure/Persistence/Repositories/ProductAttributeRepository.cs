using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class ProductAttributeRepository : IProductAttributeRepository
{
    private readonly ApplicationDbContext _context;
    public ProductAttributeRepository(ApplicationDbContext context) { _context = context; }

    public async Task<IEnumerable<ProductAttribute>> GetAllAsync() => await _context.ProductAttributes.ToListAsync();
    public async Task<ProductAttribute?> GetByIdAsync(Guid id) => await _context.ProductAttributes.FirstOrDefaultAsync(x => x.Id == id);
    public async Task AddAsync(ProductAttribute productAttribute) => await _context.ProductAttributes.AddAsync(productAttribute);
    public void Update(ProductAttribute productAttribute) => _context.ProductAttributes.Update(productAttribute);
    public void Delete(ProductAttribute productAttribute) => _context.ProductAttributes.Remove(productAttribute);
    public async Task<bool> SaveChangesAsync() => await _context.SaveChangesAsync() > 0;
}