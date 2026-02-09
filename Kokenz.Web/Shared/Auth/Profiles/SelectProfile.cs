namespace Kokenz.Web.Shared.Auth.Profiles;

public class SelectProfile
{
    public record Request(Guid ProfileId, string? Pin);

    public record Response(
        Guid ProfileId,
        string ProfileType,
        string DeviceSessionToken,
        DateTimeOffset? ParentVerifiedUntilUtc);
}
