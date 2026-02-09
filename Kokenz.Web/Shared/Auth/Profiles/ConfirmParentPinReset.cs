namespace Kokenz.Web.Shared.Auth.Profiles;

/// <summary>
/// Defines the shared request/response contract for confirming a parent PIN reset and setting a new PIN.
/// </summary>
public class ConfirmParentPinReset
{
    /// <summary>
    /// Request to confirm a parent PIN reset.
    /// </summary>
    /// <param name="Email">The email address for the account that owns the parent profile.</param>
    /// <param name="Token">The reset token previously issued for the parent PIN reset flow.</param>
    /// <param name="NewPin">The new PIN to set.</param>
    public record Request(string Email, string Token, string NewPin);

    /// <summary>
    /// Result of a successful confirmation.
    /// </summary>
    /// <param name="ProfileId">The parent profile id whose PIN was reset.</param>
    public record Response(Guid ProfileId);
}
