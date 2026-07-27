using FluentValidation;
using MiniERP.Application.DTOs.Operation;

namespace MiniERP.Application.Validators;

public class CreateOperationDtoValidator : AbstractValidator<CreateOperationDto>
{
    public CreateOperationDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}

public class UpdateOperationDtoValidator : AbstractValidator<UpdateOperationDto>
{
    public UpdateOperationDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}
