using FluentValidation;
using MiniERP.Application.DTOs.StockMovement;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Validators;

public class CreateStockMovementDtoValidator : AbstractValidator<CreateStockMovementDto>
{
    public CreateStockMovementDtoValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TaxRate).InclusiveBetween(0, 100);
        RuleFor(x => x.Description).MaximumLength(500);

        // Satış işleminde cari (müşteri) zorunlu.
        RuleFor(x => x.CustomerId)
            .NotNull()
            .When(x => x.Category == StockMovementCategory.Sales)
            .WithMessage("Satış işlemi için cari (müşteri) seçilmelidir.");

        // Depo sayım/düzeltmede fiziksel yön (giriş/çıkış) geçerli olmalı.
        RuleFor(x => x.Type)
            .IsInEnum()
            .When(x => x.Category == StockMovementCategory.Adjustment)
            .WithMessage("Sayım/düzeltme için giriş veya çıkış yönü belirtilmelidir.");
    }
}
