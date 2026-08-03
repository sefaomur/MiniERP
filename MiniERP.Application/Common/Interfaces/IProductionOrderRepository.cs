using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface IProductionOrderRepository
{
    Task<IReadOnlyList<ProductionOrder>> GetAllAsync();
    Task<ProductionOrder?> GetByIdAsync(Guid id);
    Task AddAsync(ProductionOrder order);
    Task AddConfirmationAsync(ProductionOrderConfirmation confirmation);
    void Remove(ProductionOrder order);
}
