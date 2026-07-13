using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class CustomerProductPriceRepository : ICustomerProductPriceRepository
{
    private readonly ApplicationDbContext _context;
    public CustomerProductPriceRepository(ApplicationDbContext context) { _context = context; }

    public async Task<IEnumerable<CustomerProductPrice>> GetAllAsync()
    {
        // Include ile Müşteri ve Ürün bilgilerini de sorguya dahil ediyoruz
        return await _context.CustomerProductPrices
            .Include(cpp => cpp.Customer)
            .Include(cpp => cpp.Product)
            .ToListAsync();
    }

    public async Task<CustomerProductPrice?> GetByCustomerAndProductAsync(Guid customerId, Guid productId)
    {
        return await _context.CustomerProductPrices
            .FirstOrDefaultAsync(cpp => cpp.CustomerId == customerId && cpp.ProductId == productId);
    }

    public async Task<CustomerProductPrice?> GetByIdAsync(Guid id)
    {
        return await _context.CustomerProductPrices
            .Include(cpp => cpp.Customer)
            .Include(cpp => cpp.Product)
            .FirstOrDefaultAsync(cpp => cpp.Id == id);
    }

    public async Task AddAsync(CustomerProductPrice entity) => await _context.CustomerProductPrices.AddAsync(entity);
    public void Update(CustomerProductPrice entity) => _context.CustomerProductPrices.Update(entity);
    public void Delete(CustomerProductPrice entity) => _context.CustomerProductPrices.Remove(entity);

    public async Task DeleteByProductIdsAsync(IEnumerable<Guid> productIds)
    {
        var prices = await _context.CustomerProductPrices
            .Where(cpp => productIds.Contains(cpp.ProductId))
            .ToListAsync();
        _context.CustomerProductPrices.RemoveRange(prices);
    }

    public async Task<bool> SaveChangesAsync() => await _context.SaveChangesAsync() > 0;
}