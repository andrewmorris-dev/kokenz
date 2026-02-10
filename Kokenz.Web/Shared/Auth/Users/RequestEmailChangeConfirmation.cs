namespace Kokenz.Web.Shared.Auth.Users;

/// <summary>
/// Defines the shared request/response contract for requesting an email change confirmation link.
/// </summary>
public class RequestEmailChangeConfirmation
{
    /// <summary>
    /// Request to generate an email change confirmation link.
    /// </summary>
    /// <param name="NewEmail">The new email address to confirm.</param>
    /// <param name="BaseUrl">The base URL used to construct the confirmation callback URL.</param>
    public sealed record Request(string NewEmail, string BaseUrl);

    /// <summary>
    /// Indicates the request was accepted.
    /// </summary>
    public sealed record Response
    {
        public static readonly Response Instance = new();
    }
}
