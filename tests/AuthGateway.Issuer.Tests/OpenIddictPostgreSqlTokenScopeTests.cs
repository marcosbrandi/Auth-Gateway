using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AuthGateway.Domain;
using AuthGateway.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using OpenIddict.Abstractions;
using OpenIddict.EntityFrameworkCore.Models;
using OpenIddict.Server;

namespace AuthGateway.Issuer.Tests;

[TestClass]
public sealed class OpenIddictPostgreSqlTokenScopeTests
{
    private const string ConnectionEnvironmentVariable = "AUTHGATEWAY_POSTGRES_TEST_CONNECTION";
    private const string ClientId = "dev-client";
    private const string ClientSecret = "dev-client-secret-for-tests";
    private const string RedirectUri = "https://client.example/callback";
    private const string PostLogoutRedirectUri = "https://client.example/signed-out";
    private const string DevPassword = "dev-password-for-tests";
    private const string Subject = "development:developer";

    [TestMethod]
    public async Task PostgreSqlTokenPayloadsAndRefreshReplay_ExposeSidAndCrossSessionRevocationScope()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            using var factory = CreateFactory(database.ConnectionString);
            using var firstClient = CreateClient(factory);
            using var secondClient = CreateClient(factory);

            const string firstVerifier = "verifier-postgres-session-one-0123456789-abcdef";
            const string secondVerifier = "verifier-postgres-session-two-0123456789-abcdef";

            var firstAuthorizeUrl = AuthorizeUrl("openid offline_access", firstVerifier, "session-one");
            await SignInAsync(firstClient, firstAuthorizeUrl);
            var firstTokens = await AuthorizeAndExchangeAsync(
                firstClient, firstVerifier, approveConsent: true);

            var secondAuthorizeUrl = AuthorizeUrl("openid offline_access", secondVerifier, "session-two");
            await SignInAsync(secondClient, secondAuthorizeUrl);
            var secondTokens = await AuthorizeAndExchangeAsync(
                secondClient, secondVerifier, approveConsent: false);

            var firstSid = ExtractJwtSid(firstTokens.IdToken);
            var secondSid = ExtractJwtSid(secondTokens.IdToken);
            Assert.IsFalse(string.IsNullOrWhiteSpace(firstSid));
            Assert.IsFalse(string.IsNullOrWhiteSpace(secondSid));
            Assert.AreNotEqual(firstSid, secondSid,
                "Independent browser sessions for the same account/client must receive different sid values.");

            var firstAccessTokenId = ExtractJwtClaim(firstTokens.AccessToken, OpenIddictConstants.Claims.Private.TokenId);
            var firstIdentityTokenId = ExtractJwtClaim(firstTokens.IdToken, OpenIddictConstants.Claims.Private.TokenId);
            Assert.IsFalse(string.IsNullOrWhiteSpace(firstAccessTokenId));
            Assert.IsFalse(string.IsNullOrWhiteSpace(firstIdentityTokenId));

            Guid firstSessionId;
            Guid secondSessionId;
            string clientApplicationId;
            Guid firstFamilyId;
            Guid secondFamilyId;

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var client = await db.OidcClients.SingleAsync(c => c.ClientId == ClientId);
                var grant = await db.ClientGrants.SingleAsync(g =>
                    g.OidcClientId == client.Id);
                var firstSession = await db.OpSessions.SingleAsync(s =>
                    s.SessionIdHash == CentralSession.Hash(firstSid!));
                var secondSession = await db.OpSessions.SingleAsync(s =>
                    s.SessionIdHash == CentralSession.Hash(secondSid!));

                Assert.AreEqual(firstSession.AccountId, secondSession.AccountId);
                Assert.AreEqual(2, await db.OpSessions.CountAsync(s => s.State == OpSessionState.Active));
                Assert.AreEqual(1, await db.ClientGrants.CountAsync(g =>
                    g.AccountId == firstSession.AccountId && g.OidcClientId == client.Id));

                var firstFamily = await db.RefreshTokenFamilies.SingleAsync(f =>
                    f.ClientGrantId == grant.Id && f.OpSessionId == firstSession.Id &&
                    f.Resource == ClientId);
                var secondFamily = await db.RefreshTokenFamilies.SingleAsync(f =>
                    f.ClientGrantId == grant.Id && f.OpSessionId == secondSession.Id &&
                    f.Resource == ClientId);

                Assert.AreEqual(RefreshFamilyState.Active, firstFamily.State);
                Assert.AreEqual(RefreshFamilyState.Active, secondFamily.State);
                Assert.AreNotEqual(firstFamily.Id, secondFamily.Id);

                firstSessionId = firstSession.Id;
                secondSessionId = secondSession.Id;
                var applications = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
                var application = await applications.FindByClientIdAsync(ClientId)
                    ?? throw new AssertFailedException("The development OpenIddict application was not found.");
                clientApplicationId = await applications.GetIdAsync(application)
                    ?? throw new AssertFailedException("The development OpenIddict application has no id.");
                firstFamilyId = firstFamily.Id;
                secondFamilyId = secondFamily.Id;
            }

            // sid is an ID Token session claim, not a baseline access-token claim.
            Assert.IsNull(ExtractJwtSid(firstTokens.AccessToken));
            Assert.AreEqual(firstSid, ExtractJwtSid(firstTokens.IdToken));
            Assert.IsNull(ExtractJwtSid(secondTokens.AccessToken));
            Assert.AreEqual(secondSid, ExtractJwtSid(secondTokens.IdToken));
            Assert.IsFalse(firstTokens.RefreshToken.Contains(firstSid!, StringComparison.Ordinal));
            Assert.IsFalse(secondTokens.RefreshToken.Contains(secondSid!, StringComparison.Ordinal));

            // Production associations are keyed by the OpenIddict token-entry ID
            // and reference the internal session/grant; only refresh entries carry a family FK.
            var associations = await GetAssociationsAsync(factory.Services);
            foreach (var sessionId in new[] { firstSessionId, secondSessionId })
            {
                var sessionAssociations = associations.Where(entry => entry.OpSessionId == sessionId).ToList();
                CollectionAssert.AreEquivalent(
                    new[]
                    {
                        OpenIddictConstants.TokenTypeIdentifiers.Private.AuthorizationCode,
                        OpenIddictConstants.TokenTypeIdentifiers.AccessToken,
                        OpenIddictConstants.TokenTypeIdentifiers.IdentityToken,
                        OpenIddictConstants.TokenTypeIdentifiers.RefreshToken
                    },
                    sessionAssociations.Select(entry => entry.TokenType).ToArray());
                Assert.IsTrue(sessionAssociations.All(entry =>
                    entry.ClientGrantId != Guid.Empty && entry.ExpiresAt is not null));
                Assert.AreEqual(4, sessionAssociations.Select(entry => entry.TokenId).Distinct().Count());
                Assert.AreEqual(1, sessionAssociations.Count(entry => entry.RefreshTokenFamilyId is not null));
            }

            using (var scope = factory.Services.CreateScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var firstAccessEntry = await tokens.FindByIdAsync(firstAccessTokenId!);
                var firstIdentityEntry = await tokens.FindByIdAsync(firstIdentityTokenId!);
                Assert.IsNotNull(firstAccessEntry,
                    "The access JWT's private token-id claim must identify its persisted OpenIddict token entry.");
                Assert.IsNotNull(firstIdentityEntry,
                    "The ID JWT's private token-id claim must identify its persisted OpenIddict token entry.");
                Assert.AreEqual(OpenIddictConstants.TokenTypeIdentifiers.AccessToken,
                    await tokens.GetTypeAsync(firstAccessEntry!));
                Assert.AreEqual(OpenIddictConstants.TokenTypeIdentifiers.IdentityToken,
                    await tokens.GetTypeAsync(firstIdentityEntry!));

                var inventory = await GetTokenInventoryAsync(tokens);
                var accessEntries = inventory.Where(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.AccessToken &&
                    entry.ApplicationId == clientApplicationId).ToList();
                var identityEntries = inventory.Where(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.IdentityToken &&
                    entry.ApplicationId == clientApplicationId).ToList();
                var refreshEntries = inventory.Where(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.RefreshToken &&
                    entry.ApplicationId == clientApplicationId).ToList();

                Assert.AreEqual(2, accessEntries.Count);
                Assert.AreEqual(2, identityEntries.Count);
                Assert.AreEqual(2, refreshEntries.Count);
                Assert.IsTrue(accessEntries.All(entry => entry.Payload is null),
                    "Default JWT access-token entries contain metadata but no persisted payload.");
                Assert.IsTrue(identityEntries.All(entry => entry.Payload is null),
                    "Identity-token entries do not persist their JWT payload.");
                Assert.IsTrue(refreshEntries.All(entry => entry.Payload is null),
                    "Default opaque refresh-token entries contain metadata but no persisted payload.");
                Assert.IsTrue(refreshEntries.All(entry =>
                    entry.Status == OpenIddictConstants.Statuses.Valid));
            }

            using (var beforeReplayRequest = new HttpRequestMessage(HttpMethod.Get, "/connect/userinfo"))
            {
                beforeReplayRequest.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", secondTokens.AccessToken);
                using var beforeReplay = await secondClient.SendAsync(beforeReplayRequest);
                Assert.AreEqual(HttpStatusCode.OK, beforeReplay.StatusCode,
                    await beforeReplay.Content.ReadAsStringAsync());
            }

            // Rotate the first session's refresh token, then replay its consumed
            // predecessor. Only the exact resource-specific family and its refresh
            // token entries may be revoked; the other session remains usable.
            using (var refreshed = await RefreshAsync(firstClient, firstTokens.RefreshToken))
            {
                var refreshedBody = await refreshed.Content.ReadAsStringAsync();
                Assert.AreEqual(HttpStatusCode.OK, refreshed.StatusCode, refreshedBody);
            }

            using (var replay = await RefreshAsync(firstClient, firstTokens.RefreshToken))
            {
                Assert.AreEqual(HttpStatusCode.BadRequest, replay.StatusCode,
                    await replay.Content.ReadAsStringAsync());
            }

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var firstFamily = await db.RefreshTokenFamilies.SingleAsync(f => f.Id == firstFamilyId);
                var secondFamily = await db.RefreshTokenFamilies.SingleAsync(f => f.Id == secondFamilyId);

                Assert.AreEqual(RefreshFamilyState.Revoked, firstFamily.State);
                Assert.AreEqual(RefreshFamilyState.Active, secondFamily.State,
                    "Refresh replay should only revoke the domain family that owns the consumed refresh token.");
                Assert.AreEqual(firstSessionId, firstFamily.OpSessionId);
                Assert.AreEqual(secondSessionId, secondFamily.OpSessionId);
            }

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var afterReplayAssociations = await GetAssociationsAsync(factory.Services);
                var firstFamilyEntries = afterReplayAssociations.Where(entry =>
                    entry.RefreshTokenFamilyId == firstFamilyId).ToList();
                var secondFamilyEntries = afterReplayAssociations.Where(entry =>
                    entry.RefreshTokenFamilyId == secondFamilyId).ToList();
                Assert.IsTrue(firstFamilyEntries.Count >= 1);
                Assert.IsTrue(secondFamilyEntries.Count >= 1);

                foreach (var association in firstFamilyEntries)
                {
                    var token = await tokens.FindByIdAsync(association.TokenId);
                    Assert.IsNotNull(token);
                    Assert.AreEqual(OpenIddictConstants.Statuses.Revoked,
                        await tokens.GetStatusAsync(token!));
                }
                foreach (var association in secondFamilyEntries)
                {
                    var token = await tokens.FindByIdAsync(association.TokenId);
                    Assert.IsNotNull(token);
                    Assert.AreEqual(OpenIddictConstants.Statuses.Valid,
                        await tokens.GetStatusAsync(token!));
                }
            }

            using (var userInfo = await GetUserInfoAsync(secondClient, secondTokens.AccessToken))
            {
                Assert.AreEqual(HttpStatusCode.OK, userInfo.StatusCode,
                    "Replay in the first session must not revoke the second session's access token.");
            }

            using (var refreshedSecond = await RefreshAsync(secondClient, secondTokens.RefreshToken))
            {
                Assert.AreEqual(HttpStatusCode.OK, refreshedSecond.StatusCode,
                    await refreshedSecond.Content.ReadAsStringAsync());
            }
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task TokenAssociationFailure_RollsBackTokenEntryAndKeepsAuthorizationCodeRedeemable()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            using var factory = CreateFactory(database.ConnectionString);
            using var client = CreateClient(factory);
            const string verifier = "verifier-association-failure-0123456789-abcdef";

            await SignInAsync(client, AuthorizeUrl("openid offline_access", verifier, "association-failure"));
            var code = await AuthorizeForCodeAsync(client, verifier, "association-failure");

            using (var request = new HttpRequestMessage(HttpMethod.Post, "/connect/token")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "authorization_code",
                    ["client_id"] = ClientId,
                    ["client_secret"] = ClientSecret,
                    ["code"] = code,
                    ["redirect_uri"] = RedirectUri,
                    ["code_verifier"] = verifier
                })
            })
            {
                request.Headers.Add("X-Test-Fail-Token-Association", "true");
                HttpResponseMessage? failedResponse = null;
                try
                {
                    failedResponse = await client.SendAsync(request);
                }
                catch (Exception exception) when (
                    exception is HttpRequestException or InvalidOperationException)
                {
                    // TestServer may propagate an unhandled pipeline exception instead
                    // of converting it into an HTTP 500 response.
                }

                Assert.IsTrue(failedResponse is null || !failedResponse.IsSuccessStatusCode,
                    "A token response must not succeed when the association write fails.");
                failedResponse?.Dispose();
            }

            using (var scope = factory.Services.CreateScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var inventory = await GetTokenInventoryAsync(tokens);
                Assert.AreEqual(1, inventory.Count(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.Private.AuthorizationCode));
                Assert.AreEqual(0, inventory.Count(entry =>
                    entry.Type is OpenIddictConstants.TokenTypeIdentifiers.AccessToken or
                        OpenIddictConstants.TokenTypeIdentifiers.IdentityToken or
                        OpenIddictConstants.TokenTypeIdentifiers.RefreshToken),
                    "The token-entry creation performed before the injected association failure must roll back.");
                var codeEntry = inventory.Single(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.Private.AuthorizationCode);
                Assert.AreEqual(OpenIddictConstants.Statuses.Valid, codeEntry.Status,
                    "The authorization code redemption must roll back with the failed token issuance.");
            }

            var afterFailure = await GetAssociationsAsync(factory.Services);
            Assert.AreEqual(1, afterFailure.Count);
            Assert.AreEqual(
                OpenIddictConstants.TokenTypeIdentifiers.Private.AuthorizationCode,
                afterFailure[0].TokenType);

            // Reusing the same authorization code proves its redemption and all
            // token-entry changes were rolled back with the failed association.
            using var retry = await ExchangeCodeAsync(client, code, verifier);
            var retryBody = await retry.Content.ReadAsStringAsync();
            Assert.AreEqual(HttpStatusCode.OK, retry.StatusCode, retryBody);
            var afterRetry = await GetAssociationsAsync(factory.Services);
            CollectionAssert.AreEquivalent(
                new[]
                {
                    OpenIddictConstants.TokenTypeIdentifiers.Private.AuthorizationCode,
                    OpenIddictConstants.TokenTypeIdentifiers.AccessToken,
                    OpenIddictConstants.TokenTypeIdentifiers.IdentityToken,
                    OpenIddictConstants.TokenTypeIdentifiers.RefreshToken
                },
                afterRetry.Select(entry => entry.TokenType).ToArray());
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task AppOnlyLogout_RevokesOnlyTargetRefreshFamilyButLeavesDefaultJwtEntriesUsable()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            using var factory = CreateFactory(database.ConnectionString);
            using var firstClient = CreateClient(factory);
            using var secondClient = CreateClient(factory);

            const string firstVerifier = "verifier-app-logout-session-one-0123456789";
            const string secondVerifier = "verifier-app-logout-session-two-0123456789";

            await SignInAsync(firstClient, AuthorizeUrl("openid offline_access", firstVerifier, "app-logout-one"));
            var firstTokens = await AuthorizeAndExchangeAsync(firstClient, firstVerifier, approveConsent: true);

            await SignInAsync(secondClient, AuthorizeUrl("openid offline_access", secondVerifier, "app-logout-two"));
            var secondTokens = await AuthorizeAndExchangeAsync(secondClient, secondVerifier, approveConsent: false);

            var firstSid = ExtractJwtSid(firstTokens.IdToken);
            var secondSid = ExtractJwtSid(secondTokens.IdToken);
            Assert.IsFalse(string.IsNullOrWhiteSpace(firstSid));
            Assert.IsFalse(string.IsNullOrWhiteSpace(secondSid));
            Assert.AreNotEqual(firstSid, secondSid);

            Guid firstSessionId;
            Guid secondSessionId;
            Guid firstFamilyId;
            Guid secondFamilyId;
            string clientApplicationId;

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var client = await db.OidcClients.SingleAsync(c => c.ClientId == ClientId);
                var grant = await db.ClientGrants.SingleAsync(g => g.OidcClientId == client.Id);
                var firstSession = await db.OpSessions.SingleAsync(s =>
                    s.SessionIdHash == CentralSession.Hash(firstSid!));
                var secondSession = await db.OpSessions.SingleAsync(s =>
                    s.SessionIdHash == CentralSession.Hash(secondSid!));
                var firstFamily = await db.RefreshTokenFamilies.SingleAsync(f =>
                    f.ClientGrantId == grant.Id && f.OpSessionId == firstSession.Id);
                var secondFamily = await db.RefreshTokenFamilies.SingleAsync(f =>
                    f.ClientGrantId == grant.Id && f.OpSessionId == secondSession.Id);
                var applications = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
                var application = await applications.FindByClientIdAsync(ClientId)
                    ?? throw new AssertFailedException("The development OpenIddict application was not found.");

                firstSessionId = firstSession.Id;
                secondSessionId = secondSession.Id;
                firstFamilyId = firstFamily.Id;
                secondFamilyId = secondFamily.Id;
                clientApplicationId = await applications.GetIdAsync(application)
                    ?? throw new AssertFailedException("The development OpenIddict application has no id.");
            }

            await AppOnlyLogoutAsync(firstClient);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var firstSession = await db.OpSessions.SingleAsync(s => s.Id == firstSessionId);
                var secondSession = await db.OpSessions.SingleAsync(s => s.Id == secondSessionId);
                var firstFamily = await db.RefreshTokenFamilies.SingleAsync(f => f.Id == firstFamilyId);
                var secondFamily = await db.RefreshTokenFamilies.SingleAsync(f => f.Id == secondFamilyId);

                Assert.AreEqual(OpSessionState.Active, firstSession.State,
                    "App-only logout must leave the central OP session active.");
                Assert.AreEqual(OpSessionState.Active, secondSession.State);
                Assert.AreEqual(RefreshFamilyState.Revoked, firstFamily.State);
                Assert.AreEqual(RefreshFamilyState.Active, secondFamily.State);
            }

            using (var scope = factory.Services.CreateScope())
            {
                var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
                var inventory = await GetTokenInventoryAsync(tokens);
                var accessEntries = inventory.Where(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.AccessToken &&
                    entry.ApplicationId == clientApplicationId).ToList();
                var identityEntries = inventory.Where(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.IdentityToken &&
                    entry.ApplicationId == clientApplicationId).ToList();
                var refreshEntries = inventory.Where(entry =>
                    entry.Type == OpenIddictConstants.TokenTypeIdentifiers.RefreshToken &&
                    entry.ApplicationId == clientApplicationId).ToList();

                Assert.AreEqual(2, accessEntries.Count);
                Assert.AreEqual(2, identityEntries.Count);
                Assert.AreEqual(2, refreshEntries.Count);
                Assert.AreEqual(1, accessEntries.Count(entry =>
                    entry.Status == OpenIddictConstants.Statuses.Revoked));
                Assert.AreEqual(1, identityEntries.Count(entry =>
                    entry.Status == OpenIddictConstants.Statuses.Revoked));
                Assert.AreEqual(1, refreshEntries.Count(entry =>
                    entry.Status == OpenIddictConstants.Statuses.Revoked));
                Assert.AreEqual(1, accessEntries.Count(entry =>
                    entry.Status == OpenIddictConstants.Statuses.Valid));
                Assert.AreEqual(1, identityEntries.Count(entry =>
                    entry.Status == OpenIddictConstants.Statuses.Valid));
                Assert.AreEqual(1, refreshEntries.Count(entry =>
                    entry.Status == OpenIddictConstants.Statuses.Valid));
            }

            using (var firstRefresh = await RefreshAsync(firstClient, firstTokens.RefreshToken))
            {
                Assert.AreEqual(HttpStatusCode.BadRequest, firstRefresh.StatusCode,
                    "The target session's domain refresh family must reject its refresh token.");
            }

            using (var secondRefresh = await RefreshAsync(secondClient, secondTokens.RefreshToken))
            {
                Assert.AreEqual(HttpStatusCode.OK, secondRefresh.StatusCode,
                    await secondRefresh.Content.ReadAsStringAsync());
            }

            using (var firstUserInfo = await GetUserInfoAsync(firstClient, firstTokens.AccessToken))
            {
                Assert.AreEqual(HttpStatusCode.Unauthorized, firstUserInfo.StatusCode,
                    "Online issuer validation observes revocation of the target session's token entry.");
            }

            using (var secondUserInfo = await GetUserInfoAsync(secondClient, secondTokens.AccessToken))
            {
                Assert.AreEqual(HttpStatusCode.OK, secondUserInfo.StatusCode,
                    "The unrelated session remains usable after app-only logout.");
            }
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task Refresh_RequiresLiveCentralSession_EvenWithOfflineAccess()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            using var factory = CreateFactory(database.ConnectionString);
            using var idleClient = CreateClient(factory);
            using var revokedClient = CreateClient(factory);

            const string idleVerifier = "verifier-idle-refresh-0123456789-abcdef";
            const string revokedVerifier = "verifier-revoked-refresh-0123456789-abcdef";

            await SignInAsync(idleClient,
                AuthorizeUrl("openid offline_access", idleVerifier, "idle-refresh-session"));
            var idleTokens = await AuthorizeAndExchangeAsync(
                idleClient, idleVerifier, approveConsent: true);

            await SignInAsync(revokedClient,
                AuthorizeUrl("openid offline_access", revokedVerifier, "revoked-refresh-session"));
            var revokedTokens = await AuthorizeAndExchangeAsync(
                revokedClient, revokedVerifier, approveConsent: false);

            var idleSid = ExtractJwtSid(idleTokens.IdToken);
            var revokedSid = ExtractJwtSid(revokedTokens.IdToken);
            Assert.IsFalse(string.IsNullOrWhiteSpace(idleSid));
            Assert.IsFalse(string.IsNullOrWhiteSpace(revokedSid));

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var idleSession = await db.OpSessions.SingleAsync(
                    item => item.SessionIdHash == CentralSession.Hash(idleSid!));
                var revokedSession = await db.OpSessions.SingleAsync(
                    item => item.SessionIdHash == CentralSession.Hash(revokedSid!));

                idleSession.IdleExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);
                revokedSession.State = OpSessionState.Revoked;
                revokedSession.TerminatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync();
            }

            using (var idleRefresh = await RefreshAsync(idleClient, idleTokens.RefreshToken))
            {
                Assert.AreEqual(HttpStatusCode.BadRequest, idleRefresh.StatusCode,
                    "offline_access must not permit refresh after the OP session idle ceiling.");
            }

            using (var revokedRefresh = await RefreshAsync(revokedClient, revokedTokens.RefreshToken))
            {
                Assert.AreEqual(HttpStatusCode.BadRequest, revokedRefresh.StatusCode,
                    "offline_access must not permit refresh after explicit OP session termination.");
            }
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task Refresh_MissingTokenAssociation_FailsClosedAndWritesSafeAudit()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            using var factory = CreateFactory(database.ConnectionString);
            using var client = CreateClient(factory);
            const string verifier = "verifier-missing-token-association-0123456789";
            await SignInAsync(client,
                AuthorizeUrl("openid offline_access", verifier, "missing-token-association"));
            var issued = await AuthorizeAndExchangeAsync(client, verifier, approveConsent: true);

            string refreshTokenEntryId;
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var association = await db.TokenEntryAssociations.SingleAsync(
                    item => item.TokenType == OpenIddictConstants.TokenTypeIdentifiers.RefreshToken);
                refreshTokenEntryId = association.OpenIddictTokenEntryId;
                db.TokenEntryAssociations.Remove(association);
                await db.SaveChangesAsync();
            }

            using (var response = await RefreshAsync(client, issued.RefreshToken))
            {
                Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode,
                    "A refresh token without its required association must fail closed.");
            }

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var audit = await db.SecurityAuditEvents.SingleAsync(
                    item => item.EventType == "token-association" &&
                            item.TargetId == refreshTokenEntryId);

                Assert.AreEqual("rejected", audit.Outcome);
                Assert.AreEqual("oidc-token-entry", audit.TargetType);
                Assert.AreEqual("missing-association", audit.SafeMetadata);
                Assert.IsNull(audit.Actor);
            }
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task TokenAssociationCleanup_PrunesOnlyOrphanedAssociationsAndIsIdempotent()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            using var factory = CreateFactory(database.ConnectionString);
            using var client = CreateClient(factory);
            const string verifier = "verifier-token-association-cleanup-0123456789";
            await SignInAsync(client,
                AuthorizeUrl("openid offline_access", verifier, "token-association-cleanup"));
            var issued = await AuthorizeAndExchangeAsync(client, verifier, approveConsent: true);

            var accessTokenId = ExtractJwtClaim(
                issued.AccessToken, OpenIddictConstants.Claims.Private.TokenId);
            var identityTokenId = ExtractJwtClaim(
                issued.IdToken, OpenIddictConstants.Claims.Private.TokenId);
            Assert.IsFalse(string.IsNullOrWhiteSpace(accessTokenId));
            Assert.IsFalse(string.IsNullOrWhiteSpace(identityTokenId));

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                var accessToken = await db.Set<OpenIddictEntityFrameworkCoreToken>()
                    .SingleAsync(token => token.Id == accessTokenId);
                var identityToken = await db.Set<OpenIddictEntityFrameworkCoreToken>()
                    .SingleAsync(token => token.Id == identityTokenId);

                var oldCreationDate = DateTime.UtcNow.AddDays(-30);
                accessToken.CreationDate = oldCreationDate;
                accessToken.ExpirationDate = DateTime.UtcNow.AddHours(1);
                accessToken.Status = OpenIddictConstants.Statuses.Valid;

                identityToken.CreationDate = oldCreationDate;
                identityToken.ExpirationDate = DateTime.UtcNow.AddMinutes(-1);
                identityToken.Status = OpenIddictConstants.Statuses.Revoked;

                Assert.IsTrue(await db.TokenEntryAssociations.AnyAsync(
                    association => association.OpenIddictTokenEntryId == accessTokenId));
                Assert.IsTrue(await db.TokenEntryAssociations.AnyAsync(
                    association => association.OpenIddictTokenEntryId == identityTokenId));
                await db.SaveChangesAsync();
            }

            using (var scope = factory.Services.CreateScope())
            {
                var cleanup = scope.ServiceProvider.GetRequiredService<TokenEntryAssociationCleanupService>();
                var result = await cleanup.PruneAndDeleteOrphanedAsync(
                    DateTimeOffset.UtcNow.AddDays(-14), associationBatchSize: 1);

                Assert.IsTrue(result.TokenEntriesPruned >= 1);
                Assert.AreEqual(1, result.AssociationsPruned,
                    "The batch limit must cap association deletion to one row.");
            }

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
                Assert.IsFalse(await db.Set<OpenIddictEntityFrameworkCoreToken>()
                    .AnyAsync(token => token.Id == identityTokenId));
                Assert.IsFalse(await db.TokenEntryAssociations
                    .AnyAsync(association => association.OpenIddictTokenEntryId == identityTokenId));

                Assert.IsTrue(await db.Set<OpenIddictEntityFrameworkCoreToken>()
                    .AnyAsync(token => token.Id == accessTokenId));
                Assert.IsTrue(await db.TokenEntryAssociations
                    .AnyAsync(association => association.OpenIddictTokenEntryId == accessTokenId));
            }

            using (var scope = factory.Services.CreateScope())
            {
                var cleanup = scope.ServiceProvider.GetRequiredService<TokenEntryAssociationCleanupService>();
                var repeated = await cleanup.PruneAndDeleteOrphanedAsync(
                    DateTimeOffset.UtcNow.AddDays(-14), associationBatchSize: 1);

                Assert.AreEqual(0, repeated.TokenEntriesPruned);
                Assert.AreEqual(0, repeated.AssociationsPruned,
                    "Repeating cleanup must be idempotent.");
            }
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task ConcurrentRefreshReuse_RevokesOnlyTheExactSessionFamily()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            using var factory = CreateFactory(database.ConnectionString);
            using var firstClient = CreateClient(factory);
            using var secondClient = CreateClient(factory);
            const string firstVerifier = "verifier-concurrent-refresh-0123456789-abcdef";
            const string secondVerifier = "verifier-concurrent-other-0123456789-abcdef";

            await SignInAsync(firstClient, AuthorizeUrl("openid offline_access", firstVerifier, "concurrent-first"));
            var firstTokens = await AuthorizeAndExchangeAsync(firstClient, firstVerifier, approveConsent: true);
            await SignInAsync(secondClient, AuthorizeUrl("openid offline_access", secondVerifier, "concurrent-second"));
            var secondTokens = await AuthorizeAndExchangeAsync(secondClient, secondVerifier, approveConsent: false);

            var concurrentResponses = await Task.WhenAll(
                RefreshAsync(firstClient, firstTokens.RefreshToken),
                RefreshAsync(firstClient, firstTokens.RefreshToken));
            using var responseOne = concurrentResponses[0];
            using var responseTwo = concurrentResponses[1];

            Assert.AreEqual(1, concurrentResponses.Count(response => response.StatusCode == HttpStatusCode.OK),
                "Exactly one request may win refresh-token rotation.");
            Assert.AreEqual(1, concurrentResponses.Count(response => response.StatusCode == HttpStatusCode.BadRequest),
                "The concurrent reuse must be rejected as a protocol error, not surface as HTTP 500.");

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
            var firstSessionHash = CentralSession.Hash(ExtractJwtSid(firstTokens.IdToken)!);
            var secondSessionHash = CentralSession.Hash(ExtractJwtSid(secondTokens.IdToken)!);
            var firstSession = await db.OpSessions.SingleAsync(item => item.SessionIdHash == firstSessionHash);
            var secondSession = await db.OpSessions.SingleAsync(item => item.SessionIdHash == secondSessionHash);
            var oidcClientId = await db.OidcClients
                .Where(client => client.ClientId == ClientId)
                .Select(client => client.Id)
                .SingleAsync();
            var grant = await db.ClientGrants.SingleAsync(item =>
                item.AccountId == firstSession.AccountId &&
                item.OidcClientId == oidcClientId);
            var firstFamily = await db.RefreshTokenFamilies.SingleAsync(item =>
                item.ClientGrantId == grant.Id && item.OpSessionId == firstSession.Id);
            var secondFamily = await db.RefreshTokenFamilies.SingleAsync(item =>
                item.ClientGrantId == grant.Id && item.OpSessionId == secondSession.Id);

            Assert.AreEqual(RefreshFamilyState.Revoked, firstFamily.State);
            Assert.AreEqual(RefreshFamilyState.Active, secondFamily.State);

            var associations = await db.TokenEntryAssociations.AsNoTracking()
                .Where(item => item.RefreshTokenFamilyId == firstFamily.Id ||
                               item.RefreshTokenFamilyId == secondFamily.Id)
                .ToListAsync();
            var tokens = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
            var firstFamilyStatuses = new List<string>();
            foreach (var association in associations.Where(item => item.RefreshTokenFamilyId == firstFamily.Id))
            {
                var token = await tokens.FindByIdAsync(association.OpenIddictTokenEntryId);
                Assert.IsNotNull(token);
                var status = await tokens.GetStatusAsync(token!);
                Assert.IsNotNull(status);
                firstFamilyStatuses.Add(status);
            }
            Assert.IsTrue(firstFamilyStatuses.Contains(OpenIddictConstants.Statuses.Redeemed),
                "The presented refresh token remains terminally redeemed in OpenIddict.");
            Assert.IsTrue(firstFamilyStatuses.Contains(OpenIddictConstants.Statuses.Revoked),
                "The successor refresh token must be revoked when concurrent reuse is detected.");
            Assert.IsTrue(firstFamilyStatuses.All(status =>
                status is OpenIddictConstants.Statuses.Redeemed or OpenIddictConstants.Statuses.Revoked),
                "No refresh token in the compromised family may remain valid.");
            foreach (var association in associations.Where(item => item.RefreshTokenFamilyId == secondFamily.Id))
            {
                var token = await tokens.FindByIdAsync(association.OpenIddictTokenEntryId);
                Assert.IsNotNull(token);
                Assert.AreEqual(OpenIddictConstants.Statuses.Valid,
                    await tokens.GetStatusAsync(token!));
            }

            using var secondRefresh = await RefreshAsync(secondClient, secondTokens.RefreshToken);
            Assert.AreEqual(HttpStatusCode.OK, secondRefresh.StatusCode,
                "Concurrent reuse in the first session must not affect the other session.");
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task AddTokenEntryAssociationsMigration_BackfillsExistingFamilyResource()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            using var factory = CreateFactory(database.ConnectionString);
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();

            var now = DateTimeOffset.UtcNow;
            var account = new Account { Subject = "migration-test:" + Guid.NewGuid().ToString("N") };
            var client = new OidcClient
            {
                ClientId = "migration-client-" + Guid.NewGuid().ToString("N"),
                DisplayName = "Migration test",
                ClientType = OidcClientType.ConfidentialBff,
                Status = OidcClientStatus.Active
            };
            var session = new OpSession
            {
                SessionIdHash = Guid.NewGuid().ToString("N"),
                AccountId = account.Id,
                IdleExpiresAt = now.AddHours(8),
                AbsoluteExpiresAt = now.AddHours(12)
            };
            var grant = new ClientGrant
            {
                AccountId = account.Id,
                OidcClientId = client.Id,
                ScopeCeiling = "openid offline_access"
            };
            var family = new RefreshTokenFamily
            {
                ClientGrantId = grant.Id,
                OpSessionId = session.Id,
                Resource = client.ClientId,
                State = RefreshFamilyState.Active,
                AbsoluteExpiresAt = now.AddDays(7)
            };

            db.AddRange(account, client, session, grant, family);
            await db.SaveChangesAsync();

            // Recreate the schema state immediately before this migration.
            await db.Database.ExecuteSqlRawAsync("DROP TABLE token_entry_associations");
            await db.Database.ExecuteSqlRawAsync("DROP INDEX \"UX_refresh_token_families_active_key\"");
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX \"IX_refresh_token_families_client_grant_id\" ON refresh_token_families (client_grant_id)");
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE refresh_token_families ALTER COLUMN resource DROP NOT NULL");
            await db.Database.ExecuteSqlRawAsync(
                "UPDATE refresh_token_families SET resource = NULL WHERE id = {0}", family.Id);
            await db.Database.ExecuteSqlRawAsync(
                "DELETE FROM \"__EFMigrationsHistory\" WHERE \"MigrationId\" = {0}",
                "20261220230000_AddTokenEntryAssociations");

            db.ChangeTracker.Clear();
            await db.Database.MigrateAsync();
            db.ChangeTracker.Clear();

            var migrated = await db.RefreshTokenFamilies.SingleAsync(item => item.Id == family.Id);
            Assert.AreEqual(client.ClientId, migrated.Resource);
            CollectionAssert.Contains(
                (await db.Database.GetAppliedMigrationsAsync()).ToArray(),
                "20261220230000_AddTokenEntryAssociations");

            await db.Database.OpenConnectionAsync();
            try
            {
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.CommandText = "SELECT to_regclass('token_entry_associations') IS NOT NULL";
                Assert.AreEqual(true, await command.ExecuteScalarAsync());

                command.CommandText = "SELECT to_regclass('\"UX_refresh_token_families_active_key\"') IS NOT NULL";
                Assert.AreEqual(true, await command.ExecuteScalarAsync());
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    [TestMethod]
    public async Task RefreshFamilies_AreIsolatedByResourceAndUniqueWhileActive()
    {
        var database = await CreateDatabaseAsync();
        try
        {
            using var factory = CreateFactory(database.ConnectionString);
            using var client = CreateClient(factory);
            const string verifier = "verifier-resource-family-0123456789-abcdef";

            await SignInAsync(client, AuthorizeUrl("openid offline_access", verifier, "resource-family"));
            var tokens = await AuthorizeAndExchangeAsync(client, verifier, approveConsent: true);
            var sid = ExtractJwtSid(tokens.IdToken);
            Assert.IsFalse(string.IsNullOrWhiteSpace(sid));

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
            var oidcClient = await db.OidcClients.SingleAsync(item => item.ClientId == ClientId);
            var grant = await db.ClientGrants.SingleAsync(item => item.OidcClientId == oidcClient.Id);
            var session = await db.OpSessions.SingleAsync(
                item => item.SessionIdHash == CentralSession.Hash(sid!));

            db.RefreshTokenFamilies.Add(new RefreshTokenFamily
            {
                ClientGrantId = grant.Id,
                OpSessionId = session.Id,
                Resource = "https://resource-b.example",
                State = RefreshFamilyState.Active,
                AbsoluteExpiresAt = DateTimeOffset.UtcNow.AddDays(7)
            });
            await db.SaveChangesAsync();

            Assert.AreEqual(2, await db.RefreshTokenFamilies.CountAsync(item =>
                item.ClientGrantId == grant.Id &&
                item.OpSessionId == session.Id &&
                item.State == RefreshFamilyState.Active));

            db.RefreshTokenFamilies.Add(new RefreshTokenFamily
            {
                ClientGrantId = grant.Id,
                OpSessionId = session.Id,
                Resource = "https://resource-b.example",
                State = RefreshFamilyState.Active,
                AbsoluteExpiresAt = DateTimeOffset.UtcNow.AddDays(7)
            });

            try
            {
                await db.SaveChangesAsync();
                Assert.Fail("The database must reject duplicate active families for the same grant/session/resource key.");
            }
            catch (DbUpdateException)
            {
                db.ChangeTracker.Clear();
            }

            Assert.AreEqual(2, await db.RefreshTokenFamilies.CountAsync(item =>
                item.ClientGrantId == grant.Id &&
                item.OpSessionId == session.Id &&
                item.State == RefreshFamilyState.Active));
        }
        finally
        {
            await DropDatabaseAsync(database);
        }
    }

    private static async Task AppOnlyLogoutAsync(HttpClient client)
    {
        var logoutUrl = "/connect/logout?client_id=" + ClientId +
            "&post_logout_redirect_uri=" + Uri.EscapeDataString(PostLogoutRedirectUri) + "&state=app-only";
        var confirmation = await client.GetStringAsync(logoutUrl);
        var antiforgery = Regex.Match(confirmation,
            "name=\\\"__RequestVerificationToken\\\" value=\\\"([^\\\"]+)\\\"").Groups[1].Value;
        Assert.IsFalse(string.IsNullOrEmpty(antiforgery), "Logout confirmation did not render an antiforgery token.");

        using var response = await client.PostAsync("/connect/logout", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = antiforgery,
                ["client_id"] = ClientId,
                ["post_logout_redirect_uri"] = PostLogoutRedirectUri,
                ["state"] = "app-only",
                ["scope"] = "app"
            }));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode,
            await response.Content.ReadAsStringAsync());
    }

    private static async Task<HttpResponseMessage> GetUserInfoAsync(HttpClient client, string accessToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/connect/userinfo");
        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        return await client.SendAsync(request);
    }

    private static WebApplicationFactory<Program> CreateFactory(string connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:auth-gateway-db", connectionString);
            builder.UseSetting("Issuer:Uri", "http://localhost/");
            builder.UseSetting("Issuer:DevelopmentAccountPassword", DevPassword);
            builder.UseSetting("Issuer:DevelopmentClient:ClientId", ClientId);
            builder.UseSetting("Issuer:DevelopmentClient:ClientSecret", ClientSecret);
            builder.UseSetting("Issuer:DevelopmentClient:RedirectUri", RedirectUri);
            builder.UseSetting("Issuer:DevelopmentClient:PostLogoutRedirectUri", PostLogoutRedirectUri);
            builder.UseSetting("Issuer:DevelopmentClient:OfflineAccessCredentialed", "true");
            builder.ConfigureTestServices(services =>
            {
                services.AddScoped<TestTokenAssociationFailureHandler>();
                services.PostConfigure<OpenIddictServerOptions>(options =>
                    options.Handlers.Add(
                        OpenIddictServerHandlerDescriptor.CreateBuilder<OpenIddictServerEvents.GenerateTokenContext>()
                            .UseScopedHandler<TestTokenAssociationFailureHandler>()
                            .SetOrder(OpenIddictServerHandlers.Protection.CreateTokenEntry.Descriptor.Order + 1000)
                            .SetType(OpenIddictServerHandlerType.Custom)
                            .Build()));
            });
        });

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    private static string AuthorizeUrl(string scope, string verifier, string state)
    {
        var challenge = Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var query = new Dictionary<string, string>
        {
            ["response_type"] = "code",
            ["client_id"] = ClientId,
            ["redirect_uri"] = RedirectUri,
            ["scope"] = scope,
            ["state"] = state,
            ["nonce"] = "nonce-" + state,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256"
        };
        return "/connect/authorize?" + string.Join("&",
            query.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
    }

    private static async Task SignInAsync(HttpClient client, string returnUrl)
    {
        var login = await client.GetStringAsync("/login?returnUrl=" + Uri.EscapeDataString(returnUrl));
        var antiforgery = Regex.Match(login,
            "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;
        Assert.IsFalse(string.IsNullOrEmpty(antiforgery), "Login page did not render an antiforgery token.");

        using var response = await client.PostAsync("/login", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = antiforgery,
                ["returnUrl"] = returnUrl,
                ["username"] = "developer",
                ["password"] = DevPassword
            }));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode,
            await response.Content.ReadAsStringAsync());
    }

    private static async Task<TokenSet> AuthorizeAndExchangeAsync(
        HttpClient client, string verifier, bool approveConsent)
    {
        const string requestedScope = "openid offline_access";
        var authorize = await client.GetAsync(AuthorizeUrl(requestedScope, verifier, "token-scope"));
        Assert.AreEqual(HttpStatusCode.Redirect, authorize.StatusCode,
            await authorize.Content.ReadAsStringAsync());
        var location = authorize.Headers.Location!.ToString();

        string code;
        if (location.Contains("/consent?returnUrl=", StringComparison.Ordinal))
        {
            Assert.IsTrue(approveConsent, "Consent was requested when the test expected remembered consent.");
            var consentPage = await client.GetStringAsync(location);
            var antiforgery = Regex.Match(consentPage,
                "name=\"__RequestVerificationToken\" value=\"([^\"]+)\"").Groups[1].Value;
            var returnUrl = ParseQuery(location)["returnUrl"];
            using var decision = await client.PostAsync("/consent", new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = antiforgery,
                    ["returnUrl"] = returnUrl,
                    ["decision"] = "approve"
                }));
            Assert.AreEqual(HttpStatusCode.Redirect, decision.StatusCode);
            code = await GetCodeAsync(client, requestedScope, verifier);
        }
        else
        {
            Assert.IsFalse(approveConsent, "The first browser session should have required offline-access consent.");
            Assert.IsTrue(location.StartsWith(RedirectUri, StringComparison.Ordinal), location);
            code = ParseQuery(location)["code"];
        }

        using var tokenResponse = await client.PostAsync("/connect/token", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = ClientId,
                ["client_secret"] = ClientSecret,
                ["code"] = code,
                ["redirect_uri"] = RedirectUri,
                ["code_verifier"] = verifier
            }));
        var body = await tokenResponse.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, tokenResponse.StatusCode, body);
        using var json = JsonDocument.Parse(body);
        return new TokenSet(
            code,
            json.RootElement.GetProperty("access_token").GetString()!,
            json.RootElement.GetProperty("id_token").GetString()!,
            json.RootElement.GetProperty("refresh_token").GetString()!);
    }

    private static async Task<string> AuthorizeForCodeAsync(
        HttpClient client, string verifier, string state)
    {
        const string scope = "openid offline_access";
        var authorize = await client.GetAsync(AuthorizeUrl(scope, verifier, state));
        Assert.AreEqual(HttpStatusCode.Redirect, authorize.StatusCode,
            await authorize.Content.ReadAsStringAsync());
        var location = authorize.Headers.Location!.ToString();
        if (location.Contains("/consent?returnUrl=", StringComparison.Ordinal))
        {
            var page = await client.GetStringAsync(location);
            var antiforgery = Regex.Match(page,
                "name=\\\"__RequestVerificationToken\\\" value=\\\"([^\\\"]+)\\\"").Groups[1].Value;
            var returnUrl = ParseQuery(location)["returnUrl"];
            using var decision = await client.PostAsync("/consent", new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = antiforgery,
                    ["returnUrl"] = returnUrl,
                    ["decision"] = "approve"
                }));
            Assert.AreEqual(HttpStatusCode.Redirect, decision.StatusCode);
            return await GetCodeAsync(client, scope, verifier);
        }

        Assert.IsTrue(location.StartsWith(RedirectUri, StringComparison.Ordinal), location);
        return ParseQuery(location)["code"];
    }

    private static Task<HttpResponseMessage> ExchangeCodeAsync(
        HttpClient client, string code, string verifier) =>
        client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = ClientId,
            ["client_secret"] = ClientSecret,
            ["code"] = code,
            ["redirect_uri"] = RedirectUri,
            ["code_verifier"] = verifier
        }));

    private static async Task<IReadOnlyList<TokenAssociationSnapshot>> GetAssociationsAsync(
        IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();
        return await db.TokenEntryAssociations.AsNoTracking()
            .OrderBy(entry => entry.OpenIddictTokenEntryId)
            .Select(entry => new TokenAssociationSnapshot(
                entry.OpenIddictTokenEntryId,
                entry.OpSessionId,
                entry.ClientGrantId,
                entry.RefreshTokenFamilyId,
                entry.TokenType,
                entry.ExpiresAt))
            .ToListAsync();
    }

    private static async Task<string> GetCodeAsync(HttpClient client, string scope, string verifier)
    {
        var response = await client.GetAsync(AuthorizeUrl(scope, verifier, "token-scope"));
        Assert.AreEqual(HttpStatusCode.Redirect, response.StatusCode,
            await response.Content.ReadAsStringAsync());
        var location = response.Headers.Location!.ToString();
        Assert.IsTrue(location.StartsWith(RedirectUri, StringComparison.Ordinal), location);
        return ParseQuery(location)["code"];
    }

    private static async Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken) =>
        await client.PostAsync("/connect/token", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = ClientId,
                ["client_secret"] = ClientSecret,
                ["refresh_token"] = refreshToken
            }));

    private static async Task<IReadOnlyList<TokenSnapshot>> GetTokenInventoryAsync(
        IOpenIddictTokenManager tokens)
    {
        var entries = new List<TokenSnapshot>();
        await foreach (var token in tokens.FindBySubjectAsync(Subject))
        {
            entries.Add(new TokenSnapshot(
                await tokens.GetTypeAsync(token) ?? string.Empty,
                await tokens.GetStatusAsync(token) ?? string.Empty,
                await tokens.GetApplicationIdAsync(token),
                await tokens.GetPayloadAsync(token)));
        }

        return entries;
    }

    private static string? ExtractJwtSid(string token) =>
        ExtractJwtClaim(token, "sid");

    private static string? ExtractJwtClaim(string token, string claimType)
    {
        var segments = token.Split('.');
        if (segments.Length != 3)
        {
            return null;
        }

        using var payload = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(segments[1]));
        return payload.RootElement.TryGetProperty(claimType, out var claim)
            ? claim.GetString()
            : null;
    }

    private static Dictionary<string, string> ParseQuery(string url)
    {
        var result = new Dictionary<string, string>();
        foreach (var pair in url[(url.IndexOf('?') + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            result[Uri.UnescapeDataString(parts[0])] =
                parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty;
        }
        return result;
    }

    private static async Task<NpgsqlConnectionStringBuilder> CreateDatabaseAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new AssertInconclusiveException(
                $"{ConnectionEnvironmentVariable} must point to an isolated PostgreSQL test server.");
        }

        var database = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = "authgateway_token_scope_" + Guid.NewGuid().ToString("N")
        };
        var maintenance = new NpgsqlConnectionStringBuilder(database.ConnectionString)
        {
            Database = "postgres"
        };

        await using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("CREATE DATABASE \"" + database.Database + "\"", connection);
        await command.ExecuteNonQueryAsync();
        await InitializeCurrentModelAsync(database.ConnectionString);
        return database;
    }

    private static async Task InitializeCurrentModelAsync(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddDbContext<AuthGatewayDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
            options.UseOpenIddict();
        });

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();

        // This token-flow probe targets current runtime persistence behavior.
        // EnsureCreated uses the current model; marking its known migrations as
        // applied avoids the separate, already-reported fresh-database migration
        // index-name mismatch. This setup deliberately does not validate migrations.
        await db.Database.EnsureCreatedAsync();
        var migrations = db.Database.GetMigrations().ToArray();

        await db.Database.OpenConnectionAsync();
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        await using (var history = new NpgsqlCommand(
            """
            CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
                "MigrationId" character varying(150) NOT NULL,
                "ProductVersion" character varying(32) NOT NULL,
                CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
            );
            """, connection))
        {
            await history.ExecuteNonQueryAsync();
        }

        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
            VALUES (@migrationId, @productVersion)
            ON CONFLICT ("MigrationId") DO NOTHING;
            """, connection);
        insert.Parameters.AddWithValue("migrationId", string.Empty);
        insert.Parameters.AddWithValue("productVersion", "11.0.1");

        foreach (var migration in migrations)
        {
            insert.Parameters["migrationId"].Value = migration;
            await insert.ExecuteNonQueryAsync();
        }


    }

    private static async Task DropDatabaseAsync(NpgsqlConnectionStringBuilder database)
    {
        var maintenance = new NpgsqlConnectionStringBuilder(database.ConnectionString)
        {
            Database = "postgres"
        };
        await using var connection = new NpgsqlConnection(maintenance.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "DROP DATABASE IF EXISTS \"" + database.Database + "\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed record TokenSet(string Code, string AccessToken, string IdToken, string RefreshToken);
    private sealed record TokenSnapshot(string Type, string Status, string? ApplicationId, string? Payload);
    private sealed record TokenAssociationSnapshot(
        string TokenId, Guid OpSessionId, Guid ClientGrantId, Guid? RefreshTokenFamilyId,
        string TokenType, DateTimeOffset? ExpiresAt);
}


/// <summary>Test-only failure injection after the production association handler.</summary>
public sealed class TestTokenAssociationFailureHandler :
    IOpenIddictServerHandler<OpenIddictServerEvents.GenerateTokenContext>
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public TestTokenAssociationFailureHandler(IHttpContextAccessor httpContextAccessor) =>
        _httpContextAccessor = httpContextAccessor;

    public ValueTask HandleAsync(OpenIddictServerEvents.GenerateTokenContext context)
    {
        if (_httpContextAccessor.HttpContext?.Request.Headers[
                "X-Test-Fail-Token-Association"].ToString() == "true")
        {
            throw new InvalidOperationException(
                "Injected test failure after production token-entry association persistence.");
        }

        return ValueTask.CompletedTask;
    }
}
