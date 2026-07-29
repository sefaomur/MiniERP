using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface IWarehouseRepository
{
    Task<IReadOnlyList<Warehouse>> GetAllAsync();
    Task<Warehouse?> GetByIdAsync(Guid id);
    Task<Warehouse?> GetDefaultAsync();
    Task<Warehouse?> GetByCodeAsync(string code);
    Task AddAsync(Warehouse warehouse);
    void Update(Warehouse warehouse);
    Task<int> CountActiveAsync();
}

public interface IProductStockRepository
{
    Task<ProductStock?> GetAsync(Guid productId, Guid warehouseId);
    Task<IReadOnlyList<ProductStock>> GetByProductAsync(Guid productId);

    /// <summary>Stok değerleme için tüm bakiyeler (ürün + depo dahil).</summary>
    Task<IReadOnlyList<ProductStock>> GetAllAsync();

    Task AddAsync(ProductStock stock);
    Task<int> SumQuantityAsync(Guid productId);
}

public interface IStockTransferRepository
{
    Task<IReadOnlyList<StockTransfer>> GetAllAsync();
    Task<StockTransfer?> GetByIdAsync(Guid id);
    Task AddAsync(StockTransfer transfer);
    void Update(StockTransfer transfer);
}
