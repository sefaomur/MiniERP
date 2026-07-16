using MiniERP.Domain.Entities;
namespace MiniERP.Application.Common.Interfaces;

public interface IProductAttributeRepository
{
    Task<IEnumerable<ProductAttribute>> GetAllAsync();
    Task<ProductAttribute?> GetByIdAsync(Guid id);
    Task AddAsync(ProductAttribute productAttribute);
    void Update(ProductAttribute productAttribute);
    void Delete(ProductAttribute productAttribute);
    Task<bool> SaveChangesAsync();
}