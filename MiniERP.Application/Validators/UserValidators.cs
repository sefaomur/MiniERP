using FluentValidation;
using MiniERP.Application.Common;
using MiniERP.Application.DTOs.User;

namespace MiniERP.Application.Validators;

public class CreateUserDtoValidator : AbstractValidator<CreateUserDto>
{
    public CreateUserDtoValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6).MaximumLength(100);
        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(RoleNames.IsValid)
            .WithMessage("Geçersiz rol.");
    }
}

public class UpdateUserDtoValidator : AbstractValidator<UpdateUserDto>
{
    public UpdateUserDtoValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(RoleNames.IsValid)
            .WithMessage("Geçersiz rol.");
    }
}
