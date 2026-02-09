using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace Kokenz.Web.Modules.Auth.Services;

/// <summary>
/// Creates and hashes device session tokens used for profile selection.
/// </summary>
internal static class DeviceSessionTokens
{
    private const int TokenBytes = 32;

    /// <summary>
    /// Creates a new random token suitable for client storage (base64url).
    /// </summary>
    public static string CreateToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(TokenBytes);
        return WebEncoders.Base64UrlEncode(bytes);
    }

    /// <summary>
    /// Hashes a token for storage/lookup without persisting the raw token.
    /// </summary>
    public static string HashToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return string.Empty;
        }

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
