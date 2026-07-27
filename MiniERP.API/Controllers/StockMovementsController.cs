using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.Common;
using MiniERP.Application.DTOs.StockMovement;
using MiniERP.Application.Services.Interfaces;
using MiniERP.API.Extensions;

namespace MiniERP.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class StockMovementsController : ControllerBase
{
    private readonly IStockMovementService _service;
    private readonly IValidator<CreateStockMovementDto> _createValidator;

    public StockMovementsController(
        IStockMovementService service,
        IValidator<CreateStockMovementDto> createValidator)
    {
        _service = service;
        _createValidator = createValidator;
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.StockMovementRead)]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    [HttpPost]
    [Authorize(Roles = RoleNames.WarehouseOps)]
    public async Task<IActionResult> Create([FromBody] CreateStockMovementDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var result = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetAll), new { id = result.Id }, result);
    }
}
