using MiniERP.Application.DTOs.Warehouse;

namespace MiniERP.Application.Services.Interfaces;

public interface IWarehouseService
{
    Task<IReadOnlyList<WarehouseDto>> GetAllAsync();
    Task<WarehouseDto?> GetByIdAsync(Guid id);
    Task<Guid> ResolveWarehouseIdAsync(Guid? warehouseId);
    Task<WarehouseDto> CreateAsync(CreateWarehouseDto dto);
    Task<WarehouseDto> UpdateAsync(Guid id, UpdateWarehouseDto dto);
    Task EnsureDefaultWarehouseAsync(string tenantId);
    Task EnsureWipWarehouseAsync(string? tenantId = null);
}
