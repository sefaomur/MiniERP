using FluentValidation;
using FluentValidation.Results;

namespace MiniERP.API.Extensions;

public static class ValidationExtensions
{
    public static async Task ValidateAndThrowAsync<T>(this IValidator<T> validator, T instance)
    {
        var result = await validator.ValidateAsync(instance);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);
    }
}
