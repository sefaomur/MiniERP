using MiniERP.Application.DTOs.Dashboard;

namespace MiniERP.Application.Services.Interfaces;

public interface IDashboardService
{
    Task<RoleDashboardDto> GetForCurrentUserAsync();
    Task<DashboardKpiDto> GetKpisAsync();
    Task<IEnumerable<WeeklySalesDto>> GetWeeklySalesAsync();
}
