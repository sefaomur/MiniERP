using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.DTOs.StockMovement;
using MiniERP.Application.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace MiniERP.API.Controllers;
[Authorize]
[ApiController]
[Route("api/[controller]")]
public class StockMovementsController : ControllerBase
{
    private readonly IStockMovementService _stockMovementService;

    public StockMovementsController(IStockMovementService stockMovementService)
    {
        _stockMovementService = stockMovementService;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStockMovementDto dto)
    {
        try
        {
            await _stockMovementService.CreateMovementAsync(dto);
            return Ok(new { Message = "Stok hareketi başarıyla işlendi." });
        }
        catch (Exception ex)
        {
            // İş kuralı ihlali varsa (Örn: Yetersiz stok), 400 Bad Request döneriz
            return BadRequest(new { Message = ex.Message });
        }
    }
}