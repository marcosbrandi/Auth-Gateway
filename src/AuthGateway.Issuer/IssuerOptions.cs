namespace AuthGateway.Issuer;

public sealed class IssuerOptions
{
    public string? Uri { get; set; }
    public string? SigningCertificatePath { get; set; }
    public string? SigningCertificatePassword { get; set; }
    public string? EncryptionCertificatePath { get; set; }
    public string? EncryptionCertificatePassword { get; set; }

    // Development-only sign-in account. The password comes from local
    // configuration (user secrets / environment), never from the repository.
    // Outside Development its presence is a configuration error: the issuer
    // refuses to start instead of silently ignoring a development credential.
    public string? DevelopmentAccountUsername { get; set; }
    public string? DevelopmentAccountPassword { get; set; }

    // Development-only confidential client seed, so the full code flow can be
    // exercised before the credentialing UI exists. Same fail-closed rule.
    public DevelopmentClientOptions? DevelopmentClient { get; set; }

    public bool DevelopmentAccountConfigured =>
        !string.IsNullOrWhiteSpace(DevelopmentAccountPassword);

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
            if (DevelopmentAccountConfigured || DevelopmentClient is not null)
            {
                throw new InvalidOperationException(
                    "Development account/client configuration is not allowed outside Development.");
            }
        }
        DevelopmentClient?.Validate();
        return parsed;
    }
}

public sealed class DevelopmentClientOptions
{
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string? DisplayName { get; set; }
    public string? RedirectUri { get; set; }
    public string? PostLogoutRedirectUri { get; set; }
    public bool OfflineAccessCredentialed { get; set; }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ClientId) ||
            string.IsNullOrWhiteSpace(ClientSecret) ||
            string.IsNullOrWhiteSpace(RedirectUri) ||
            !System.Uri.TryCreate(RedirectUri, UriKind.Absolute, out _) ||
            (!string.IsNullOrWhiteSpace(PostLogoutRedirectUri) &&
             !System.Uri.TryCreate(PostLogoutRedirectUri, UriKind.Absolute, out _)))
        {
            throw new InvalidOperationException(
                "Issuer:DevelopmentClient requires ClientId, ClientSecret and an absolute RedirectUri.");
        }
    }
}
