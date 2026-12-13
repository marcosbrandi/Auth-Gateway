using AuthGateway.Bff.Sample;
using AuthGateway.Poc.ConsumerSample;

// Isolated compiled consumer sample (item 10). It reuses the POC issuer via
// configuration and exercises the candidate BFF hooks. It is not product
// code, publishes no package, and must not be exposed beyond localhost.
var builder = WebApplication.CreateBuilder(args);

var isDevelopment = builder.Environment.IsDevelopment();
var options = new AuthGatewayBffOptions
{
    Authority = builder.Configuration["Oidc:Authority"]
        ?? (isDevelopment
            ? "http://localhost:7001/"
            : throw new InvalidOperationException("Oidc:Authority is required outside Development.")),
    ClientId = builder.Configuration["Oidc:ClientId"]
        ?? (isDevelopment
            ? "rockpedia-bff-poc"
            : throw new InvalidOperationException("Oidc:ClientId is required outside Development.")),
    // Disposable POC value in Development only; never a real secret.
    ClientSecret = builder.Configuration["Oidc:ClientSecret"]
        ?? (isDevelopment
            ? "poc-bff-secret"
            : throw new InvalidOperationException("Oidc:ClientSecret is required outside Development.")),
    EnableRefreshTokens = builder.Configuration.GetValue<bool>("Oidc:EnableRefreshTokens")
};

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<SampleConsumerIdentityStore>();
builder.Services.AddSingleton<ILocalIdentityProvisioner>(
    services => services.GetRequiredService<SampleConsumerIdentityStore>());
builder.Services.AddSingleton<IAccountLinkingService>(
    services => services.GetRequiredService<SampleConsumerIdentityStore>());
builder.Services.AddAuthGatewayBff(options, isDevelopment);

var app = builder.Build();

// Seed the known identity for the configured issuer so the sample login
// resolves to the seeded local user; unknown identities follow the sample
// provisioning policy in SampleConsumerIdentityStore.
app.Services.GetRequiredService<SampleConsumerIdentityStore>().SeedKnownIdentity(options.Authority);

if (!isDevelopment)
{
    app.UseHsts();
}

app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers.ContentSecurityPolicy = "frame-ancestors 'none'";
    await next();
});

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" }));
app.MapAuthGatewayBffEndpoints();

app.Run();

public partial class ConsumerSampleProgram { }
