using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.DTOs.CustomerProductPrice;
using MiniERP.Application.Services.Interfaces;

namespace MiniERP.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class CustomerProductPricesController : ControllerBase
{
    private readonly ICustomerProductPriceService _service;

    public CustomerProductPricesController(ICustomerProductPriceService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id);
        return result != null ? Ok(result) : NotFound("Özel fiyat bulunamadı.");
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCustomerProductPriceDto dto)
    {
        var result = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerProductPriceDto dto)
    {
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