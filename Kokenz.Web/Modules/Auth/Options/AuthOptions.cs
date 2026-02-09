namespace Kokenz.Web.Modules.Auth.Options;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public string ApiScope { get; set; } = "kokenz.api";
    public string? Authority { get; set; }
    public string? IssuerUri { get; set; }
    public string? LicenseKey { get; set; }

    public ClientOptions WebClient { get; set; } = new("kokenz-web");
    public ClientOptions AppClient { get; set; } = new("kokenz-app");
    public DataProtectionOptions DataProtection { get; set; } = new();
    public SigningCredentialOptions Signing { get; set; } = new();
    public ParentPinOptions ParentPin { get; set; } = new();
    public DeviceSessionOptions DeviceSession { get; set; } = new();

    public sealed class ClientOptions
    {
        public ClientOptions() : this(string.Empty)
        {
        }

        public ClientOptions(string clientId)
        {
            ClientId = clientId;
        }

        public string ClientId { get; set; }
        public string? ClientSecret { get; set; }
        public string[] RedirectUris { get; set; } = Array.Empty<string>();
        public string[] PostLogoutRedirectUris { get; set; } = Array.Empty<string>();
        public string[] AllowedCorsOrigins { get; set; } = Array.Empty<string>();
    }

    public sealed class DataProtectionOptions
    {
        public string? CertificateBase64 { get; set; }
        public string? CertificatePassword { get; set; }
    }

    public sealed class ParentPinOptions
    {
        public int MaxFailedAttempts { get; set; } = 5;
        public int LockoutMinutes { get; set; } = 10;
        public int[] AllowedLengths { get; set; } = [4, 6];
    }

    public sealed class DeviceSessionOptions
    {
        /// <summary>
        /// Cookie lifetime for web device sessions. Also used as the server-side inactivity TTL for device sessions
        /// in header-based transports (MAUI) so session tokens do not live forever.
        /// </summary>
        public int CookieDays { get; set; } = 90;
        public int ParentVerifiedIdleMinutes { get; set; } = 5;
    }

    public sealed class SigningCredentialOptions
    {
        public string? CertificateBase64 { get; set; }
        public string? CertificatePassword { get; set; }
    }
}
