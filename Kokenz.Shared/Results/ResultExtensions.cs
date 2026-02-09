using System.Diagnostics.CodeAnalysis;
using Kokenz.Shared.Services;

namespace Kokenz.Shared.Results;

public static class ResultExtensions
{
    public static string ToUserMessage(this ResultProblem? problem, string fallback)
    {
        if (problem is null)
        {
            return fallback;
        }

        // Prefer field-level validation errors when present (they're the most actionable).
        if (problem.Errors is { Count: > 0 })
        {
            foreach (var (_, messages) in problem.Errors)
            {
                if (messages is null)
                {
                    continue;
                }

                foreach (var message in messages)
                {
                    if (!string.IsNullOrWhiteSpace(message))
                    {
                        return message.Trim();
                    }
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(problem.Detail))
        {
            return problem.Detail.Trim();
        }

        return string.IsNullOrWhiteSpace(problem.Title) ? fallback : problem.Title.Trim();
    }

    public static bool TryGetValue<T>(this Result<T> result, [NotNullWhen(true)] out T? value)
    {
        if (result.IsSuccess && result.Value is { } ok)
        {
            value = ok;
            return true;
        }

        value = default;
        return false;
    }

    public static bool TryGetValueOrError<T>(
        this Result<T> result,
        string fallbackErrorMessage,
        [NotNullWhen(true)] out T? value,
        [NotNullWhen(false)] out string? errorMessage)
    {
        if (result.TryGetValue(out value))
        {
            errorMessage = null;
            return true;
        }

        errorMessage = result.Problem.ToUserMessage(fallbackErrorMessage);
        value = default;
        return false;
    }

    public static bool TryGetValueOrNotify<T>(
        this Result<T> result,
        INotificationService notifications,
        string fallbackErrorMessage,
        [NotNullWhen(true)] out T? value,
        [NotNullWhen(false)] out string? errorMessage)
    {
        if (result.TryGetValueOrError(fallbackErrorMessage, out value, out errorMessage))
        {
            return true;
        }

        notifications.ShowError(errorMessage);
        return false;
    }
}
