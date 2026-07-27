using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.API.Extensions;
using MiniERP.Application.Common;
using MiniERP.Application.DTOs.StockTransfer;
using MiniERP.Application.Services.Interfaces;

namespace MiniERP.API.Controllers;

[Authorize(Roles = RoleNames.WarehouseOps)]
[ApiController]
[Route("api/stock-transfers")]
public class StockTransfersController : ControllerBase
{
    private readonly IStockTransferService _service;
    private readonly IValidator<CreateStockTransferDto> _createValidator;

    public StockTransfersController(
        IStockTransferService service,
        IValidator<CreateStockTransferDto> createValidator)
    {
        _service = service;
        _createValidator = createValidator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStockTransferDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var created = await _service.CreateAsync(dto);
        return Ok(created);
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> Complete(Guid id) => Ok(await _service.CompleteAsync(id));

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id) => Ok(await _service.CancelAsync(id));
}
