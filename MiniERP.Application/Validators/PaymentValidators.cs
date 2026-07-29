using FluentValidation;
using MiniERP.Application.DTOs.Payment;

namespace MiniERP.Application.Validators;

public class CreatePaymentDtoValidator : AbstractValidator<CreatePaymentDto>
{
    public CreatePaymentDtoValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Direction).IsInEnum();
        RuleFor(x => x.Method).IsInEnum();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.ReferenceNumber).MaximumLength(64);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleForEach(x => x.Allocations!).ChildRules(line =>
        {
            line.RuleFor(l => l.InvoiceId).NotEmpty();
            line.RuleFor(l => l.Amount).GreaterThan(0);
        }).When(x => x.Allocations != null);
    }
}
