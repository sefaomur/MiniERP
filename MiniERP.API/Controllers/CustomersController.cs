using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.Common;
using MiniERP.Application.DTOs.Customer;
using MiniERP.Application.Services.Interfaces;
using MiniERP.API.Extensions;

namespace MiniERP.API.Controllers;

[Authorize(Roles = RoleNames.CustomerOps)]
[ApiController]
[Route("api/[controller]")]
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _customerService;
    private readonly ICustomerAccountService _customerAccountService;
    private readonly IValidator<CreateCustomerDto> _createValidator;
    private readonly IValidator<UpdateCustomerDto> _updateValidator;

    public CustomersController(
        ICustomerService customerService,
        ICustomerAccountService customerAccountService,
        IValidator<CreateCustomerDto> createValidator,
        IValidator<UpdateCustomerDto> updateValidator)
    {
        _customerService = customerService;
        _customerAccountService = customerAccountService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _customerService.GetAllAsync());

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var customer = await _customerService.GetByIdAsync(id);
        return customer == null ? NotFound() : Ok(customer);
    }

    /// <summary>Cariye ait satış, alış, sipariş, fatura ve para hareketlerinin birleşik görünümü.</summary>
    [HttpGet("{id}/account-detail")]
    public async Task<IActionResult> GetAccountDetail(Guid id, [FromQuery] DateTime? asOf) =>
        Ok(await _customerAccountService.GetDetailAsync(id, asOf));

    [HttpPost]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Sales},{RoleNames.Purchasing}")]
    public async Task<IActionResult> Create([FromBody] CreateCustomerDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var result = await _customerService.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Sales},{RoleNames.Purchasing}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);
        await _customerService.UpdateAsync(id, dto);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _customerService.DeleteAsync(id);
        return NoContent();
    }
}
