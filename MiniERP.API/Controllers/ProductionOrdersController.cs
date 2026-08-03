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
    private readonly IValidator<ScrapProductionOperationDto> _scrapOpValidator;
    private readonly IValidator<ReworkProductionOperationDto> _reworkOpValidator;

    public ProductionOrdersController(
        IProductionOrderService service,
        IValidator<CreateProductionOrderDto> createValidator,
        IValidator<CompleteProductionOperationDto> completeOpValidator,
        IValidator<ScrapProductionOperationDto> scrapOpValidator,
        IValidator<ReworkProductionOperationDto> reworkOpValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _completeOpValidator = completeOpValidator;
        _scrapOpValidator = scrapOpValidator;
        _reworkOpValidator = reworkOpValidator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    [HttpGet("shop-floor")]
    public async Task<IActionResult> GetShopFloor([FromQuery] Guid? workCenterId = null) =>
        Ok(await _service.GetShopFloorQueueAsync(workCenterId));

    [HttpGet("work-center-load")]
    public async Task<IActionResult> GetWorkCenterLoad() =>
        Ok(await _service.GetWorkCenterLoadAsync());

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

    [HttpPost("{id:guid}/operations/{operationId:guid}/scrap")]
    public async Task<IActionResult> ScrapOperation(
        Guid id,
        Guid operationId,
        [FromBody] ScrapProductionOperationDto dto)
    {
        await _scrapOpValidator.ValidateAndThrowAsync(dto);
        var result = await _service.ScrapOperationAsync(id, operationId, dto);
        return Ok(result);
    }

    [HttpPost("{id:guid}/operations/{operationId:guid}/rework")]
    public async Task<IActionResult> ReworkOperation(
        Guid id,
        Guid operationId,
        [FromBody] ReworkProductionOperationDto dto)
    {
        await _reworkOpValidator.ValidateAndThrowAsync(dto);
        var result = await _service.ReworkOperationAsync(id, operationId, dto);
        return Ok(result);
    }

    [HttpPost("{id:guid}/confirmations/{confirmationId:guid}/reverse")]
    public async Task<IActionResult> ReverseConfirmation(Guid id, Guid confirmationId) =>
        Ok(await _service.ReverseConfirmationAsync(id, confirmationId));

    [HttpPost("{id:guid}/short-close")]
    public async Task<IActionResult> ShortClose(Guid id, [FromBody] ShortCloseDto? dto = null) =>
        Ok(await _service.ShortCloseAsync(id, dto?.ScrapReason));

    [HttpPost("{id:guid}/split")]
    public async Task<IActionResult> Split(Guid id, [FromBody] SplitProductionOrderDto dto) =>
        Ok(await _service.SplitAsync(id, dto));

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

public class ShortCloseDto
{
    public string? ScrapReason { get; set; }
}
