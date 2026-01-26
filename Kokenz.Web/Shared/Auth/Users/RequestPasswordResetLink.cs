namespace Kokenz.Web.Shared.Auth.Users;

public class RequestPasswordResetLink
{
    public sealed record Request(string Email, string BaseUrl);

    public sealed record Response;
}
