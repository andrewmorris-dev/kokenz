using Kokenz.Web.Platform.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace Kokenz.Web.Platform.Core.Endpoints;

/// <summary>
/// Shared helpers for building consistent HTTP problem responses across modules.
/// </summary>
public static class ApiProblemDetails
{
    /// <summary>
    /// Creates a 404 <see cref="ProblemDetails"/> payload with standard metadata and resource identifiers.
    /// </summary>
    /// <param name="resource">Logical name of the missing resource (for example, "Product").</param>
    /// <param name="identifier">Identifier value supplied by the caller.</param>
    /// <param name="detail">Human-readable explanation for logging or the client.</param>
    public static ProblemDetails NotFound(
        string resource,
        string identifier,
        string detail,
        string? baseUrl = null) =>
        new()
        {
            Title = "Resource not found.",
            Detail = detail,
            Type = BuildType(baseUrl, "/problems/not-found"),
            Status = StatusCodes.Status404NotFound,
            Extensions =
            {
                ["resource"] = resource,
                ["identifier"] = identifier
            }
        };

    /// <summary>
    /// Creates a 409 <see cref="ProblemDetails"/> payload used when a request cannot be completed due to a resource conflict.
    /// </summary>
    /// <param name="detail">Human-readable explanation of the conflict.</param>
    /// <param name="resource">Logical name of the resource involved, when known.</param>
    /// <param name="identifier">Identifier value supplied by the caller, when known.</param>
    public static ProblemDetails Conflict(
        string detail,
        string? resource = null,
        string? identifier = null,
        string? baseUrl = null)
    {
        var problem = new ProblemDetails
        {
            Title = "Request conflict.",
            Detail = detail,
            Type = BuildType(baseUrl, "/problems/conflict"),
            Status = StatusCodes.Status409Conflict
        };

        if (!string.IsNullOrWhiteSpace(resource))
        {
            problem.Extensions["resource"] = resource;
        }

        if (!string.IsNullOrWhiteSpace(identifier))
        {
            problem.Extensions["identifier"] = identifier;
        }

        return problem;
    }

    public static ProblemDetails NotFound(
        string resource,
        string identifier,
        string detail,
        IBaseUrlResolver? baseUrlResolver) =>
        NotFound(resource, identifier, detail, baseUrlResolver?.ResolveBaseUrl());

    public static ProblemDetails Conflict(
        string detail,
        string? resource,
        string? identifier,
        IBaseUrlResolver? baseUrlResolver) =>
        Conflict(detail, resource, identifier, baseUrlResolver?.ResolveBaseUrl());

    private static string BuildType(string? baseUrl, string path)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return path;
        }

        return $"{baseUrl.TrimEnd('/')}{path}";
    }
}
