namespace Kokenz.Web.Shared.Auth.Users;

public class RequestEmailChangeConfirmation
{
    public sealed record Request(string NewEmail, string BaseUrl);

    public sealed record Response;
}
