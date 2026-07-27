using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Common.Interfaces;

public interface IInvoiceRepository
{
    Task<IEnumerable<Invoice>> GetAllAsync();
    Task<Invoice?> GetByIdAsync(Guid id);
    Task AddAsync(Invoice invoice);
    void Delete(Invoice invoice);
    Task<Invoice?> GetBySourceWaybillIdAsync(Guid waybillId);
    Task<bool> ExternalNumberExistsAsync(Guid customerId, string externalInvoiceNumber, DocumentKind documentKind);
    Task<bool> SaveChangesAsync();
}
