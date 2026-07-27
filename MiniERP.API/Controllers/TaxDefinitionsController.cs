using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.API.Extensions;
using MiniERP.Application.Common;
using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Application.Services.Interfaces;

namespace MiniERP.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TaxDefinitionsController : ControllerBase
{
    private readonly ITaxDefinitionService _service;
    private readonly IValidator<CreateTaxDefinitionDto> _createValidator;
    private readonly IValidator<UpdateTaxDefinitionDto> _updateValidator;

    public TaxDefinitionsController(
        ITaxDefinitionService service,
        IValidator<CreateTaxDefinitionDto> createValidator,
        IValidator<UpdateTaxDefinitionDto> updateValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Sales},{RoleNames.Purchasing},{RoleNames.Accounting}")]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    [HttpGet("{id}")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Sales},{RoleNames.Purchasing},{RoleNames.Accounting}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id);
        return result == null ? NotFound() : Ok(result);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateTaxDefinitionDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var result = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, UpdateTaxDefinitionDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);
        await _service.UpdateAsync(id, dto);
        return NoContent();
    }

    [Authorize(Roles = RoleNames.Admin)]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
