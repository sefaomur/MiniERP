using MiniERP.Application.DTOs.Report;

namespace MiniERP.Application.Services.Interfaces;

public interface IReportService
{
    Task<StockValuationDto> GetStockValuationAsync();
    Task<ProfitabilityDto> GetProfitabilityAsync(DateTime? from = null, DateTime? to = null);
}
