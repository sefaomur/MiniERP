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
        RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ScrapQuantity).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ReworkQuantity).GreaterThanOrEqualTo(0);
        RuleFor(x => x)
            .Must(x => x.Quantity > 0 || x.ScrapQuantity > 0 || x.ReworkQuantity > 0)
            .WithMessage("İyi ürün, fire veya yeniden iş miktarından en az biri 0'dan büyük olmalıdır.");
        RuleFor(x => x.ScrapReason).MaximumLength(200);
        RuleFor(x => x.ReworkReason).MaximumLength(200);
        RuleFor(x => x.ScrapReason)
            .NotEmpty()
            .When(x => x.ScrapQuantity > 0)
            .WithMessage("Fire bildirirken gerekçe zorunludur.");
        RuleFor(x => x.ReworkReason)
            .NotEmpty()
            .When(x => x.ReworkQuantity > 0)
            .WithMessage("Yeniden iş bildirirken gerekçe zorunludur.");
    }
}

public class ScrapProductionOperationDtoValidator : AbstractValidator<ScrapProductionOperationDto>
{
    public ScrapProductionOperationDtoValidator()
    {
        RuleFor(x => x.ScrapQuantity).GreaterThan(0);
        RuleFor(x => x.ScrapReason).NotEmpty().MaximumLength(200);
    }
}

public class ReworkProductionOperationDtoValidator : AbstractValidator<ReworkProductionOperationDto>
{
    public ReworkProductionOperationDtoValidator()
    {
        RuleFor(x => x.ReworkQuantity).GreaterThan(0);
        RuleFor(x => x.ReworkReason).NotEmpty().MaximumLength(200);
    }
}
