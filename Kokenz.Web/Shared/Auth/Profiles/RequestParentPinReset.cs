namespace Kokenz.Web.Shared.Auth.Profiles;

/// <summary>
/// Defines the shared request/response contract for initiating a parent PIN reset flow.
/// </summary>
public class RequestParentPinReset
{
    /// <summary>
    /// Request to initiate a parent PIN reset.
    /// </summary>
    /// <param name="Email">The email address associated with the account that owns the parent profile.</param>
    public record Request(string Email);

    /// <summary>
    /// Indicates the reset request was accepted.
    /// </summary>
    /// <remarks>
    /// The server may return success even when no matching account exists to prevent account enumeration.
    /// </remarks>
    public record Response
    {
        public static readonly Response Instance = new();
    }
}
