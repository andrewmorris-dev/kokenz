using System.Security.Cryptography.X509Certificates;
using Kokenz.Web.Modules.Auth.Options;

namespace Kokenz.Web.Modules.Auth.Services;

public static class AuthCertificateLoader
{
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
