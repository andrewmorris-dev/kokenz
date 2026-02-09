namespace Kokenz.Web.Shared.Auth.Signup;

/// <summary>
/// Represents the access status for an account based on billing/entitlement state.
/// </summary>
public enum AccountAccessStatus
{
    /// <summary>
    /// Access has not yet been granted or determined.
    /// </summary>
    Pending = 0,
    /// <summary>
    /// Access is active.
    /// </summary>
    Active = 1,
    /// <summary>
    /// Access is suspended (for example due to entitlement expiration or revocation).
    /// </summary>
    Suspended = 2
}
