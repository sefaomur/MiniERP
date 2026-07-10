using MiniERP.Domain.Entities;
namespace MiniERP.Application.Common.Interfaces;

public interface ICustomerProductPriceRepository
{
    Task<IEnumerable<CustomerProductPrice>> GetAllAsync();
    Task<CustomerProductPrice?> GetByIdAsync(Guid id);
    Task AddAsync(CustomerProductPrice entity);
    void Update(CustomerProductPrice entity);
    void Delete(CustomerProductPrice entity);
    Task<bool> SaveChangesAsync();
}