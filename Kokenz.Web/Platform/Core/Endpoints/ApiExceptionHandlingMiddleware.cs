using FluentValidation;
using Kokenz.Web.Platform.Core.Domain.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Kokenz.Web.Platform.Core.Endpoints;

public sealed class ApiExceptionHandlingMiddleware(RequestDelegate next, ILogger<ApiExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        // Module APIs use RFC7807 ProblemDetails. Gateway APIs are a BFF and must not be forced into ProblemDetails.
        if (!context.Request.Path.StartsWithSegments("/api") ||
            context.Request.Path.StartsWithSegments("/api/gateway"))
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
            ApiProblemException apiProblemException => WriteProblemAsync(context, apiProblemException),
            _ when TryMapException(context, exception, out var mapped) => WriteProblemAsync(context, mapped),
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

    private static Task WriteProblemAsync(HttpContext context, ApiProblemException exception)
    {
        return WriteProblemAsync(
            context,
            new ProblemDescriptor(
                exception.StatusCode,
                exception.Title,
                Detail: exception.Message,
                Code: exception.Code,
                Errors: exception.Errors));
    }

    private static Task WriteProblemAsync(HttpContext context, ProblemDescriptor problem)
    {
        Dictionary<string, object?>? extensions = null;

        if (!string.IsNullOrWhiteSpace(problem.Code) || problem.Errors is not null || problem.Extensions is not null)
        {
            extensions = new Dictionary<string, object?>(capacity: 4);

            if (!string.IsNullOrWhiteSpace(problem.Code))
            {
                extensions["code"] = problem.Code;
            }

            if (problem.Errors is not null)
            {
                extensions["errors"] = problem.Errors;
            }

            if (problem.Extensions is not null)
            {
                foreach (var (key, value) in problem.Extensions)
                {
                    // Allow module conventions, but keep canonical keys stable.
                    if (!extensions.ContainsKey(key))
                    {
                        extensions[key] = value;
                    }
                }
            }
        }

        return Results.Problem(
                title: problem.Title,
                detail: problem.Detail,
                statusCode: problem.StatusCode,
                extensions: extensions)
            .ExecuteAsync(context);
    }

    private static bool TryMapException(HttpContext context, Exception exception, out ProblemDescriptor problem)
    {
        var mappers = context.RequestServices.GetServices<IExceptionProblemMapper>();
        foreach (var mapper in mappers)
        {
            if (mapper.TryMap(exception, out problem))
            {
                return true;
            }
        }

        problem = default!;
        return false;
    }
}
