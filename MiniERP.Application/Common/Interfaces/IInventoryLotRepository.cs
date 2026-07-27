using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface IInventoryLotRepository
{
    Task<IReadOnlyList<InventoryLot>> GetByProductIdAsync(Guid productId);
    Task<InventoryLot?> GetByProductWarehouseAndLotAsync(Guid productId, Guid warehouseId, string lotNumber);
    Task<IReadOnlyList<InventoryLot>> GetAvailableFefoAsync(Guid productId, Guid warehouseId);
    Task AddAsync(InventoryLot lot);
}
