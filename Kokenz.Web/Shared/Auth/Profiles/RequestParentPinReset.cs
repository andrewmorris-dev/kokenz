namespace Kokenz.Web.Shared.Auth.Profiles;

public class RequestParentPinReset
{
    public record Request(string Email);

    public record Response;
}
