using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Kokenz.Test.Helpers;

internal static class TestAuthCertificate
{
    public static (string Base64, string Password) Create()
    {
        var password = Guid.NewGuid().ToString("N");
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=Kokenz Test",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        var certificate = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddDays(30));

        var bytes = certificate.Export(X509ContentType.Pfx, password);
        return (Convert.ToBase64String(bytes), password);
    }
}
