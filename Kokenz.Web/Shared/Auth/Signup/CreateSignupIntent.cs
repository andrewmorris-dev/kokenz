namespace Kokenz.Web.Shared.Auth.Signup;

public class CreateSignupIntent
{
    public sealed record Request(
        Guid? UserId,
        string Email,
        string Provider,
        string? PlanKey,
        string? PlanInterval,
        Guid? PlanPriceId,
        string? UtmSource,
        string? UtmMedium,
        string? UtmCampaign,
        string? UtmTerm,
        string? UtmContent,
        string? Referrer,
        string? UserAgent,
        string? IpAddress);

    public sealed record Response(Guid SignupIntentId);
}
