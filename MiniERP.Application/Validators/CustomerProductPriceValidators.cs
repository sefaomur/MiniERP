using FluentValidation;
using MiniERP.Application.DTOs.CustomerProductPrice;

namespace MiniERP.Application.Validators;

public class CreateCustomerProductPriceDtoValidator : AbstractValidator<CreateCustomerProductPriceDto>
{
    public CreateCustomerProductPriceDtoValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.SpecialPrice).GreaterThanOrEqualTo(0);
    }
}

public class UpdateCustomerProductPriceDtoValidator : AbstractValidator<UpdateCustomerProductPriceDto>
{
    public UpdateCustomerProductPriceDtoValidator()
    {
        RuleFor(x => x.SpecialPrice).GreaterThanOrEqualTo(0);
    }
}
