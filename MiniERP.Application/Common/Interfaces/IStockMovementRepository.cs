using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface IStockMovementRepository
{
    Task AddAsync(StockMovement movement);
}