using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.Services.Interfaces;

namespace MiniERP.API.Controllers;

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
        var result = await _dashboardService.GetKpisAsync();
        return Ok(result);
    }
}