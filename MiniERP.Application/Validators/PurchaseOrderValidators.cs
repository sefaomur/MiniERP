using FluentValidation;
using MiniERP.Application.DTOs.PurchaseOrder;

namespace MiniERP.Application.Validators;

public class CreatePurchaseOrderDtoValidator : AbstractValidator<CreatePurchaseOrderDto>
{
    public CreatePurchaseOrderDtoValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).SetValidator(new UpsertPurchaseOrderLineDtoValidator());
    }
}

public class UpdatePurchaseOrderDtoValidator : AbstractValidator<UpdatePurchaseOrderDto>
{
    public UpdatePurchaseOrderDtoValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.OrderDate).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).SetValidator(new UpsertPurchaseOrderLineDtoValidator());
    }
}

public class UpsertPurchaseOrderLineDtoValidator : AbstractValidator<UpsertPurchaseOrderLineDto>
{
    public UpsertPurchaseOrderLineDtoValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
    }
}

public class ReceivePurchaseOrderDtoValidator : AbstractValidator<ReceivePurchaseOrderDto>
{
    public ReceivePurchaseOrderDtoValidator()
    {
        RuleFor(x => x.ExternalDocumentNumber)
            .NotEmpty()
            .WithMessage("Mal kabul için tedarikçi irsaliye numarası zorunludur.")
            .MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleForEach(x => x.Lines!).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        }).When(x => x.Lines != null);
    }
}
