namespace Kokenz.Web.Shared.Auth.Signup;

public class GetSignupIntent
{
    public sealed record Request(Guid? IntentId, string? Email);

    public sealed record Response(
        Guid IntentId,
        Guid? UserId,
        string Email,
        string? PlanKey,
        string? PlanInterval,
        Guid? PlanPriceId,
        string Status);
}
