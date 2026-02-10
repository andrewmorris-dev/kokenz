namespace Kokenz.Web.Shared.Auth.Users;

/// <summary>
/// Defines the shared request/response contract for requesting a password reset link by email.
/// </summary>
public class RequestPasswordResetLink
{
    /// <summary>
    /// Request to generate a password reset link.
    /// </summary>
    /// <param name="Email">The account email address.</param>
    /// <param name="BaseUrl">The base URL used to construct the reset callback URL.</param>
    public sealed record Request(string Email, string BaseUrl);

    /// <summary>
    /// Indicates the request was accepted.
    /// </summary>
    /// <remarks>
    /// The server may return success even when no matching account exists to prevent account enumeration.
    /// </remarks>
    public sealed record Response
    {
        public static readonly Response Instance = new();
    }
}
