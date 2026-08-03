using MiniERP.Application.DTOs.AdjustmentDocument;
using MiniERP.Domain.Enums;
using FluentValidation;

namespace MiniERP.Application.Validators;

public class CreateAdjustmentDocumentDtoValidator : AbstractValidator<CreateAdjustmentDocumentDto>
{
    public CreateAdjustmentDocumentDtoValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.DocumentKind)
            .Must(k => k is DocumentKind.CreditNote or DocumentKind.DebitNote)
            .WithMessage("Yalnızca alacak veya borç dekontu.");
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).SetValidator(new CreateTradeDocumentLineDtoValidator());
        RuleFor(x => x.ExternalDocumentNumber)
            .NotEmpty()
            .When(x => x.Type == InvoiceType.Purchase)
            .MaximumLength(64);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}
