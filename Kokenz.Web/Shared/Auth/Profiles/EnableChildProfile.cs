namespace Kokenz.Web.Shared.Auth.Profiles;

public class EnableChildProfile
{
    public record Request(Guid ProfileId);

    public record Response(Guid ProfileId, bool IsActive);
}
