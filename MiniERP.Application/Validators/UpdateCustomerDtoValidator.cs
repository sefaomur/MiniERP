using FluentValidation;
using MiniERP.Application.DTOs.Customer;

namespace MiniERP.Application.Validators;

public class UpdateCustomerDtoValidator : AbstractValidator<UpdateCustomerDto>
{
    public UpdateCustomerDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Address).MaximumLength(500);
        RuleFor(x => x.City).MaximumLength(100);
        RuleFor(x => x.DefaultPaymentTermDays)
            .InclusiveBetween(0, 3650)
            .When(x => x.DefaultPaymentTermDays.HasValue);
        RuleFor(x => x.CreditLimit)
            .GreaterThanOrEqualTo(0)
            .When(x => x.CreditLimit.HasValue);
    }
}
