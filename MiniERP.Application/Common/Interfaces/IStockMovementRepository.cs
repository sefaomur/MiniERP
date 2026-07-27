using MiniERP.Domain.Entities;
namespace MiniERP.Application.Common.Interfaces;

public interface IStockMovementRepository
{
    Task<IEnumerable<StockMovement>> GetAllAsync();
    Task<StockMovement?> GetByIdAsync(Guid id);
    Task AddAsync(StockMovement entity);
    void Delete(StockMovement entity);
    Task<bool> SaveChangesAsync();
    Task<bool> ExistsForProductAsync(Guid productId);
    Task DeleteByProductIdsAsync(IEnumerable<Guid> productIds);
}