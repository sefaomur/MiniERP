using MiniERP.Application.DTOs.SalesOrder;

namespace MiniERP.Application.Services.Interfaces;

public interface ISalesOrderService
{
    Task<IReadOnlyList<SalesOrderDto>> GetAllAsync();
    Task<SalesOrderDto?> GetByIdAsync(Guid id);
    Task<SalesOrderDto> CreateAsync(CreateSalesOrderDto dto);
    Task<SalesOrderDto> UpdateAsync(Guid id, UpdateSalesOrderDto dto);
    Task DeleteAsync(Guid id);
    Task<SalesOrderDto> ConfirmAsync(Guid id);
    Task<SalesOrderDto> CancelAsync(Guid id);
    Task<SalesOrderDto> FulfillAsync(Guid id, FulfillSalesOrderDto? dto = null);
    Task<SalesOrderAvailabilityDto> GetAvailabilityAsync(Guid id);
}
