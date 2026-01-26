namespace Kokenz.Web.Shared.Auth.Profiles;

public class CreateParentProfile
{
    public record Request(string Name);

    public record Response(Guid ProfileId, bool Created);
}
