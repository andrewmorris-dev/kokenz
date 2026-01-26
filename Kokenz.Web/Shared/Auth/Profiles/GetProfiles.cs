namespace Kokenz.Web.Shared.Auth.Profiles;

public class GetProfiles
{
    public record Response(IReadOnlyCollection<ProfileSummary> Profiles, Guid? ActiveProfileId);

    public record ProfileSummary(
        Guid Id,
        string Name,
        string Type,
        bool IsActive,
        bool RequiresPin,
        bool IsPinLocked);
}
