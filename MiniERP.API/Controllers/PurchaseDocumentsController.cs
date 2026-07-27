using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.API.Extensions;
using MiniERP.Application.Common;
using MiniERP.Application.DTOs.TradeDocument;
using MiniERP.Application.Services.Interfaces;

namespace MiniERP.API.Controllers;

[Authorize(Roles = RoleNames.PurchasingOps)]
[ApiController]
[Route("api/purchase-documents")]
public class PurchaseDocumentsController : ControllerBase
{
    private readonly ITradeDocumentService _service;
    private readonly IValidator<CreatePurchaseDocumentDto> _validator;

    public PurchaseDocumentsController(
        ITradeDocumentService service,
        IValidator<CreatePurchaseDocumentDto> validator)
    {
        _service = service;
        _validator = validator;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreatePurchaseDocumentDto dto)
    {
        await _validator.ValidateAndThrowAsync(dto);
        var result = await _service.CreatePurchaseDocumentAsync(dto);
        return CreatedAtAction(
            nameof(InvoicesController.GetById),
            "Invoices",
            new { id = result.InvoiceId },
            result);
    }
}
