using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

internal static class PocIssuerCertificates
{
    public static string Ensure(string directory)
    {
        Directory.CreateDirectory(directory);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(
                directory,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        EnsureCertificate(
            Path.Combine(directory, "signing.pfx"),
            "CN=AuthGateway POC Issuer Signing",
            X509KeyUsageFlags.DigitalSignature);
        EnsureCertificate(
            Path.Combine(directory, "encryption.pfx"),
            "CN=AuthGateway POC Issuer Encryption",
            X509KeyUsageFlags.KeyEncipherment);

        return directory;
    }

    private static void EnsureCertificate(
        string path,
        string subject,
        X509KeyUsageFlags keyUsage)
    {
        if (File.Exists(path))
        {
            try
            {
                using var existing = X509CertificateLoader.LoadPkcs12FromFile(
                    path,
                    password: null,
                    keyStorageFlags: X509KeyStorageFlags.EphemeralKeySet);
                if (existing.HasPrivateKey && existing.NotAfter.ToUniversalTime() > DateTime.UtcNow.AddDays(30))
                {
                    return;
                }
            }
            catch (CryptographicException)
            {
                // Regenerate an invalid or unreadable disposable development certificate.
            }
        }

        using var algorithm = RSA.Create(2048);
        var request = new CertificateRequest(
            new X500DistinguishedName(subject),
            algorithm,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(
            new X509BasicConstraintsExtension(certificateAuthority: false, hasPathLengthConstraint: false, pathLengthConstraint: 0, critical: true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(keyUsage, critical: true));

        var now = DateTimeOffset.UtcNow;
        using var certificate = request.CreateSelfSigned(now.AddMinutes(-5), now.AddYears(2));
        var payload = certificate.Export(X509ContentType.Pfx);
        try
        {
            File.WriteAllBytes(path, payload);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(payload);
        }
    }
}
