namespace Kokenz.Web.Shared.Auth.Profiles;

public class SelectProfileToken
{
    public record Request(Guid ProfileId, string? Pin);

    public record Response(string AccessToken, int ExpiresIn, string TokenType, Guid ProfileId, string ProfileType);
}
