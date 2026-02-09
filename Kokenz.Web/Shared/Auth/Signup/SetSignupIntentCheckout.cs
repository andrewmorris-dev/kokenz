namespace Kokenz.Web.Shared.Auth.Signup;

/// <summary>
/// Defines the shared request/response contract for recording checkout information against a signup intent.
/// </summary>
public class SetSignupIntentCheckout
{
    /// <summary>
    /// Request to update a signup intent with checkout session details.
    /// </summary>
    /// <param name="IntentId">Optional intent id to update directly.</param>
    /// <param name="Email">Optional email to locate the most recent intent when intent id is not supplied.</param>
    /// <param name="CheckoutSessionId">Optional checkout session identifier.</param>
    /// <param name="CheckoutUrl">Optional checkout URL for redirecting the user.</param>
    public sealed record Request(
        Guid? IntentId,
        string? Email,
        string? CheckoutSessionId,
        string? CheckoutUrl);

    /// <summary>
    /// Result of an update attempt.
    /// </summary>
    /// <param name="IntentId">The updated intent id when found.</param>
    /// <param name="Updated"><c>true</c> when an intent was found and updated; otherwise <c>false</c>.</param>
    public sealed record Response(Guid? IntentId, bool Updated);
}
