using MiniERP.Domain.Entities;
namespace MiniERP.Application.Common.Interfaces;

public interface IInvoiceRepository
{
    Task<IEnumerable<Invoice>> GetAllAsync();
    Task<Invoice?> GetByIdAsync(Guid id);
    Task AddAsync(Invoice invoice);
    void Delete(Invoice invoice);
    Task<int> CountAsync();
    Task<bool> ExternalNumberExistsAsync(Guid customerId, string externalInvoiceNumber);
    Task<bool> SaveChangesAsync();
}
