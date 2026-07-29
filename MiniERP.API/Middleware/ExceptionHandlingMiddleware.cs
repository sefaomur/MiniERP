using System.Net;
using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Exceptions;

namespace MiniERP.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, errors) = exception switch
        {
            ValidationException validationEx => (
                HttpStatusCode.BadRequest,
                validationEx.Errors.FirstOrDefault()?.ErrorMessage ?? "Validation failed",
                validationEx.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }).Cast<object>().ToList()),
            NotFoundException notFound => (HttpStatusCode.NotFound, notFound.Message, null),
            BusinessRuleException business => (HttpStatusCode.BadRequest, business.Message, null),
            ConflictException conflict => (HttpStatusCode.Conflict, conflict.Message, null),
            UnauthorizedAppException unauthorized => (HttpStatusCode.Unauthorized, unauthorized.Message, null),
            DbUpdateConcurrencyException => (
                HttpStatusCode.Conflict,
                "Kayıt başka bir işlem tarafından güncellendi. Lütfen sayfayı yenileyip tekrar deneyin.",
                null),
            _ => (HttpStatusCode.InternalServerError, "Beklenmeyen bir hata oluştu.", null)
        };

        if (statusCode == HttpStatusCode.InternalServerError)
            _logger.LogError(exception, "Unhandled exception");

        context.Response.ContentType = "application/problem+json";
        context.Response.StatusCode = (int)statusCode;

        var problem = new
        {
            type = $"https://httpstatuses.com/{(int)statusCode}",
            title,
            status = (int)statusCode,
            errors
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
    }
}
