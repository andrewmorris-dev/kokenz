using FluentValidation;
using Kokenz.Web.Platform.Core.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Kokenz.Web.Platform.Core.Endpoints;

public sealed class ApiExceptionHandlingMiddleware(RequestDelegate next, ILogger<ApiExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }

        try
        {
            await next(context);
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            if (logger.IsEnabled(LogLevel.Error))
            {
                logger.LogError(ex, "Unhandled API exception for {Method} {Path}.", context.Request.Method, context.Request.Path);
            }
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        return exception switch
        {
            ValidationException validationException => WriteValidationAsync(context, validationException),
            ConcurrencyException concurrencyException => WriteProblemAsync(context, StatusCodes.Status409Conflict, "Request conflict.", concurrencyException.Message),
            DomainException domainException => WriteProblemAsync(context, StatusCodes.Status409Conflict, "Request conflict.", domainException.Message),
            ArgumentException argumentException => WriteProblemAsync(context, StatusCodes.Status400BadRequest, "Invalid request.", argumentException.Message),
            _ => WriteProblemAsync(context, StatusCodes.Status500InternalServerError, "Server error.", "An unexpected error occurred.")
        };
    }

    private static Task WriteValidationAsync(HttpContext context, ValidationException exception)
    {
        var errors = exception.Errors
            .GroupBy(error => string.IsNullOrWhiteSpace(error.PropertyName) ? string.Empty : error.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.ErrorMessage ?? string.Empty).ToArray());

        return Results.ValidationProblem(
                errors,
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation failed.",
                detail: "Request did not satisfy validation rules.")
            .ExecuteAsync(context);
    }

    private static Task WriteProblemAsync(HttpContext context, int statusCode, string title, string detail)
        => Results.Problem(title: title, detail: detail, statusCode: statusCode).ExecuteAsync(context);
}
