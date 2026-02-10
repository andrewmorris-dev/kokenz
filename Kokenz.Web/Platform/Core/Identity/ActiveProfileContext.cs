namespace Kokenz.Web.Platform.Core.Identity;

public sealed record ActiveProfileContext(
    Guid HouseholdId,
    Guid ProfileId,
    bool IsParent,
    bool RequiresPin,
    DateTimeOffset? ParentVerifiedUntilUtc);

public interface IActiveProfileContextResolver
{
    Task<ActiveProfileContext?> ResolveAsync(
        Guid userId,
        string deviceSessionToken,
        CancellationToken cancellationToken = default);
}
