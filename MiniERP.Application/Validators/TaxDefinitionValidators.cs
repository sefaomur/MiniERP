using FluentValidation;
using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Validators;

public class CreateTaxDefinitionDtoValidator : AbstractValidator<CreateTaxDefinitionDto>
{
    public CreateTaxDefinitionDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.CalculationType).IsInEnum();
        RuleFor(x => x.Applicability).IsInEnum();
        RuleFor(x => x.DefaultValue).GreaterThanOrEqualTo(0);
        RuleFor(x => x.DefaultValue)
            .LessThanOrEqualTo(100)
            .When(x => x.CalculationType == TaxCalculationType.Percentage)
            .WithMessage("Yüzde vergi değeri 0 ile 100 arasında olmalıdır.");
    }
}

public class UpdateTaxDefinitionDtoValidator : AbstractValidator<UpdateTaxDefinitionDto>
{
    public UpdateTaxDefinitionDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(30);
        RuleFor(x => x.CalculationType).IsInEnum();
        RuleFor(x => x.Applicability).IsInEnum();
        RuleFor(x => x.DefaultValue).GreaterThanOrEqualTo(0);
        RuleFor(x => x.DefaultValue)
            .LessThanOrEqualTo(100)
            .When(x => x.CalculationType == TaxCalculationType.Percentage)
            .WithMessage("Yüzde vergi değeri 0 ile 100 arasında olmalıdır.");
    }
}

public class SelectedTaxDtoValidator : AbstractValidator<SelectedTaxDto>
{
    public SelectedTaxDtoValidator()
    {
        RuleFor(x => x.TaxDefinitionId).NotEmpty();
        RuleFor(x => x.Value).GreaterThanOrEqualTo(0);
    }
}
