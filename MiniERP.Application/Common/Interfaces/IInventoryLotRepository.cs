using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface IInventoryLotRepository
{
    Task<IReadOnlyList<InventoryLot>> GetByProductIdAsync(Guid productId);
    Task<InventoryLot?> GetByProductAndLotNumberAsync(Guid productId, string lotNumber);
    Task<IReadOnlyList<InventoryLot>> GetAvailableFefoAsync(Guid productId);
    Task AddAsync(InventoryLot lot);
}
