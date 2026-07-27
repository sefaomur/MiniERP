using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.Common;
using MiniERP.Application.DTOs.CustomerProductPrice;
using MiniERP.Application.Services.Interfaces;
using MiniERP.API.Extensions;

namespace MiniERP.API.Controllers;

[Authorize(Roles = RoleNames.SalesOps)]
[ApiController]
[Route("api/[controller]")]
public class CustomerProductPricesController : ControllerBase
{
    private readonly ICustomerProductPriceService _service;
    private readonly IValidator<CreateCustomerProductPriceDto> _createValidator;
    private readonly IValidator<UpdateCustomerProductPriceDto> _updateValidator;

    public CustomerProductPricesController(
        ICustomerProductPriceService service,
        IValidator<CreateCustomerProductPriceDto> createValidator,
        IValidator<UpdateCustomerProductPriceDto> updateValidator)
    {
        _service = service;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id);
        return result != null ? Ok(result) : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomerProductPriceDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var result = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerProductPriceDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);
        await _service.UpdateAsync(id, dto);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _service.DeleteAsync(id);
        return NoContent();
    }
}
