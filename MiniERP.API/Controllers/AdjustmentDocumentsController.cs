using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Application.Common;
using MiniERP.Application.DTOs.AdjustmentDocument;
using MiniERP.Application.Services.Interfaces;
using MiniERP.API.Extensions;

namespace MiniERP.API.Controllers;

[Authorize(Roles = RoleNames.InvoiceOps)]
[ApiController]
[Route("api/adjustment-documents")]
public class AdjustmentDocumentsController : ControllerBase
{
    private readonly IAdjustmentDocumentService _service;
    private readonly IValidator<CreateAdjustmentDocumentDto> _validator;

    public AdjustmentDocumentsController(
        IAdjustmentDocumentService service,
        IValidator<CreateAdjustmentDocumentDto> validator)
    {
        _service = service;
        _validator = validator;
    }

    /// <summary>İade (mal) veya fiyat farkı (alacak/borç dekontu) oluşturur.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAdjustmentDocumentDto dto)
    {
        await _validator.ValidateAndThrowAsync(dto);
        var result = await _service.CreateAsync(dto);
        return CreatedAtAction(
            nameof(InvoicesController.GetById),
            "Invoices",
            new { id = result.InvoiceId },
            result);
    }
}
