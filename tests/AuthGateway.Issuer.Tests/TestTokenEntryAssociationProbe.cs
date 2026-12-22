using AuthGateway.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;
using OpenIddict.Server;

namespace AuthGateway.Issuer.Tests;

/// <summary>
/// Test-only observer ordered immediately after OpenIddict's CreateTokenEntry handler.
/// It records token-entry metadata without changing token payloads or production code.
/// </summary>
public sealed class TestTokenEntryAssociationProbe :
    IOpenIddictServerHandler<OpenIddictServerEvents.GenerateTokenContext>
{
    private readonly AuthGatewayDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TestTokenEntryAssociationProbe(
        AuthGatewayDbContext db,
        IHttpContextAccessor httpContextAccessor)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
        _httpContextAccessor = httpContextAccessor ??
            throw new ArgumentNullException(nameof(httpContextAccessor));
    }

    public async ValueTask HandleAsync(OpenIddictServerEvents.GenerateTokenContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var tokenId = context.Principal.GetTokenId();
        var sid = context.Principal.FindFirst("sid")?.Value;
        var clientId = context.ClientId;
        var expiresAt = context.Principal.GetExpirationDate();

        if (string.IsNullOrWhiteSpace(tokenId) ||
            string.IsNullOrWhiteSpace(sid) ||
            string.IsNullOrWhiteSpace(clientId))
        {
            throw new InvalidOperationException(
                "The token-entry hook did not expose token ID, sid and client ID after CreateTokenEntry.");
        }

        if (_httpContextAccessor.HttpContext?.Request.Headers[
                "X-Test-Fail-Token-Association"].ToString() == "true")
        {
            throw new InvalidOperationException(
                "Injected test failure while persisting the token-to-session association.");
        }

        // Execute directly against the request-scoped DbContext. The surrounding
        // test-only middleware opens the outer transaction before OpenIddict runs.
        await _db.Database.ExecuteSqlAsync($"""
            INSERT INTO test_token_session_associations
                (token_id, sid, client_id, token_type, expires_at)
            VALUES ({tokenId}, {sid}, {clientId}, {context.TokenType}, {expiresAt});
            """);
    }
}

/// <summary>
/// Test-only request transaction proving that OpenIddict token-entry writes
/// and the association observer's write share the same scoped EF transaction.
/// </summary>
public sealed class TestTokenGenerationTransactionStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
        app =>
        {
            app.Use(async (context, nextRequest) =>
            {
                var path = context.Request.Path;
                var isTokenGenerationRequest =
                    path.Equals("/connect/authorize", StringComparison.OrdinalIgnoreCase) ||
                    path.Equals("/connect/token", StringComparison.OrdinalIgnoreCase);

                if (!isTokenGenerationRequest)
                {
                    await nextRequest(context);
                    return;
                }

                var db = context.RequestServices.GetRequiredService<AuthGatewayDbContext>();
                await using var transaction =
                    await db.Database.BeginTransactionAsync(context.RequestAborted);

                try
                {
                    await nextRequest(context);

                    // Roll back only the explicitly injected association failure.
                    // A normal protocol error (for example refresh-token replay) can
                    // still perform security writes that must be committed.
                    var injectedAssociationFailure =
                        context.Request.Headers["X-Test-Fail-Token-Association"].ToString() == "true";

                    if (injectedAssociationFailure)
                    {
                        await transaction.RollbackAsync(context.RequestAborted);
                    }
                    else
                    {
                        await transaction.CommitAsync(context.RequestAborted);
                    }
                }
                catch
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    throw;
                }
            });

            next(app);
        };
}
