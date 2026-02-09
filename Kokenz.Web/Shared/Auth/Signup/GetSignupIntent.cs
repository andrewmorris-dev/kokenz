namespace Kokenz.Web.Shared.Auth.Signup;

/// <summary>
/// Defines the shared request/response contract for retrieving the most recent matching signup intent.
/// </summary>
public class GetSignupIntent
{
    /// <summary>
    /// Request to retrieve a signup intent.
    /// </summary>
    /// <param name="IntentId">Optional intent id to look up directly.</param>
    /// <param name="Email">Optional email to search by when intent id is not supplied.</param>
    public sealed record Request(Guid? IntentId, string? Email);

    /// <summary>
    /// Signup intent details used to resume or introspect the signup flow.
    /// </summary>
    /// <param name="IntentId">The signup intent identifier.</param>
    /// <param name="UserId">The associated user id when known.</param>
    /// <param name="Email">The email captured for this intent.</param>
    /// <param name="PlanKey">The selected plan key, if any.</param>
    /// <param name="PlanInterval">The selected plan interval, if any.</param>
    /// <param name="PlanPriceId">The selected plan price id, if any.</param>
    /// <param name="Status">The intent status (for example <c>pending</c>, <c>checkoutstarted</c>, <c>completed</c>).</param>
    public sealed record Response(
        Guid IntentId,
        Guid? UserId,
        string Email,
        string? PlanKey,
        string? PlanInterval,
        Guid? PlanPriceId,
        string Status);
}
