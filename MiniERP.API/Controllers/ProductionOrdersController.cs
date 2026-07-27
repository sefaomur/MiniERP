using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.Common;
using MiniERP.Application.DTOs.ProductionOrder;
using MiniERP.Application.Services.Interfaces;

namespace MiniERP.API.Controllers;

[Authorize(Roles = RoleNames.ProductionOps)]
[ApiController]
[Route("api/production-orders")]
public class ProductionOrdersController : ControllerBase
{
    private readonly IProductionOrderService _service;
    private readonly IValidator<CreateProductionOrderDto> _createValidator;
    private readonly IValidator<CompleteProductionOperationDto> _completeOpValidator;

    public ProductionOrdersController(
        IProductionOrderService service,
        IValidator<CreateProductionOrderDto> createValidator,
        IValidator<CompleteProductionOperationDto> completeOpValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _completeOpValidator = completeOpValidator;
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
    public async Task<IActionResult> Create([FromBody] CreateProductionOrderDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var result = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPost("{id:guid}/release")]
    public async Task<IActionResult> Release(Guid id) =>
        Ok(await _service.ReleaseAsync(id));

    [HttpPost("{id:guid}/operations/{operationId:guid}/complete")]
    public async Task<IActionResult> CompleteOperation(
        Guid id,
        Guid operationId,
        [FromBody] CompleteProductionOperationDto dto)
    {
        await _completeOpValidator.ValidateAndThrowAsync(dto);
        var result = await _service.CompleteOperationAsync(id, operationId, dto);
        return Ok(result);
    }

    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id) =>
        Ok(await _service.CancelAsync(id));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
