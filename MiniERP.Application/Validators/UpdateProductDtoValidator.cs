using FluentValidation;
using MiniERP.Application.DTOs.Product;

namespace MiniERP.Application.Validators;

public class UpdateProductDtoValidator : AbstractValidator<UpdateProductDto>
{
    public UpdateProductDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Sku).NotEmpty();
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CriticalStockLevel).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ProductType).IsInEnum();
    }
}
