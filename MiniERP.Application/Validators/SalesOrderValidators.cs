using FluentValidation;
using MiniERP.Application.DTOs.SalesOrder;

namespace MiniERP.Application.Validators;

public class CreateSalesOrderDtoValidator : AbstractValidator<CreateSalesOrderDto>
{
    public CreateSalesOrderDtoValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty().WithMessage("Sipariş en az bir satır içermelidir.");
        RuleForEach(x => x.Lines).SetValidator(new UpsertSalesOrderLineDtoValidator());
    }
}

public class UpdateSalesOrderDtoValidator : AbstractValidator<UpdateSalesOrderDto>
{
    public UpdateSalesOrderDtoValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.OrderDate).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty().WithMessage("Sipariş en az bir satır içermelidir.");
        RuleForEach(x => x.Lines).SetValidator(new UpsertSalesOrderLineDtoValidator());
    }
}

public class UpsertSalesOrderLineDtoValidator : AbstractValidator<UpsertSalesOrderLineDto>
{
    public UpsertSalesOrderLineDtoValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
    }
}
