namespace Kokenz.Web.Modules.Auth.Domain.Model;

/// <summary>
/// Represents the lifecycle stage of a signup intent.
/// </summary>
public enum SignupIntentStatus
{
    /// <summary>
    /// Intent has been created but checkout has not started yet.
    /// </summary>
    Pending = 0,
    /// <summary>
    /// Checkout has been initiated and a session id/url may be present.
    /// </summary>
    CheckoutStarted = 1,
    /// <summary>
    /// Signup flow has completed successfully.
    /// </summary>
    Completed = 2,
    /// <summary>
    /// Signup flow was abandoned.
    /// </summary>
    Abandoned = 3
}
