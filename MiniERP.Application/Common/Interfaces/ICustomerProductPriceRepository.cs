using MiniERP.Domain.Entities;
namespace MiniERP.Application.Common.Interfaces;

public interface ICustomerProductPriceRepository
{
    Task<IEnumerable<CustomerProductPrice>> GetAllAsync();
    Task<CustomerProductPrice?> GetByIdAsync(Guid id);
    Task<CustomerProductPrice?> GetByCustomerAndProductAsync(Guid customerId, Guid productId);
    Task AddAsync(CustomerProductPrice entity);
    void Update(CustomerProductPrice entity);
    void Delete(CustomerProductPrice entity);
    Task DeleteByProductIdsAsync(IEnumerable<Guid> productIds);
    Task<bool> SaveChangesAsync();
}