using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.Common;
using MiniERP.Application.Services.Interfaces;

namespace MiniERP.API.Controllers;

[Authorize(Roles = RoleNames.CostReportRead)]
[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _service;

    public ReportsController(IReportService service)
    {
        _service = service;
    }

    /// <summary>Stok değerleme: ürün × depo hareketli ortalama maliyet ve potansiyel satış değeri.</summary>
    [HttpGet("stock-valuation")]
    public async Task<IActionResult> GetStockValuation() =>
        Ok(await _service.GetStockValuationAsync());

    /// <summary>Ürün kârlılığı: satış hasılatı − satılan malın maliyeti (COGS).</summary>
    [HttpGet("profitability")]
    public async Task<IActionResult> GetProfitability(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to) =>
        Ok(await _service.GetProfitabilityAsync(from, to));
}
