using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AuthGateway.Issuer;

/// <summary>
/// Generic OpenID Connect upstream adapter (item 7): the protocol adapter is
/// code, each provider instance is data. No provider is fixed in code;
/// enabling one is a usage decision. Instance secrets are write-only and
/// stored only as Data Protection ciphertext. Discovery and every endpoint
/// it advertises are validated against SSRF before any request is made, and
/// redirects are never followed.
/// </summary>
public sealed class ProviderSecretProtector(IDataProtectionProvider provider)
{
    private readonly IDataProtector _protector =
        provider.CreateProtector("AuthGateway.ProviderSecret.v1");

    public string Protect(string secret) => _protector.Protect(secret);
    public string Unprotect(string encrypted) => _protector.Unprotect(encrypted);
}

/// <summary>
/// Registers or updates a provider instance from data (configuration seed
/// today, the administration UI in a later slice). The secret goes in and
/// never comes back out: reads expose metadata only.
/// </summary>
public sealed class ProviderRegistry(
    AuthGatewayDbContext db, ProviderSecretProtector secrets, IHostEnvironment environment)
{
    public async Task<Provider> RegisterAsync(
        string providerKey, string displayName, string issuer, string clientId,
        string clientSecret, string scopes, bool enabled,
        CancellationToken cancellationToken)
    {
        if (!ProviderUriPolicy.IsValidProviderKey(providerKey))
        {
            throw new InvalidOperationException(
                "Provider key must be lowercase letters, digits and dashes.");
        }
        var issuerUri = ProviderUriPolicy.ValidateIssuerUri(issuer, environment.IsDevelopment());
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
        {
            throw new InvalidOperationException("Provider client id and secret are required.");
        }
        var normalizedScopes = NormalizeScopes(scopes);
        var provider = await db.Providers.SingleOrDefaultAsync(
            p => p.ProviderKey == providerKey, cancellationToken);
        var created = provider is null;
        if (provider is null)
        {
            provider = new Provider
            {
                ProviderKey = providerKey,
                DisplayName = displayName,
                Issuer = issuerUri,
                ProtocolType = "oidc",
                ClientId = clientId,
                State = enabled ? ProviderState.Enabled : ProviderState.Disabled
            };
            db.Providers.Add(provider);
        }
        else if (!string.Equals(provider.Issuer, issuerUri, StringComparison.Ordinal) &&
                 await db.ExternalIdentities.AnyAsync(
                     i => i.ProviderId == provider.Id, cancellationToken))
        {
            // Changing the issuer under existing identities would silently
            // mint fresh accounts for the same people; it is a controlled
            // migration, never a configuration side effect.
            throw new InvalidOperationException(
                "Provider issuer cannot change while identities are linked to it.");
        }
        var effectiveName = string.IsNullOrWhiteSpace(displayName) ? providerKey : displayName;
        var secretUnchanged = false;
        if (!created && !string.IsNullOrEmpty(provider.EncryptedSecret))
        {
            try
            {
                secretUnchanged = secrets.Unprotect(provider.EncryptedSecret) == clientSecret;
            }
            catch (CryptographicException)
            {
                // Unreadable ciphertext (key ring rotated/lost): re-encrypt
                // from configuration instead of failing the seed.
                secretUnchanged = false;
            }
        }
        var changed = created ||
            provider.DisplayName != effectiveName ||
            provider.Issuer != issuerUri ||
            provider.ClientId != clientId ||
            provider.Scopes != normalizedScopes ||
            !secretUnchanged;
        provider.DisplayName = effectiveName;
        provider.Issuer = issuerUri;
        provider.ProtocolType = "oidc";
        provider.ClientId = clientId;
        provider.Scopes = normalizedScopes;
        if (!secretUnchanged)
        {
            provider.EncryptedSecret = secrets.Protect(clientSecret);
        }
        // Seeding never re-enables a provider an administrator disabled:
        // the stored state wins over configuration after first creation.
        // An unchanged seed writes no audit noise on every startup.
        if (changed)
        {
            SecurityAudit.Record(db, "provider", created ? "registered" : "updated",
                actor: "configuration-seed",
                targetType: "provider", targetId: providerKey);
        }
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (created)
        {
            // Another replica seeded the same instance first; its row (and
            // its administrator state) wins.
            db.ChangeTracker.Clear();
            provider = await db.Providers.SingleAsync(
                p => p.ProviderKey == providerKey, cancellationToken);
        }
        return provider;
    }

    /// <summary>
    /// Seeds one allowlist entry. Creation only: an existing policy is an
    /// administrator decision and configuration never forces it back to
    /// allowed on restart.
    /// </summary>
    public async Task EnsureClientPolicyAsync(
        Provider provider, string clientId, CancellationToken cancellationToken)
    {
        var client = await db.OidcClients.SingleOrDefaultAsync(
            c => c.ClientId == clientId, cancellationToken);
        if (client is null)
        {
            return;
        }
        var exists = await db.ClientProviderPolicies.AnyAsync(
            p => p.OidcClientId == client.Id && p.ProviderId == provider.Id,
            cancellationToken);
        if (exists)
        {
            return;
        }
        db.ClientProviderPolicies.Add(new ClientProviderPolicy
        {
            OidcClientId = client.Id,
            ProviderId = provider.Id,
            Allowed = true
        });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Concurrent replica created the policy first.
            db.ChangeTracker.Clear();
        }
    }

    public static string NormalizeScopes(string? scopes)
    {
        var set = (scopes ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .ToHashSet(StringComparer.Ordinal);
        set.Add("openid");
        return string.Join(' ', set.OrderBy(s => s, StringComparer.Ordinal));
    }
}

/// <summary>
/// SSRF policy for provider-controlled URLs (items 5 and 7): HTTPS only,
/// no private, loopback, link-local or metadata destinations, and DNS is
/// resolved and checked again at connect time so a rebinding answer cannot
/// swap a public name for a private address after validation. Plain HTTP
/// to a loopback address is allowed in Development only, so a local fake
/// identity provider can exercise the flow.
/// </summary>
public static class ProviderUriPolicy
{
    public static bool IsValidProviderKey(string? key) =>
        !string.IsNullOrEmpty(key) && key.Length <= 64 &&
        key.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-') &&
        !key.StartsWith('-') && !key.EndsWith('-');

    public static string ValidateIssuerUri(string issuer, bool isDevelopment)
    {
        if (!Uri.TryCreate(issuer, UriKind.Absolute, out var uri) ||
            !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Fragment) ||
            !string.IsNullOrEmpty(uri.Query))
        {
            throw new InvalidOperationException("Provider issuer must be an absolute URI.");
        }
        ValidateEndpointUri(uri, isDevelopment);
        return uri.ToString().TrimEnd('/');
    }

    public static Uri ValidateEndpointUri(Uri uri, bool isDevelopment)
    {
        var loopback = IsLoopbackHost(uri.Host);
        if (uri.Scheme == Uri.UriSchemeHttp)
        {
            if (!isDevelopment || !loopback)
            {
                throw new InvalidOperationException(
                    "Provider endpoints must use HTTPS (loopback HTTP is Development-only).");
            }
        }
        else if (uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("Provider endpoints must use HTTPS.");
        }
        if (!string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Fragment))
        {
            throw new InvalidOperationException(
                "Provider endpoints must not carry user info or a fragment.");
        }
        if (IPAddress.TryParse(uri.Host, out var address) &&
            !IsPublicAddress(address) && !(isDevelopment && IPAddress.IsLoopback(address)))
        {
            throw new InvalidOperationException(
                "Provider endpoints must not point at private or metadata addresses.");
        }
        if (loopback && !isDevelopment)
        {
            throw new InvalidOperationException(
                "Provider endpoints must not point at loopback addresses.");
        }
        return uri;
    }

    public static bool IsLoopbackHost(string host) =>
        host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
        (IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address));

    public static bool IsPublicAddress(IPAddress address)
    {
        if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) ||
            address.Equals(IPAddress.IPv6Any) || address.Equals(IPAddress.None))
        {
            return false;
        }
        var bytes = address.GetAddressBytes();
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            return bytes[0] switch
            {
                0 or 10 or 127 => false,
                100 => bytes[1] is < 64 or > 127,          // 100.64.0.0/10 CGNAT
                169 => bytes[1] != 254,                    // link-local / metadata
                172 => bytes[1] is < 16 or > 31,           // 172.16.0.0/12
                192 => !(bytes[1] == 168 || (bytes[1] == 0 && bytes[2] == 0) ||
                         (bytes[1] == 0 && bytes[2] == 2) || (bytes[1] == 88 && bytes[2] == 99)),
                198 => !(bytes[1] is 18 or 19 || (bytes[1] == 51 && bytes[2] == 100)),
                203 => !(bytes[1] == 0 && bytes[2] == 113),
                >= 224 => false,                           // multicast / reserved
                _ => true
            };
        }
        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (address.IsIPv6LinkLocal || address.IsIPv6SiteLocal ||
                address.IsIPv6Multicast || address.IsIPv4MappedToIPv6)
            {
                // An IPv4-mapped address is judged by its IPv4 form.
                return address.IsIPv4MappedToIPv6 && IsPublicAddress(address.MapToIPv4());
            }
            // Unique-local fc00::/7 and documentation 2001:db8::/32.
            if ((bytes[0] & 0xfe) == 0xfc ||
                (bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x0d && bytes[3] == 0xb8))
            {
                return false;
            }
            // Unspecified :: and deprecated IPv4-compatible ::a.b.c.d can
            // connect to loopback; NAT64 64:ff9b::/96 and 64:ff9b:1::/48,
            // Teredo 2001::/32 and 6to4 2002::/16 embed an IPv4 destination
            // that may be private/metadata. A provider endpoint never needs
            // a translation/transition address.
            if (bytes.Take(12).All(b => b == 0) ||
                (bytes[0] == 0x00 && bytes[1] == 0x64 && bytes[2] == 0xff && bytes[3] == 0x9b) ||
                (bytes[0] == 0x20 && bytes[1] == 0x01 && bytes[2] == 0x00 && bytes[3] == 0x00) ||
                (bytes[0] == 0x20 && bytes[1] == 0x02))
            {
                return false;
            }
            return true;
        }
        return false;
    }

    /// <summary>
    /// Connect callback that resolves the host itself, rejects any answer
    /// containing a non-public address, and connects to a validated address,
    /// closing the DNS-rebinding window between check and connect.
    /// </summary>
    public static SocketsHttpHandler CreateHandler(bool isDevelopment) => new()
    {
        AllowAutoRedirect = false,
        // Direct connections only: an environment proxy would bypass the
        // address validation below and see provider traffic.
        UseProxy = false,
        ConnectTimeout = TimeSpan.FromSeconds(5),
        ConnectCallback = (context, cancellationToken) =>
            ConnectAsync(context.DnsEndPoint, isDevelopment,
                ResolveHostAddressesAsync, ConnectSocketAsync, cancellationToken)
    };

    // Keep DNS validation and the actual connection in one testable operation.
    // The production callback supplies the real resolver/socket connector;
    // tests inject deterministic answers without relying on external DNS/network.
    internal static async ValueTask<Stream> ConnectAsync(
        DnsEndPoint endpoint,
        bool isDevelopment,
        Func<string, CancellationToken, Task<IPAddress[]>> resolve,
        Func<IPAddress, int, CancellationToken, Task<Stream>> connect,
        CancellationToken cancellationToken)
    {
        var host = endpoint.Host;
        IPAddress[] addresses;
        if (IPAddress.TryParse(host, out var literal))
        {
            addresses = [literal];
        }
        else
        {
            addresses = await resolve(host, cancellationToken);
        }

        // "localhost" must actually resolve to loopback: otherwise a
        // Development HTTP endpoint (and the client secret sent to it)
        // could leave the machine in clear text.
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) &&
            (addresses.Length == 0 || addresses.Any(a => !IPAddress.IsLoopback(a))))
        {
            throw new InvalidOperationException(
                "Provider localhost host does not resolve to loopback.");
        }
        if (addresses.Length == 0 ||
            addresses.Any(a => !IsPublicAddress(a) &&
                               !(isDevelopment && IPAddress.IsLoopback(a))))
        {
            throw new InvalidOperationException(
                "Provider host resolves to a non-public address.");
        }

        Exception? lastError = null;
        foreach (var address in addresses)
        {
            try
            {
                return await connect(address, endpoint.Port, cancellationToken);
            }
            catch (SocketException exception)
            {
                lastError = exception;
            }
        }
        throw lastError ?? new InvalidOperationException(
            "Provider host could not be reached.");
    }

    private static Task<IPAddress[]> ResolveHostAddressesAsync(
        string host, CancellationToken cancellationToken) =>
        IPAddress.TryParse(host, out var literal)
            ? Task.FromResult<IPAddress[]>([literal])
            : Dns.GetHostAddressesAsync(host, cancellationToken);

    private static async Task<Stream> ConnectSocketAsync(
        IPAddress address, int port, CancellationToken cancellationToken)
    {
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(new IPEndPoint(address, port), cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}

public sealed record ProviderDiscovery(
    string Issuer, Uri AuthorizationEndpoint, Uri TokenEndpoint, Uri JwksUri,
    IReadOnlyList<string> TokenEndpointAuthMethods);

public sealed record ExternalSignInResult(
    string Issuer, string Subject, string? DisplayName, DateTimeOffset? AuthenticatedAt);

/// <summary>
/// The generic OIDC client side: discovery, authorization request with
/// state, nonce and PKCE S256, code exchange, and full ID-token validation
/// (signature against the provider JWKS, issuer, audience, lifetime, nonce).
/// Identity is the exact (iss, sub) pair; email is never an identity key.
/// </summary>
public sealed class OidcProviderAdapter(
    IHttpClientFactory httpClients, IMemoryCache cache,
    ProviderSecretProtector secrets, IHostEnvironment environment)
{
    public const string HttpClientName = "auth-gateway-provider";
    private const int MaxResponseBytes = 256 * 1024;
    private bool IsDevelopment => environment.IsDevelopment();

    public async Task<ProviderDiscovery> DiscoverAsync(
        Provider provider, CancellationToken cancellationToken)
    {
        var cacheKey = $"provider-discovery:{provider.ProviderKey}:{provider.Issuer}";
        if (cache.TryGetValue<ProviderDiscovery>(cacheKey, out var cached) && cached is not null)
        {
            return cached;
        }
        var discoveryUri = new Uri(provider.Issuer.TrimEnd('/') + "/.well-known/openid-configuration");
        ProviderUriPolicy.ValidateEndpointUri(discoveryUri, IsDevelopment);
        using var document = await GetJsonAsync(discoveryUri, cancellationToken);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException("Provider discovery is malformed.");
        }
        var issuer = RequiredString(root, "issuer");
        if (!string.Equals(issuer.TrimEnd('/'), provider.Issuer.TrimEnd('/'),
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Provider discovery issuer does not match the registered issuer.");
        }
        Uri Endpoint(string name)
        {
            var value = RequiredString(root, name);
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
            {
                throw new InvalidOperationException($"Provider discovery {name} is not absolute.");
            }
            return ProviderUriPolicy.ValidateEndpointUri(uri, IsDevelopment);
        }
        string[] StringList(string name) =>
            root.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array
                ? list.EnumerateArray()
                    .Where(e => e.ValueKind == JsonValueKind.String)
                    .Select(e => e.GetString()!).ToArray()
                : [];
        // We always send PKCE S256 and only accept asymmetric ID-token
        // signatures; a provider advertising neither is unusable, and
        // discovering that here beats failing mid-flow.
        var challengeMethods = StringList("code_challenge_methods_supported");
        if (challengeMethods.Length > 0 && !challengeMethods.Contains("S256"))
        {
            throw new InvalidOperationException(
                "Provider does not support PKCE S256.");
        }
        var signingAlgorithms = StringList("id_token_signing_alg_values_supported");
        if (signingAlgorithms.Length > 0 &&
            !signingAlgorithms.Intersect(AllowedSigningAlgorithms).Any())
        {
            throw new InvalidOperationException(
                "Provider offers no supported ID-token signing algorithm.");
        }
        var methods = StringList("token_endpoint_auth_methods_supported");
        var discovery = new ProviderDiscovery(
            issuer.TrimEnd('/'),
            Endpoint("authorization_endpoint"),
            Endpoint("token_endpoint"),
            Endpoint("jwks_uri"),
            methods);
        cache.Set(cacheKey, discovery, TimeSpan.FromMinutes(10));
        return discovery;
    }

    public string BuildAuthorizationUrl(
        Provider provider, ProviderDiscovery discovery, string redirectUri,
        string state, string nonce, string codeChallenge,
        bool promptLogin = false, long? maxAgeSeconds = null)
    {
        var query = new Dictionary<string, string>
        {
            ["response_type"] = "code",
            ["client_id"] = provider.ClientId,
            ["redirect_uri"] = redirectUri,
            ["scope"] = ProviderRegistry.NormalizeScopes(provider.Scopes),
            ["state"] = state,
            ["nonce"] = nonce,
            ["code_challenge"] = codeChallenge,
            ["code_challenge_method"] = "S256"
        };
        // Freshness demanded by the client is forwarded upstream; the
        // callback then verifies auth_time instead of trusting that the
        // provider honored it.
        if (promptLogin)
        {
            query["prompt"] = "login";
        }
        if (maxAgeSeconds is { } maxAge)
        {
            query["max_age"] = maxAge.ToString();
        }
        var separator = string.IsNullOrEmpty(discovery.AuthorizationEndpoint.Query) ? "?" : "&";
        return discovery.AuthorizationEndpoint + separator + string.Join("&",
            query.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
    }

    public async Task<ExternalSignInResult> ExchangeCodeAsync(
        Provider provider, string code, string redirectUri, string codeVerifier,
        string expectedNonce, CancellationToken cancellationToken)
    {
        var discovery = await DiscoverAsync(provider, cancellationToken);
        if (string.IsNullOrEmpty(provider.EncryptedSecret))
        {
            throw new InvalidOperationException("Provider has no configured secret.");
        }
        string secret;
        try
        {
            secret = secrets.Unprotect(provider.EncryptedSecret);
        }
        catch (CryptographicException exception)
        {
            throw new InvalidOperationException(
                "Provider secret cannot be decrypted (key ring unavailable).", exception);
        }
        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = redirectUri,
            ["code_verifier"] = codeVerifier
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, discovery.TokenEndpoint);
        var useBasic = discovery.TokenEndpointAuthMethods.Count == 0 ||
                       discovery.TokenEndpointAuthMethods.Contains("client_secret_basic");
        if (useBasic)
        {
            var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(
                $"{Uri.EscapeDataString(provider.ClientId)}:{Uri.EscapeDataString(secret)}"));
            request.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", credentials);
        }
        else if (discovery.TokenEndpointAuthMethods.Contains("client_secret_post"))
        {
            form["client_id"] = provider.ClientId;
            form["client_secret"] = secret;
        }
        else
        {
            throw new InvalidOperationException(
                "Provider token endpoint offers no supported client authentication.");
        }
        request.Content = new FormUrlEncodedContent(form);
        var client = httpClients.CreateClient(HttpClientName);
        using var response = await client.SendAsync(request, cancellationToken);
        var body = await ReadBoundedAsync(response, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Provider token endpoint rejected the code exchange ({(int)response.StatusCode}).");
        }
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(body);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                "Provider token response is malformed.", exception);
        }
        using var _ = document;
        var idToken = document.RootElement.ValueKind == JsonValueKind.Object &&
                      document.RootElement.TryGetProperty("id_token", out var tokenElement) &&
                      tokenElement.ValueKind == JsonValueKind.String
            ? tokenElement.GetString()
            : null;
        if (string.IsNullOrEmpty(idToken))
        {
            throw new InvalidOperationException("Provider token response has no id_token.");
        }
        return await ValidateIdTokenAsync(
            provider, discovery, idToken, expectedNonce, cancellationToken);
    }

    // Asymmetric only: an oct/HS key in a provider JWKS must never turn
    // the client secret into an ID-token signing key.
    private static readonly string[] AllowedSigningAlgorithms =
    [
        SecurityAlgorithms.RsaSha256, SecurityAlgorithms.RsaSha384,
        SecurityAlgorithms.RsaSha512, SecurityAlgorithms.RsaSsaPssSha256,
        SecurityAlgorithms.RsaSsaPssSha384, SecurityAlgorithms.RsaSsaPssSha512,
        SecurityAlgorithms.EcdsaSha256, SecurityAlgorithms.EcdsaSha384,
        SecurityAlgorithms.EcdsaSha512
    ];

    private async Task<IReadOnlyCollection<SecurityKey>> SigningKeysAsync(
        Provider provider, ProviderDiscovery discovery, bool forceRefresh,
        CancellationToken cancellationToken)
    {
        var cacheKey = $"provider-jwks:{provider.ProviderKey}:{discovery.JwksUri}";
        if (!forceRefresh &&
            cache.TryGetValue<IReadOnlyCollection<SecurityKey>>(cacheKey, out var cached) &&
            cached is not null)
        {
            return cached;
        }
        var jwksJson = await GetStringAsync(discovery.JwksUri, cancellationToken);
        JsonWebKeySet jwks;
        try
        {
            jwks = new JsonWebKeySet(jwksJson);
        }
        catch (Exception exception) when (exception is ArgumentException or JsonException)
        {
            throw new InvalidOperationException("Provider JWKS is malformed.", exception);
        }
        var keys = jwks.GetSigningKeys()
            .Where(k => k is not SymmetricSecurityKey)
            .ToArray();
        if (keys.Length == 0)
        {
            throw new InvalidOperationException("Provider JWKS has no asymmetric signing keys.");
        }
        cache.Set(cacheKey, (IReadOnlyCollection<SecurityKey>)keys, TimeSpan.FromMinutes(10));
        return keys;
    }

    private async Task<ExternalSignInResult> ValidateIdTokenAsync(
        Provider provider, ProviderDiscovery discovery, string idToken,
        string expectedNonce, CancellationToken cancellationToken)
    {
        var handler = new JsonWebTokenHandler();
        async Task<TokenValidationResult> ValidateAsync(bool forceRefresh)
        {
            var keys = await SigningKeysAsync(provider, discovery, forceRefresh, cancellationToken);
            return await handler.ValidateTokenAsync(idToken, new TokenValidationParameters
            {
                ValidIssuer = discovery.Issuer,
                ValidAudience = provider.ClientId,
                IssuerSigningKeys = keys,
                ValidAlgorithms = AllowedSigningAlgorithms,
                RequireSignedTokens = true,
                RequireExpirationTime = true,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ClockSkew = TimeSpan.FromMinutes(2)
            });
        }
        var result = await ValidateAsync(forceRefresh: false);
        if (!result.IsValid)
        {
            // One forced JWKS refresh covers provider key rotation between
            // cache fills; a second failure is a real rejection.
            result = await ValidateAsync(forceRefresh: true);
        }
        if (!result.IsValid)
        {
            throw new InvalidOperationException("Provider id_token validation failed.",
                result.Exception);
        }
        var claims = result.ClaimsIdentity;
        string? Claim(string type) => claims.FindFirst(type)?.Value;
        var subject = Claim("sub");
        if (string.IsNullOrEmpty(subject))
        {
            throw new InvalidOperationException("Provider id_token has no sub.");
        }
        if (!string.Equals(Claim("nonce"), expectedNonce, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Provider id_token nonce mismatch.");
        }
        var authorizedParty = Claim("azp");
        var audiences = claims.FindAll("aud").Select(c => c.Value).ToArray();
        // OIDC: azp is required when aud carries multiple values, and when
        // present it must be this client.
        if ((audiences.Length > 1 && string.IsNullOrEmpty(authorizedParty)) ||
            (!string.IsNullOrEmpty(authorizedParty) &&
             !string.Equals(authorizedParty, provider.ClientId, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("Provider id_token azp mismatch.");
        }
        DateTimeOffset? authenticatedAt = long.TryParse(Claim("auth_time"), out var seconds)
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;
        return new ExternalSignInResult(
            discovery.Issuer, subject, Claim("name") ?? Claim("preferred_username"),
            authenticatedAt);
    }

    private static string RequiredString(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value) ||
            value.ValueKind != JsonValueKind.String ||
            string.IsNullOrEmpty(value.GetString()))
        {
            throw new InvalidOperationException($"Provider discovery has no {name}.");
        }
        return value.GetString()!;
    }

    private async Task<JsonDocument> GetJsonAsync(Uri uri, CancellationToken cancellationToken)
    {
        try
        {
            return JsonDocument.Parse(await GetStringAsync(uri, cancellationToken));
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("Provider response is malformed JSON.", exception);
        }
    }

    private async Task<string> GetStringAsync(Uri uri, CancellationToken cancellationToken)
    {
        ProviderUriPolicy.ValidateEndpointUri(uri, IsDevelopment);
        var client = httpClients.CreateClient(HttpClientName);
        using var response = await client.GetAsync(uri, cancellationToken);
        var body = await ReadBoundedAsync(response, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Provider request failed ({(int)response.StatusCode}).");
        }
        return body;
    }

    private static async Task<string> ReadBoundedAsync(
        HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        int read;
        while ((read = await stream.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxResponseBytes)
            {
                throw new InvalidOperationException("Provider response is too large.");
            }
            buffer.Write(chunk, 0, read);
        }
        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    public static string NewOpaqueValue() =>
        Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    public static string CodeChallenge(string verifier) =>
        Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
}
