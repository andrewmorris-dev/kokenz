namespace Kokenz.Web.Shared.Auth.Signup;

/// <summary>
/// Defines the shared request/response contract for setting account access status.
/// </summary>
public class SetAccountAccess
{
    /// <summary>
    /// Request to set or update access for a user account.
    /// </summary>
    /// <param name="UserId">The user id to update.</param>
    /// <param name="Status">The target access status.</param>
    /// <param name="Reason">Optional reason code for auditing/tracing.</param>
    /// <param name="CheckoutSessionId">Optional checkout session id associated with this status change.</param>
    public sealed record Request(
        Guid UserId,
        AccountAccessStatus Status,
        string? Reason,
        string? CheckoutSessionId);

    /// <summary>
    /// Result of a successful update.
    /// </summary>
    /// <param name="AccountAccessId">The account access record id.</param>
    /// <param name="Status">The resulting access status.</param>
    public sealed record Response(Guid AccountAccessId, AccountAccessStatus Status);
}
