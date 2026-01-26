namespace Kokenz.Web.Shared.Auth.Profiles;

public class CreateChildProfile
{
    public record Request(string Name);

    public record Response(Guid ProfileId);
}
