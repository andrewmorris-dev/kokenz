namespace Kokenz.Web.Shared.Billing.Checkout;

/// <summary>
/// Defines the shared request/response contract for creating a billing checkout session.
/// </summary>
public class CreateCheckoutSession
{
    /// <summary>
    /// Request to create a checkout session for a given plan price.
    /// </summary>
    /// <param name="UserId">The user id initiating checkout.</param>
    /// <param name="PlanPriceId">The plan price id to purchase.</param>
    /// <param name="SuccessUrl">The URL to redirect to after successful checkout.</param>
    /// <param name="CancelUrl">The URL to redirect to when checkout is canceled.</param>
    /// <param name="SignupIntentId">Optional signup intent id to correlate checkout with a signup flow.</param>
    /// <param name="CustomerEmail">Optional email address used to create a provider customer when one does not exist.</param>
    public sealed record Request(
        Guid UserId,
        Guid PlanPriceId,
        string SuccessUrl,
        string CancelUrl,
        Guid? SignupIntentId,
        string? CustomerEmail);

    /// <summary>
    /// Result of a successful checkout session creation.
    /// </summary>
    /// <param name="Url">The provider checkout URL to redirect the user to.</param>
    /// <param name="SessionId">The provider checkout session id.</param>
    /// <param name="CustomerId">The provider customer id when available.</param>
    public sealed record Response(string Url, string SessionId, string? CustomerId);
}
