using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.Common;
using MiniERP.Application.DTOs.Treasury;
using MiniERP.Application.Services.Interfaces;

namespace MiniERP.API.Controllers;

[Authorize(Roles = RoleNames.PaymentRead)]
[ApiController]
[Route("api/treasury-accounts")]
public class TreasuryAccountsController : ControllerBase
{
    private readonly ITreasuryAccountService _service;

    public TreasuryAccountsController(ITreasuryAccountService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool activeOnly = false) =>
        Ok(await _service.GetAllAsync(activeOnly));

    [HttpPost]
    [Authorize(Roles = RoleNames.PaymentOps)]
    public async Task<IActionResult> Create([FromBody] CreateTreasuryAccountDto dto) =>
        Ok(await _service.CreateAsync(dto));

    [HttpPut("{id:guid}")]
    [Authorize(Roles = RoleNames.PaymentOps)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTreasuryAccountDto dto) =>
        Ok(await _service.UpdateAsync(id, dto));
}

[Authorize(Roles = RoleNames.PaymentRead)]
[ApiController]
[Route("api/account-reconciliations")]
public class AccountReconciliationsController : ControllerBase
{
    private readonly IAccountReconciliationService _service;

    public AccountReconciliationsController(IAccountReconciliationService service) => _service = service;

    [HttpGet("preview")]
    public async Task<IActionResult> Preview(
        [FromQuery] Guid accountId,
        [FromQuery] DateTime periodStart,
        [FromQuery] DateTime periodEnd) =>
        Ok(await _service.PreviewAsync(accountId, periodStart, periodEnd));

    [HttpGet]
    public async Task<IActionResult> GetByAccount([FromQuery] Guid accountId) =>
        Ok(await _service.GetByAccountAsync(accountId));

    [HttpPost]
    [Authorize(Roles = RoleNames.PaymentOps)]
    public async Task<IActionResult> Create([FromBody] CreateReconciliationDto dto) =>
        Ok(await _service.CreateAsync(dto));
}
