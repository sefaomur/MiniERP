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

    public InvoicesController(IInvoiceService service)
    {
        _service = service;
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

    [HttpPost("{id}/warehouse-approve")]
    [Authorize(Roles = RoleNames.WarehouseOps)]
    public async Task<IActionResult> ApproveWarehouse(Guid id, [FromBody] ApproveWarehouseDto? dto = null)
    {
        var result = await _service.ApproveWarehouseAsync(id, dto);
        return Ok(result);
    }

    /// <summary>Depo malı kabul etmezse belge stok işlemeden reddedilir; sipariş yeniden sevke açılır.</summary>
    [HttpPost("{id}/warehouse-reject")]
    [Authorize(Roles = RoleNames.WarehouseOps)]
    public async Task<IActionResult> RejectWarehouse(Guid id, [FromBody] RejectWarehouseDto dto)
    {
        var result = await _service.RejectWarehouseAsync(id, dto);
        return Ok(result);
    }

    /// <summary>PO × mal kabul × tedarikçi faturası eşleşme önizlemesi (alış irsaliyesi).</summary>
    [HttpPost("{waybillId}/match-preview")]
    [Authorize(Roles = RoleNames.InvoiceOps)]
    public async Task<IActionResult> PreviewMatch(
        Guid waybillId,
        [FromBody] CreateInvoiceFromWaybillDto? dto = null)
    {
        var result = await _service.PreviewMatchAsync(waybillId, dto);
        return Ok(result);
    }

    [HttpPost("{waybillId}/create-from-waybill")]
    [Authorize(Roles = RoleNames.InvoiceOps)]
    public async Task<IActionResult> CreateFromWaybill(
        Guid waybillId,
        [FromBody] CreateInvoiceFromWaybillDto? dto = null)
    {
        var result = await _service.CreateInvoiceFromWaybillAsync(waybillId, dto);
        return Ok(result);
    }

    [HttpPost("{id}/cancel")]
    [Authorize(Roles = RoleNames.InvoiceOps)]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelInvoiceDto dto)
    {
        var result = await _service.CancelAsync(id, dto);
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
