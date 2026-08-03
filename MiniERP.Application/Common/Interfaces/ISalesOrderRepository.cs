using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface ISalesOrderRepository
{
    Task<IReadOnlyList<SalesOrder>> GetAllAsync();
    Task<SalesOrder?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<SalesOrder>> GetByCustomerAsync(Guid customerId);
    Task AddAsync(SalesOrder order);
    void Remove(SalesOrder order);
    void RemoveLines(IEnumerable<SalesOrderLine> lines);
}
