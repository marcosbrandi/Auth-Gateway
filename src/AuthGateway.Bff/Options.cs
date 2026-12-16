using System.Security.Cryptography.X509Certificates;

namespace AuthGateway.Bff;

/// <summary>
/// BFF options (principle 10C: fail-closed configuration). The client secret
/// stays server-side only. No option can disable PKCE, state, nonce,
/// issuer/audience validation, the secure cookie or antiforgery (10D).
/// </summary>
public sealed class AuthGatewayBffOptions
{
    /// <summary>Auth-Gateway issuer URI. HTTPS outside Development.</summary>
    public string Authority { get; set; } = string.Empty;

    public string ClientId { get; set; } = string.Empty;

    /// <summary>Server-only confidential-client secret.</summary>
    public string ClientSecret { get; set; } = string.Empty;

    public string CallbackPath { get; set; } = "/signin-oidc";

    public string SignedOutCallbackPath { get; set; } = "/signout-callback-oidc";

    /// <summary>
    /// Scopes requested at login. Must include openid. offline_access is
    /// not requested by default (item 4): add it only for a client
    /// credentialed for it on the issuer, with explicit user consent.
    /// </summary>
    public IList<string> Scopes { get; set; } = ["openid", "profile"];

    public string CookieName { get; set; } = "__Host-authgateway.session";

    /// <summary>Local session idle ceiling, enforced by the durable store.</summary>
    public TimeSpan SessionIdleTimeout { get; set; } = TimeSpan.FromHours(8);

    /// <summary>
    /// Local session absolute ceiling. Never beyond the central ceiling
    /// (7 days, item 4).
    /// </summary>
    public TimeSpan SessionAbsoluteLifetime { get; set; } = TimeSpan.FromDays(7);

    /// <summary>
    /// Persistent Data Protection key ring directory, shared by replicas.
    /// Mandatory outside Development: without it a restart would orphan
    /// every durable session payload.
    /// </summary>
    public string? DataProtectionKeyRingPath { get; set; }

    /// <summary>
    /// Certificate with a private key used to encrypt the persisted Data
    /// Protection key ring. Required outside Development; obtain it from a
    /// consumer-controlled certificate/secret store, never from source code.
    /// </summary>
    public X509Certificate2? DataProtectionKeyEncryptionCertificate { get; set; }

    /// <summary>
    /// Previous/current certificates retained for decrypting existing Data
    /// Protection keys during certificate rollover. The encryption
    /// certificate is automatically included; new keys are protected with
    /// DataProtectionKeyEncryptionCertificate. Every certificate here must
    /// include its private key and remain available until all keys encrypted
    /// with it have expired or been re-protected.
    /// </summary>
    public IList<X509Certificate2> DataProtectionKeyDecryptionCertificates { get; set; } = [];

    /// <summary>Route prefix for the BFF endpoints.</summary>
    public string RoutePrefix { get; set; } = "/bff";

    /// <summary>
    /// Optional backchannel transport (discovery, JWKS, token endpoint).
    /// Intended for tests and custom server-side transport; protocol
    /// validation (issuer, audience, signature, PKCE, nonce) is unchanged.
    /// A custom handler must not automatically follow redirects: token
    /// endpoint requests contain the refresh token and confidential secret.
    /// </summary>
    public HttpMessageHandler? BackchannelHttpHandler { get; set; }

    internal void Validate(bool isDevelopment)
    {
        if (!Uri.TryCreate(Authority, UriKind.Absolute, out var authority) ||
            (authority.Scheme != Uri.UriSchemeHttps && !isDevelopment) ||
            !string.IsNullOrEmpty(authority.UserInfo) ||
            !string.IsNullOrEmpty(authority.Query) ||
            !string.IsNullOrEmpty(authority.Fragment))
        {
            throw new InvalidOperationException(
                "AuthGatewayBffOptions.Authority must be an absolute HTTPS URI outside Development.");
        }

        if (string.IsNullOrWhiteSpace(ClientId))
        {
            throw new InvalidOperationException("AuthGatewayBffOptions.ClientId is required.");
        }

        if (string.IsNullOrWhiteSpace(ClientSecret))
        {
            throw new InvalidOperationException(
                "AuthGatewayBffOptions.ClientSecret is required; production does not start without a credential.");
        }

        foreach (var path in new[] { CallbackPath, SignedOutCallbackPath, RoutePrefix })
        {
            if (string.IsNullOrWhiteSpace(path) || !path.StartsWith('/') ||
                path.Contains("://", StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "AuthGatewayBffOptions paths must be local absolute paths.");
            }
        }

        if (!Scopes.Contains("openid", StringComparer.Ordinal))
        {
            throw new InvalidOperationException(
                "AuthGatewayBffOptions.Scopes must include openid.");
        }

        if (SessionIdleTimeout <= TimeSpan.Zero ||
            SessionAbsoluteLifetime <= TimeSpan.Zero ||
            SessionIdleTimeout > SessionAbsoluteLifetime ||
            SessionAbsoluteLifetime > TimeSpan.FromDays(7))
        {
            throw new InvalidOperationException(
                "AuthGatewayBffOptions session lifetimes must be positive, idle within absolute, and absolute within the 7-day central ceiling.");
        }

        if (!isDevelopment && string.IsNullOrWhiteSpace(DataProtectionKeyRingPath))
        {
            throw new InvalidOperationException(
                "AuthGatewayBffOptions.DataProtectionKeyRingPath is required outside Development; durable sessions need a persistent key ring.");
        }

        if (!isDevelopment &&
            (DataProtectionKeyEncryptionCertificate is null ||
             !DataProtectionKeyEncryptionCertificate.HasPrivateKey))
        {
            throw new InvalidOperationException(
                "AuthGatewayBffOptions.DataProtectionKeyEncryptionCertificate with a private key is required outside Development.");
        }

        if (DataProtectionKeyDecryptionCertificates.Any(
                certificate => certificate is null || !certificate.HasPrivateKey))
        {
            throw new InvalidOperationException(
                "Every AuthGatewayBffOptions.DataProtectionKeyDecryptionCertificates entry must include a private key.");
        }

        if (CookieName.StartsWith("__Host-", StringComparison.Ordinal) && isDevelopment &&
            authority.Scheme != Uri.UriSchemeHttps)
        {
            // A __Host- cookie is rejected by browsers over plain HTTP; in
            // Development over HTTP the consumer must pick a plain name.
            throw new InvalidOperationException(
                "AuthGatewayBffOptions.CookieName uses the __Host- prefix, which requires HTTPS; use a plain cookie name for HTTP Development.");
        }
    }
}
