using FluentValidation;
using MiniERP.Application.DTOs.ProductionOrder;

namespace MiniERP.Application.Validators;

public class CreateProductionOrderDtoValidator : AbstractValidator<CreateProductionOrderDto>
{
    public CreateProductionOrderDtoValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public class CompleteProductionOperationDtoValidator : AbstractValidator<CompleteProductionOperationDto>
{
    public CompleteProductionOperationDtoValidator()
    {
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
