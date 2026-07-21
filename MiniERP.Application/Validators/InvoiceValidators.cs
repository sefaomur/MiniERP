using FluentValidation;
using MiniERP.Application.DTOs.Invoice;

namespace MiniERP.Application.Validators;

public class UpdateInvoiceStatusDtoValidator : AbstractValidator<UpdateInvoiceStatusDto>
{
    public UpdateInvoiceStatusDtoValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
    }
}
