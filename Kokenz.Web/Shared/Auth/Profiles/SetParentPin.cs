namespace Kokenz.Web.Shared.Auth.Profiles;

public class SetParentPin
{
    public record Request(string NewPin, string? CurrentPin);

    public record Response(Guid ProfileId);
}
