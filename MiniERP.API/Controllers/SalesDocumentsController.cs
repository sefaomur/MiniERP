using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.API.Extensions;
using MiniERP.Application.Common;
using MiniERP.Application.DTOs.TradeDocument;
using MiniERP.Application.Services.Interfaces;

namespace MiniERP.API.Controllers;

[Authorize(Roles = RoleNames.SalesOps)]
[ApiController]
[Route("api/sales-documents")]
public class SalesDocumentsController : ControllerBase
{
    private readonly ITradeDocumentService _service;
    private readonly IValidator<CreateSalesDocumentDto> _validator;

    public SalesDocumentsController(
        ITradeDocumentService service,
        IValidator<CreateSalesDocumentDto> validator)
    {
        _service = service;
        _validator = validator;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSalesDocumentDto dto)
    {
        await _validator.ValidateAndThrowAsync(dto);
        var result = await _service.CreateSalesDocumentAsync(dto);
        return CreatedAtAction(
            nameof(InvoicesController.GetById),
            "Invoices",
            new { id = result.InvoiceId },
            result);
    }
}
