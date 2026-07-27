using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.Common;
using MiniERP.Application.Services.Interfaces;

namespace MiniERP.API.Controllers;

[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Sales},{RoleNames.Purchasing},{RoleNames.Production},{RoleNames.Accounting}")]
[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("kpi")]
    public async Task<IActionResult> GetKpis()
    {
        return Ok(await _dashboardService.GetKpisAsync());
    }

    [HttpGet("weekly-sales")]
    public async Task<IActionResult> GetWeeklySales()
    {
        return Ok(await _dashboardService.GetWeeklySalesAsync());
    }
}
