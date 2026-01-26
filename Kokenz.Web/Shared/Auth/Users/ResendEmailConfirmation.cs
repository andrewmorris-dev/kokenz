namespace Kokenz.Web.Shared.Auth.Users;

public class ResendEmailConfirmation
{
    public sealed record Request(string Email, string BaseUrl);

    public sealed record Response;
}
