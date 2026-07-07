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
    }
}