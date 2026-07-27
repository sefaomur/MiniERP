using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.Common;
using MiniERP.Application.Services.Interfaces;

namespace MiniERP.API.Controllers;

[Authorize(Roles = RoleNames.PlanningOps)]
[ApiController]
[Route("api/planning")]
public class PlanningController : ControllerBase
{
    private readonly IPlanningService _service;

    public PlanningController(IPlanningService service)
    {
        _service = service;
    }

    /// <summary>Onaylı satış siparişlerinden üretim / satın alma önerileri (BOM patlatma).</summary>
    [HttpGet("suggestions")]
    public async Task<IActionResult> GetSuggestions() =>
        Ok(await _service.GetSuggestionsAsync());
}
