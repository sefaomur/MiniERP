using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.API.Extensions;
using MiniERP.Application.Common;
using MiniERP.Application.DTOs.Bom;
using MiniERP.Application.Services.Interfaces;

namespace MiniERP.API.Controllers;

[Authorize]
[ApiController]
[Route("api/boms")]
public class BomsController : ControllerBase
{
    private readonly IBomService _service;
    private readonly IValidator<UpsertBomDto> _validator;

    public BomsController(IBomService service, IValidator<UpsertBomDto> validator)
    {
        _service = service;
        _validator = validator;
    }

    [HttpGet("by-product/{productId:guid}")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Production}")]
    public async Task<IActionResult> GetByProduct(Guid productId)
    {
        var result = await _service.GetByProductIdAsync(productId);
        return result == null ? NotFound() : Ok(result);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPut("by-product/{productId:guid}")]
    public async Task<IActionResult> Upsert(Guid productId, [FromBody] UpsertBomDto dto)
    {
        await _validator.ValidateAndThrowAsync(dto);
        var result = await _service.UpsertAsync(productId, dto);
        return Ok(result);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpDelete("by-product/{productId:guid}")]
    public async Task<IActionResult> Delete(Guid productId)
    {
        await _service.DeleteByProductIdAsync(productId);
        return NoContent();
    }
}
