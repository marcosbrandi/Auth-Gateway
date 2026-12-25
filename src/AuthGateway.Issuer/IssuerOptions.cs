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

    // Upstream provider instances configured as data until the
    // administration UI lands (item 7). Secrets come from local
    // configuration / environment and are stored only encrypted.
    public List<ProviderInstanceOptions> Providers { get; set; } = [];

    public TokenEntryAssociationCleanupOptions TokenEntryCleanup { get; set; } = new();

    // Persistent Data Protection key ring directory. Provider secrets, the
    // provider-flow cookie and the central session cookie are protected
    // with these keys: an ephemeral ring would make stored provider
    // secrets unreadable after a restart and break callbacks landing on
    // another replica. Required outside Development (fail-closed).
    public string? DataProtectionKeyRingPath { get; set; }

    // First-administrator bootstrap (item 8F): a one-time secret generated
    // at installation and supplied out of band through configuration. It
    // expires and dies forever once consumed; email is never proof.
    public string? BootstrapSecret { get; set; }
    public DateTimeOffset? BootstrapSecretExpiresAt { get; set; }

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
            if (string.IsNullOrWhiteSpace(DataProtectionKeyRingPath))
            {
                throw new InvalidOperationException(
                    "Issuer:DataProtectionKeyRingPath is required outside Development.");
            }
            if (DevelopmentAccountConfigured || DevelopmentClient is not null)
            {
                throw new InvalidOperationException(
                    "Development account/client configuration is not allowed outside Development.");
            }
        }
        if (!string.IsNullOrWhiteSpace(BootstrapSecret) &&
            BootstrapSecretExpiresAt is null)
        {
            throw new InvalidOperationException(
                "Issuer:BootstrapSecretExpiresAt is required with Issuer:BootstrapSecret.");
        }
        DevelopmentClient?.Validate();
        var duplicateKey = Providers
            .GroupBy(p => p.Key, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicateKey is not null)
        {
            throw new InvalidOperationException(
                $"Issuer:Providers contains the duplicate key '{duplicateKey.Key}'.");
        }
        foreach (var provider in Providers)
        {
            provider.Validate(isDevelopment);
        }
        TokenEntryCleanup.Validate();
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

public sealed class ProviderInstanceOptions
{
    public string? Key { get; set; }
    public string? DisplayName { get; set; }
    public string? Issuer { get; set; }
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string? Scopes { get; set; }
    public bool Enabled { get; set; }
    // Clients whose provider allowlist includes this instance (item 7).
    // Seeded as ClientProviderPolicy rows; the credentialing UI owns this
    // list in a later slice.
    public List<string> AllowedClientIds { get; set; } = [];

    public void Validate(bool isDevelopment)
    {
        if (!ProviderUriPolicy.IsValidProviderKey(Key) ||
            string.IsNullOrWhiteSpace(Issuer) ||
            string.IsNullOrWhiteSpace(ClientId) ||
            string.IsNullOrWhiteSpace(ClientSecret))
        {
            throw new InvalidOperationException(
                "Issuer:Providers entries require Key, Issuer, ClientId and ClientSecret.");
        }
        ProviderUriPolicy.ValidateIssuerUri(Issuer, isDevelopment);
    }
}

public sealed class TokenEntryAssociationCleanupOptions
{
    public bool Enabled { get; set; } = true;

    // OpenIddict's PruneAsync cutoff is based on token creation date, not
    // the time a token was revoked. Keep this policy explicit and bounded.
    public int RetentionDays { get; set; } = 90;

    public int AssociationBatchSize { get; set; } = 500;

    public TimeSpan RunAtUtc { get; set; } = new(2, 0, 0);

    public void Validate()
    {
        if (RetentionDays is < 90 or > 3650)
        {
            throw new InvalidOperationException(
                "Issuer:TokenEntryCleanup:RetentionDays must be between 90 and 3650.");
        }

        if (AssociationBatchSize is < 1 or > TokenEntryAssociationCleanupService.MaximumAssociationBatchSize)
        {
            throw new InvalidOperationException(
                $"Issuer:TokenEntryCleanup:AssociationBatchSize must be between 1 and {TokenEntryAssociationCleanupService.MaximumAssociationBatchSize}.");
        }

        if (RunAtUtc < TimeSpan.Zero || RunAtUtc >= TimeSpan.FromDays(1))
        {
            throw new InvalidOperationException(
                "Issuer:TokenEntryCleanup:RunAtUtc must be a time of day between 00:00:00 and 23:59:59.");
        }
    }
}
