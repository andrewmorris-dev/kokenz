namespace Kokenz.Web.Platform.Core.Endpoints;

/// <summary>
/// Transport-agnostic problem metadata that can be rendered as RFC7807 ProblemDetails
/// for module APIs and mapped to gateway result envelopes.
/// </summary>
public sealed record ProblemDescriptor(
    int StatusCode,
    string Title,
    string? Detail = null,
    string? Code = null,
    IReadOnlyDictionary<string, string[]>? Errors = null,
    IReadOnlyDictionary<string, object?>? Extensions = null);

