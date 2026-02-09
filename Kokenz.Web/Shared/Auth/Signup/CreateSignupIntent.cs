namespace Kokenz.Web.Shared.Auth.Signup;

/// <summary>
/// Defines the shared request/response contract for recording a signup intent.
/// </summary>
public class CreateSignupIntent
{
    /// <summary>
    /// Request to create a signup intent record.
    /// </summary>
    /// <param name="UserId">Optional user id when the user is already known/authenticated.</param>
    /// <param name="Email">The user's email address.</param>
    /// <param name="Provider">The signup provider identifier (for example, the checkout provider).</param>
    /// <param name="PlanKey">Optional plan key selected during signup.</param>
    /// <param name="PlanInterval">Optional billing interval for the selected plan.</param>
    /// <param name="PlanPriceId">Optional plan price id selected during signup.</param>
    /// <param name="UtmSource">Optional UTM source attribution.</param>
    /// <param name="UtmMedium">Optional UTM medium attribution.</param>
    /// <param name="UtmCampaign">Optional UTM campaign attribution.</param>
    /// <param name="UtmTerm">Optional UTM term attribution.</param>
    /// <param name="UtmContent">Optional UTM content attribution.</param>
    /// <param name="Referrer">Optional referring URL.</param>
    /// <param name="UserAgent">Optional user agent string.</param>
    /// <param name="IpAddress">Optional client IP address.</param>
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

    /// <summary>
    /// Result of a successful create operation.
    /// </summary>
    /// <param name="SignupIntentId">The id of the created signup intent.</param>
    public sealed record Response(Guid SignupIntentId);
}
