namespace Kokenz.Shared.App.Profiles;

public sealed record CreateProfileResult(
    Guid ProfileId,
    bool Created,
    bool IsPending,
    string? Error)
{
    public bool Success => string.IsNullOrWhiteSpace(Error);
}

