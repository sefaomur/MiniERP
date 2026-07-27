using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.Common;
using MiniERP.Application.DTOs.Invoice;
using MiniERP.Application.Services.Interfaces;
using MiniERP.API.Extensions;

namespace MiniERP.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class InvoicesController : ControllerBase
{
    private readonly IInvoiceService _service;
    private readonly IValidator<UpdateInvoiceStatusDto> _statusValidator;

    public InvoicesController(
        IInvoiceService service,
        IValidator<UpdateInvoiceStatusDto> statusValidator)
    {
        _service = service;
        _statusValidator = statusValidator;
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleNames.InvoiceOps},{RoleNames.Warehouse}")]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    [HttpGet("{id}")]
    [Authorize(Roles = $"{RoleNames.InvoiceOps},{RoleNames.Warehouse}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpPut("{id}/status")]
    [Authorize(Roles = RoleNames.InvoiceOps)]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateInvoiceStatusDto dto)
    {
        await _statusValidator.ValidateAndThrowAsync(dto);
        await _service.UpdateStatusAsync(id, dto);
        return NoContent();
    }

    [HttpPost("{id}/warehouse-approve")]
    [Authorize(Roles = RoleNames.WarehouseOps)]
    public async Task<IActionResult> ApproveWarehouse(Guid id, [FromBody] ApproveWarehouseDto? dto = null)
    {
        var result = await _service.ApproveWarehouseAsync(id, dto);
        return Ok(result);
    }

    [HttpPost("{waybillId}/create-from-waybill")]
    [Authorize(Roles = RoleNames.InvoiceOps)]
    public async Task<IActionResult> CreateFromWaybill(Guid waybillId)
    {
        var result = await _service.CreateInvoiceFromWaybillAsync(waybillId);
        return Ok(result);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
