using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.Common;
using MiniERP.Application.DTOs.Payment;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Enums;

namespace MiniERP.API.Controllers;

[Authorize(Roles = RoleNames.PaymentRead)]
[ApiController]
[Route("api/payments")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _service;
    private readonly IValidator<CreatePaymentDto> _createValidator;

    public PaymentsController(IPaymentService service, IValidator<CreatePaymentDto> createValidator)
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

    /// <summary>Cari bazlı bakiye listesi (faturalanan − ödenen).</summary>
    [HttpGet("balances")]
    public async Task<IActionResult> GetBalances() => Ok(await _service.GetBalancesAsync());

    /// <summary>Cari hesap ekstresi; borç/alacak ve yürüyen bakiye.</summary>
    [HttpGet("statement/{customerId:guid}")]
    public async Task<IActionResult> GetStatement(Guid customerId) =>
        Ok(await _service.GetStatementAsync(customerId));

    /// <summary>Açık alacak/borç yaşlandırması; vadeye göre kovalara dağıtır.</summary>
    [HttpGet("aging")]
    public async Task<IActionResult> GetAging(
        [FromQuery] PaymentDirection direction,
        [FromQuery] DateTime? asOf) =>
        Ok(await _service.GetAgingAsync(direction, asOf));

    /// <summary>Mahsup için kalanı olan faturalar.</summary>
    [HttpGet("open-invoices/{customerId:guid}")]
    public async Task<IActionResult> GetOpenInvoices(Guid customerId, [FromQuery] PaymentDirection direction) =>
        Ok(await _service.GetOpenInvoicesAsync(customerId, direction));

    [HttpPost]
    [Authorize(Roles = RoleNames.PaymentOps)]
    public async Task<IActionResult> Create([FromBody] CreatePaymentDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);
        var result = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>Mali kayıt silinmez; gerekçeyle iptal edilir ve mahsupları geri alınır.</summary>
    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = RoleNames.PaymentOps)]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelPaymentDto dto)
    {
        var result = await _service.CancelAsync(id, dto);
        return Ok(result);
    }
}
