using MiniERP.Application.DTOs.StockTransfer;

namespace MiniERP.Application.Services.Interfaces;

public interface IStockTransferService
{
    Task<IReadOnlyList<StockTransferDto>> GetAllAsync();
    Task<StockTransferDto?> GetByIdAsync(Guid id);
    Task<StockTransferDto> CreateAsync(CreateStockTransferDto dto);
    Task<StockTransferDto> CompleteAsync(Guid id);
    Task<StockTransferDto> CancelAsync(Guid id);
}
