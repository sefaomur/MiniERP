using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface IPurchaseOrderRepository
{
    Task<IReadOnlyList<PurchaseOrder>> GetAllAsync();
    Task<PurchaseOrder?> GetByIdAsync(Guid id);
    Task AddAsync(PurchaseOrder order);
    void Remove(PurchaseOrder order);
    void RemoveLines(IEnumerable<PurchaseOrderLine> lines);
}
