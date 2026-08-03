using FluentValidation;
using MiniERP.Application.DTOs.Customer;

namespace MiniERP.Application.Validators;

public class CreateCustomerDtoValidator : AbstractValidator<CreateCustomerDto>
{
    public CreateCustomerDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Cari adı boş olamaz.")
            .MaximumLength(150).WithMessage("Cari adı çok uzun.");

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage("Geçersiz cari tipi.");

        RuleFor(x => x.Address).MaximumLength(500);
        RuleFor(x => x.City).MaximumLength(100);
        RuleFor(x => x.DefaultPaymentTermDays)
            .InclusiveBetween(0, 3650)
            .When(x => x.DefaultPaymentTermDays.HasValue)
            .WithMessage("Vade günü 0–3650 aralığında olmalıdır.");
        RuleFor(x => x.CreditLimit)
            .GreaterThanOrEqualTo(0)
            .When(x => x.CreditLimit.HasValue)
            .WithMessage("Risk limiti negatif olamaz.");
    }
}
