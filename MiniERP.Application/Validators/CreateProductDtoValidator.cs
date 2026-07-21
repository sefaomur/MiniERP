using FluentValidation;
using MiniERP.Application.DTOs.Product;

namespace MiniERP.Application.Validators;

public class CreateProductDtoValidator : AbstractValidator<CreateProductDto>
{
    public CreateProductDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Ürün adı boş olamaz.")
            .MaximumLength(200).WithMessage("Ürün adı en fazla 200 karakter olabilir.");

        RuleFor(x => x.Sku)
            .NotEmpty().WithMessage("SKU (Stok Kodu) boş olamaz.");

        RuleFor(x => x.Price)
            .GreaterThanOrEqualTo(0).WithMessage("Ürün fiyatı negatif olamaz.");

        RuleFor(x => x.CriticalStockLevel)
            .GreaterThanOrEqualTo(0).WithMessage("Kritik stok seviyesi negatif olamaz.");

        RuleFor(x => x.ProductType).IsInEnum();
    }
}