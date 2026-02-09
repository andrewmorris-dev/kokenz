using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Auth.Profiles;

public class GetProfiles
{
    public sealed record Request : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue = [];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public record Response(IReadOnlyCollection<ProfileSummary> Profiles, Guid? ActiveProfileId);

    public record ProfileSummary(
        Guid Id,
        string Name,
        string Type,
        bool IsActive,
        bool RequiresPin,
        bool IsPinLocked);
}
