namespace Kokenz.Web.Shared.Auth.Profiles;

public class ConfirmParentPinReset
{
    public record Request(string Email, string Token, string NewPin);

    public record Response(Guid ProfileId);
}
