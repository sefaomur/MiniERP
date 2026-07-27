using MiniERP.Application.DTOs.Bom;

namespace MiniERP.Application.Services.Interfaces;

public interface IBomService
{
    Task<BomDto?> GetByProductIdAsync(Guid productId);
    Task<BomDto> UpsertAsync(Guid productId, UpsertBomDto dto);
    Task DeleteByProductIdAsync(Guid productId);
}
