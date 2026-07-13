using FluentValidation;
using MiniERP.Application.DTOs.ProductAttribute;

namespace MiniERP.Application.Validators;

public class CreateProductAttributeDtoValidator : AbstractValidator<CreateProductAttributeDto>
{
    public CreateProductAttributeDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}

public class UpdateProductAttributeDtoValidator : AbstractValidator<UpdateProductAttributeDto>
{
    public UpdateProductAttributeDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}
