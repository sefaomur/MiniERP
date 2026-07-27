using FluentValidation;
using MiniERP.Application.DTOs.TradeDocument;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Validators;

public class CreateTradeDocumentLineDtoValidator : AbstractValidator<CreateTradeDocumentLineDto>
{
    public CreateTradeDocumentLineDtoValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
        RuleForEach(x => x.Taxes).SetValidator(new SelectedTaxDtoValidator());
    }
}

public class CreatePurchaseDocumentDtoValidator : AbstractValidator<CreatePurchaseDocumentDto>
{
    public CreatePurchaseDocumentDtoValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.DocumentKind).IsInEnum();
        RuleFor(x => x.ExternalDocumentNumber)
            .NotEmpty()
            .WithMessage(x => x.DocumentKind == DocumentKind.Waybill
                ? "Satın alma irsaliyesi için tedarikçi irsaliye numarası zorunludur."
                : "Satın alma faturası için tedarikçi fatura numarası zorunludur.")
            .MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Lines).NotEmpty().WithMessage("Belge en az bir ürün satırı içermelidir.");
        RuleForEach(x => x.Lines).SetValidator(new CreateTradeDocumentLineDtoValidator());
    }
}

public class CreateSalesDocumentDtoValidator : AbstractValidator<CreateSalesDocumentDto>
{
    public CreateSalesDocumentDtoValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.DocumentKind).IsInEnum();
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Lines).NotEmpty().WithMessage("Belge en az bir ürün satırı içermelidir.");
        RuleForEach(x => x.Lines).SetValidator(new CreateTradeDocumentLineDtoValidator());
    }
}
