using System.Diagnostics;
using FluentValidation;
using Kokenz.Shared.Results;
using Kokenz.Web.Platform.Core.Domain.Exceptions;

namespace Kokenz.Web.Modules.Gateway.Services;

internal static class GatewayResultMapper
{
    public static Result<T> FromException<T>(Exception exception, string? fallbackTitle = null)
        => Result<T>.Failure(FromException(exception, fallbackTitle));

    public static ResultProblem FromException(Exception exception, string? fallbackTitle = null)
    {
        var traceId = Activity.Current?.Id;

        return exception switch
        {
            ValidationException validationException => BuildValidationProblem(validationException, traceId),
            ConcurrencyException concurrencyException => new ResultProblem(
                "Request conflict.",
                concurrencyException.Message,
                StatusCodes.Status409Conflict,
                Code: "conflict",
                TraceId: traceId),
            DomainException domainException => new ResultProblem(
                "Request conflict.",
                domainException.Message,
                StatusCodes.Status409Conflict,
                Code: "conflict",
                TraceId: traceId),
            ArgumentException argumentException => new ResultProblem(
                "Invalid request.",
                argumentException.Message,
                StatusCodes.Status400BadRequest,
                Code: "invalid_request",
                TraceId: traceId),
            _ => new ResultProblem(
                fallbackTitle ?? "Server error.",
                "An unexpected error occurred.",
                StatusCodes.Status500InternalServerError,
                Code: "server_error",
                TraceId: traceId)
        };
    }

    private static ResultProblem BuildValidationProblem(ValidationException exception, string? traceId)
    {
        var errors = exception.Errors
            .GroupBy(error => string.IsNullOrWhiteSpace(error.PropertyName) ? string.Empty : error.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.ErrorMessage ?? string.Empty).ToArray());

        return new ResultProblem(
            "Validation failed.",
            "Request did not satisfy validation rules.",
            StatusCodes.Status400BadRequest,
            Code: "validation_failed",
            Errors: errors,
            TraceId: traceId);
    }
}
