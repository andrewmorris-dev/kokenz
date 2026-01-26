namespace Kokenz.Shared.Results;

public sealed record ResultProblem(
    string Title,
    string? Detail,
    int StatusCode,
    string? Code = null,
    IReadOnlyDictionary<string, string[]>? Errors = null,
    string? TraceId = null);

public sealed record Result<T>(T? Value, ResultProblem? Problem)
{
    public bool IsSuccess => Problem is null;

    public int? StatusCode => Problem?.StatusCode;

    public static Result<T> Success(T value) => new(value, null);

    public static Result<T> Failure(ResultProblem problem) => new(default, problem);
}
