using FluentValidation;
using MiniERP.Application.DTOs.Bom;

namespace MiniERP.Application.Validators;

public class UpsertBomDtoValidator : AbstractValidator<UpsertBomDto>
{
    public UpsertBomDtoValidator()
    {
        RuleFor(x => x.Lines).NotEmpty().WithMessage("Reçete en az bir bileşen içermelidir.");
        RuleForEach(x => x.Lines).SetValidator(new UpsertBomLineDtoValidator());
        RuleForEach(x => x.Operations).SetValidator(new UpsertBomOperationDtoValidator());
    }
}

public class UpsertBomLineDtoValidator : AbstractValidator<UpsertBomLineDto>
{
    public UpsertBomLineDtoValidator()
    {
        RuleFor(x => x.ComponentProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0).WithMessage("Miktar 0'dan büyük olmalıdır.");
    }
}

public class UpsertBomOperationDtoValidator : AbstractValidator<UpsertBomOperationDto>
{
    public UpsertBomOperationDtoValidator()
    {
        RuleFor(x => x.OperationId).NotEmpty();
        RuleFor(x => x.Sequence).GreaterThan(0).WithMessage("Sıra 0'dan büyük olmalıdır.");
        RuleFor(x => x.DurationMinutes).GreaterThan(0).WithMessage("Süre (dakika) 0'dan büyük olmalıdır.");
    }
}
