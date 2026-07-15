using FluentValidation;
using MiniERP.Application.DTOs.Invoice;

namespace MiniERP.Application.Validators;

public class CreateInvoiceDtoValidator : AbstractValidator<CreateInvoiceDto>
{
    public CreateInvoiceDtoValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Cari seçilmelidir.");
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Lines).NotEmpty().WithMessage("Fatura en az bir kalem içermelidir.");
        RuleForEach(x => x.Lines).SetValidator(new CreateInvoiceLineDtoValidator());
    }
}

public class CreateInvoiceLineDtoValidator : AbstractValidator<CreateInvoiceLineDto>
{
    public CreateInvoiceLineDtoValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TaxRate).InclusiveBetween(0, 100);
    }
}

public class UpdateInvoiceStatusDtoValidator : AbstractValidator<UpdateInvoiceStatusDto>
{
    public UpdateInvoiceStatusDtoValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
    }
}
