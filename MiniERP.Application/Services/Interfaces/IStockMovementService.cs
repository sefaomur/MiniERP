using MiniERP.Application.DTOs.StockMovement;

namespace MiniERP.Application.Services.Interfaces;

public interface IStockMovementService
{
    Task CreateMovementAsync(CreateStockMovementDto dto);
}