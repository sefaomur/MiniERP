using MiniERP.Application.DTOs.StockMovement;
namespace MiniERP.Application.Services.Interfaces;

public interface IStockMovementService
{
    Task<IEnumerable<StockMovementDto>> GetAllAsync();
    Task<StockMovementDto> CreateAsync(CreateStockMovementDto dto);
}