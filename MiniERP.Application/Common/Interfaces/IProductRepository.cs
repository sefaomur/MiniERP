using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id);
    Task<IEnumerable<Product>> GetAllAsync();
    Task AddAsync(Product product);
    void Update(Product product);
    void Delete(Product product);
    Task<bool> SaveChangesAsync(); // Değişiklikleri veritabanına kaydetmek için
                                   // IProductRepository.cs içine eklenecek yeni satır:
    void RemoveAttributes(IEnumerable<ProductAttributeValue> attributes);
    Task AddAttributeValueAsync(ProductAttributeValue attribute);
}