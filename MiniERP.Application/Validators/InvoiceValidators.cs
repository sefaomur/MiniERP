using FluentValidation;
using MiniERP.Application.DTOs.Invoice;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Validators;

public class CreateInvoiceDtoValidator : AbstractValidator<CreateInvoiceDto>
{
    public CreateInvoiceDtoValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty().WithMessage("Cari seçilmelidir.");
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.ExternalInvoiceNumber)
            .NotEmpty()
            .When(x => x.Type == InvoiceType.Purchase)
            .WithMessage("Alış faturası için tedarikçi fatura numarası zorunludur.");
        RuleFor(x => x.ExternalInvoiceNumber).MaximumLength(100);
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
        RuleForEach(x => x.Taxes).SetValidator(new SelectedTaxDtoValidator());
    }
}

public class UpdateInvoiceStatusDtoValidator : AbstractValidator<UpdateInvoiceStatusDto>
{
    public UpdateInvoiceStatusDtoValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
    }
}
