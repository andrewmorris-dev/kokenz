using System.Security.Cryptography.X509Certificates;
using Kokenz.Web.Modules.Auth.Options;

namespace Kokenz.Web.Modules.Auth.Services;

/// <summary>
/// Loads X.509 certificates from Auth module configuration.
/// </summary>
/// <remarks>
/// Certificates are stored as base64-encoded PKCS#12 (PFX) blobs in configuration and loaded using an ephemeral key
/// set to avoid persisting private keys to disk.
/// </remarks>
public static class AuthCertificateLoader
{
    /// <summary>
    /// Loads the data protection certificate when configured; otherwise returns <c>null</c>.
    /// </summary>
    public static X509Certificate2? LoadOptional(AuthOptions.DataProtectionOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.CertificateBase64))
        {
            if (!string.IsNullOrWhiteSpace(options.CertificatePassword))
            {
                throw new InvalidOperationException("Auth:DataProtection:CertificateBase64 is required.");
            }

            return null;
        }

        return LoadOrThrow(options);
    }

    /// <summary>
    /// Loads the data protection certificate and throws when required configuration is missing or invalid.
    /// </summary>
    public static X509Certificate2 LoadOrThrow(AuthOptions.DataProtectionOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.CertificateBase64))
        {
            throw new InvalidOperationException("Auth:DataProtection:CertificateBase64 is required.");
        }

        if (options.CertificatePassword is null)
        {
            throw new InvalidOperationException("Auth:DataProtection:CertificatePassword is required.");
        }

        try
        {
            var raw = Convert.FromBase64String(options.CertificateBase64);
            return X509CertificateLoader.LoadPkcs12(raw, options.CertificatePassword, X509KeyStorageFlags.EphemeralKeySet);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to load the data protection certificate from Auth:DataProtection.", ex);
        }
    }

    /// <summary>
    /// Loads the signing certificate when configured; otherwise returns the provided fallback certificate.
    /// </summary>
    public static X509Certificate2 LoadSigningOrFallback(
        AuthOptions.SigningCredentialOptions options,
        X509Certificate2 fallback)
    {
        if (string.IsNullOrWhiteSpace(options.CertificateBase64))
        {
            return fallback;
        }

        if (options.CertificatePassword is null)
        {
            throw new InvalidOperationException("Auth:Signing:CertificatePassword is required when a signing certificate is provided.");
        }

        try
        {
            var raw = Convert.FromBase64String(options.CertificateBase64);
            return X509CertificateLoader.LoadPkcs12(raw, options.CertificatePassword, X509KeyStorageFlags.EphemeralKeySet);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Failed to load the signing certificate from Auth:Signing.", ex);
        }
    }
}
