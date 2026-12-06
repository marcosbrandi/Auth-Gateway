using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Server;

namespace AuthGateway.Poc.Api.Persistence;

public sealed class PocLogoutTokenFactory(
    IOptionsMonitor<OpenIddictServerOptions> serverOptions,
    TimeProvider timeProvider)
{
    private const string BackchannelLogoutEvent =
        "http://schemas.openid.net/event/backchannel-logout";

    public (string Token, string TokenId, DateTimeOffset ExpiresAt) Create(
        string clientId,
        string subject,
        string sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        var options = serverOptions.CurrentValue;
        var issuer = options.Issuer?.AbsoluteUri
            ?? throw new InvalidOperationException("The OpenIddict issuer is not configured.");
        var credentials = options.SigningCredentials.FirstOrDefault(item =>
            item.Algorithm == SecurityAlgorithms.RsaSha256 &&
            item.Key is AsymmetricSecurityKey)
            ?? throw new InvalidOperationException(
                "An RSA-SHA256 public-key signing credential is required to issue Back-Channel Logout Tokens.");

        var now = timeProvider.GetUtcNow();
        var tokenId = Guid.NewGuid().ToString("N");
        var expiresAt = now.AddMinutes(2);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = clientId,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.AddSeconds(-1).UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            TokenType = "logout+jwt",
            SigningCredentials = credentials,
            Claims = new Dictionary<string, object>
            {
                ["jti"] = tokenId,
                ["sub"] = subject,
                ["sid"] = sessionId,
                ["events"] = new Dictionary<string, object>
                {
                    [BackchannelLogoutEvent] = new Dictionary<string, object>()
                }
            }
        });

        return (token, tokenId, expiresAt);
    }
}
