using System.Security.Cryptography;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.EntityFrameworkCore;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace AuthGateway.Issuer;

/// <summary>
/// Development-only confidential client seed. Runs only in Development and
/// only when Issuer:DevelopmentClient is configured locally; the secret
/// never lives in the repository. The domain record stays the source of
/// truth for status and offline-access credentialing; the OpenIddict
/// application mirrors the protocol registration (item 11C).
/// </summary>
public static class DevelopmentSeed
{
    public static async Task SeedDevelopmentClientAsync(
        IServiceProvider services, IssuerOptions options, CancellationToken cancellationToken = default)
    {
        var seed = options.DevelopmentClient;
        if (seed is null)
        {
            return;
        }
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        var applications = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();

        var client = await db.OidcClients.SingleOrDefaultAsync(c => c.ClientId == seed.ClientId, cancellationToken);
        if (client is null)
        {
            client = new OidcClient
            {
                ClientId = seed.ClientId!,
                DisplayName = seed.DisplayName ?? seed.ClientId!,
                ClientType = OidcClientType.ConfidentialBff,
                Status = OidcClientStatus.Active
            };
            db.OidcClients.Add(client);
        }
        client.DisplayName = seed.DisplayName ?? seed.ClientId!;
        // Seeding never reactivates a blocked/suspended client: an admin
        // block (item 3) survives restarts.
        client.OfflineAccessCredentialed = seed.OfflineAccessCredentialed;
        // Domain stores only a salted verifier, never the secret itself
        // (item 5). The development secret is human-chosen, so an unsalted
        // fast hash would be brute-forceable from a database leak.
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            seed.ClientSecret!, salt, iterations: 100_000, HashAlgorithmName.SHA256, outputLength: 32);
        client.SecretVerifier =
            $"pbkdf2-sha256$100000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";

        var redirectUris = new List<(string Kind, string Uri)> { ("redirect", seed.RedirectUri!) };
        if (!string.IsNullOrWhiteSpace(seed.PostLogoutRedirectUri))
        {
            redirectUris.Add(("post_logout", seed.PostLogoutRedirectUri));
        }
        // The seed set is authoritative: stale URIs from earlier local
        // configuration are removed instead of accumulating in the allowlist.
        var existing = await db.ClientRedirectUris
            .Where(r => r.OidcClientId == client.Id).ToListAsync(cancellationToken);
        foreach (var stale in existing.Where(r => !redirectUris.Contains((r.Kind, r.ExactUri))))
        {
            db.ClientRedirectUris.Remove(stale);
        }
        foreach (var (kind, uri) in redirectUris)
        {
            if (!existing.Any(r => r.Kind == kind && r.ExactUri == uri))
            {
                db.ClientRedirectUris.Add(new ClientRedirectUri
                {
                    OidcClientId = client.Id,
                    Kind = kind,
                    ExactUri = uri
                });
            }
        }
        await db.SaveChangesAsync(cancellationToken);

        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = seed.ClientId,
            ClientSecret = seed.ClientSecret,
            DisplayName = client.DisplayName,
            Permissions =
            {
                Permissions.Endpoints.Authorization,
                Permissions.Endpoints.Token,
                Permissions.Endpoints.EndSession,
                Permissions.GrantTypes.AuthorizationCode,
                Permissions.GrantTypes.RefreshToken,
                Permissions.ResponseTypes.Code,
                Permissions.Scopes.Profile,
                Permissions.Prefixes.Scope + Scopes.OfflineAccess
            },
            Requirements =
            {
                Requirements.Features.ProofKeyForCodeExchange
            }
        };
        descriptor.RedirectUris.Add(new Uri(seed.RedirectUri!));
        if (!string.IsNullOrWhiteSpace(seed.PostLogoutRedirectUri))
        {
            descriptor.PostLogoutRedirectUris.Add(new Uri(seed.PostLogoutRedirectUri));
        }

        var application = await applications.FindByClientIdAsync(seed.ClientId!, cancellationToken);
        if (application is null)
        {
            await applications.CreateAsync(descriptor, cancellationToken);
        }
        else
        {
            await applications.UpdateAsync(application, descriptor, cancellationToken);
        }
    }
}
