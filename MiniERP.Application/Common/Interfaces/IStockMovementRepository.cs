using MiniERP.Domain.Entities;
namespace MiniERP.Application.Common.Interfaces;

public interface IStockMovementRepository
{
    Task<IEnumerable<StockMovement>> GetAllAsync();
    Task AddAsync(StockMovement entity);
    Task<bool> SaveChangesAsync();
    Task<bool> ExistsForProductAsync(Guid productId);
    Task DeleteByProductIdsAsync(IEnumerable<Guid> productIds);
}