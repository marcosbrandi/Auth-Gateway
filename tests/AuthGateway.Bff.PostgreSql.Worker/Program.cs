using AuthGateway.Bff;
using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

var connectionString = Environment.GetEnvironmentVariable("AUTHGATEWAY_POSTGRES_TEST_CONNECTION")
    ?? throw new InvalidOperationException("The PostgreSQL test connection string is required.");

var urls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS")
    ?? throw new InvalidOperationException("ASPNETCORE_URLS must be explicitly configured.");

if (!urls.StartsWith("http://127.0.0.1:", StringComparison.Ordinal))
{
    throw new InvalidOperationException("The PostgreSQL test worker must bind to loopback only.");
}

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddAuthGatewayBffEntityFrameworkCore(
    options => options.UseNpgsql(connectionString));

var app = builder.Build();
app.MapGet("/health", () => Results.Ok(new { status = "ready" }));

app.MapPost("/sessions", async (
    BffSessionRecord record,
    IBffSessionStore store,
    CancellationToken cancellationToken) =>
{
    await store.StoreSessionAsync(record, cancellationToken);
    return Results.Created($"/sessions/{record.HandleHash}", new { record.HandleHash });
});

app.MapGet("/sessions/{handleHash}", async (
    string handleHash,
    IBffSessionStore store,
    CancellationToken cancellationToken) =>
{
    var record = await store.RetrieveSessionAsync(handleHash, cancellationToken);
    return record is null ? Results.NotFound() : Results.Ok(record);
});

app.MapPost("/sessions/{handleHash}/lease", async (
    string handleHash,
    LeaseRequest request,
    IBffSessionStore store,
    CancellationToken cancellationToken) =>
{
    var lease = await store.TryAcquireRefreshLeaseAsync(
        handleHash, request.Owner, request.ExpiresAt, cancellationToken);
    return Results.Json(new { fencingToken = lease });
});

app.MapPost("/sessions/{handleHash}/commit", async (
    string handleHash,
    CommitRequest request,
    IBffSessionStore store,
    CancellationToken cancellationToken) =>
{
    var committed = await store.CommitRefreshAsync(
        handleHash, request.Owner, request.FencingToken,
        request.ProtectedPayload, cancellationToken);
    return Results.Ok(committed);
});

app.MapPost("/sessions/{handleHash}/renew", async (
    string handleHash,
    RenewRequest request,
    IBffSessionStore store,
    CancellationToken cancellationToken) =>
{
    var renewed = await store.RenewSessionAsync(
        handleHash, request.ProtectedPayload, request.LastUsedAt,
        request.IdleExpiresAt, cancellationToken);
    return Results.Ok(renewed);
});

app.MapPost("/sessions/{handleHash}/logout", async (
    string handleHash,
    LogoutRequest request,
    IBffSessionStore store,
    CancellationToken cancellationToken) =>
{
    var processed = await store.ProcessBackchannelLogoutAsync(
        request.Issuer, request.ClientId, request.TokenId, request.ReplayExpiresAt,
        request.SessionId, request.Subject, cancellationToken);
    return Results.Ok(processed);
});

await app.RunAsync();

internal sealed record LeaseRequest(string Owner, DateTimeOffset ExpiresAt);
internal sealed record CommitRequest(string Owner, long FencingToken, byte[] ProtectedPayload);
internal sealed record RenewRequest(byte[] ProtectedPayload, DateTimeOffset LastUsedAt, DateTimeOffset IdleExpiresAt);
internal sealed record LogoutRequest(
    string Issuer,
    string ClientId,
    string TokenId,
    DateTimeOffset ReplayExpiresAt,
    string SessionId,
    string? Subject);
