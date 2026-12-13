namespace AuthGateway.Issuer;

public sealed class IssuerOptions
{
    public string? Uri { get; set; }
    public string? SigningCertificatePath { get; set; }
    public string? SigningCertificatePassword { get; set; }
    public string? EncryptionCertificatePath { get; set; }
    public string? EncryptionCertificatePassword { get; set; }

    public Uri Validate(bool isDevelopment, string? connectionString)
    {
        var issuer = string.IsNullOrWhiteSpace(Uri)
            ? (isDevelopment ? "http://localhost:7001/" : null)
            : Uri;
        if (issuer is null || !System.Uri.TryCreate(issuer, UriKind.Absolute, out var parsed))
        {
            throw new InvalidOperationException("Issuer:Uri must be an absolute URI.");
        }
        if (!isDevelopment)
        {
            if (parsed.Scheme != System.Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException("Issuer:Uri must use HTTPS outside Development.");
            }
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("A database connection string is required outside Development.");
            }
            if (string.IsNullOrWhiteSpace(SigningCertificatePath) || string.IsNullOrWhiteSpace(EncryptionCertificatePath))
            {
                throw new InvalidOperationException("Signing and encryption certificates are required outside Development.");
            }
        }
        return parsed;
    }
}
