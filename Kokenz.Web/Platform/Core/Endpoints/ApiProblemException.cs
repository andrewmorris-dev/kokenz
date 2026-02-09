namespace Kokenz.Web.Platform.Core.Endpoints;

/// <summary>
/// Exception type intended to be mapped to RFC7807 ProblemDetails for module HTTP APIs,
/// and to a <c>ResultProblem</c> envelope for gateway APIs.
/// </summary>
public sealed class ApiProblemException : Exception
{
    public ApiProblemException(
        int statusCode,
        string title,
        string? detail = null,
        string? code = null,
        IReadOnlyDictionary<string, string[]>? errors = null,
        Exception? innerException = null)
        : base(detail ?? title, innerException)
    {
        StatusCode = statusCode;
        Title = title;
        Code = code;
        Errors = errors;
    }

    public int StatusCode { get; }

    public string Title { get; }

    public string? Code { get; }

    public IReadOnlyDictionary<string, string[]>? Errors { get; }
}

