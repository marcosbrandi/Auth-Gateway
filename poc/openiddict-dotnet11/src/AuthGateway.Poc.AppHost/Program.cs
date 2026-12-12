var builder = DistributedApplication.CreateBuilder(args);

var issuerCertificateDirectory = PocIssuerCertificates.Ensure(
    Path.Combine(Directory.GetCurrentDirectory(), ".aspire", "issuer-certificates"));

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume();

var database = postgres.AddDatabase("authgateway-poc");
var bffDatabase = postgres.AddDatabase("bff-poc");

var api = builder.AddDockerfile("authgateway-poc-api", "../AuthGateway.Poc.Api")
    .WithHttpEndpoint(port: 7001, targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("OpenIddict__Issuer", "http://localhost:7001/")
    .WithEnvironment("BackchannelLogout__DispatchEnabled", "true")
    .WithEnvironment("BackchannelLogout__AckDelayMilliseconds", "35000")
    .WithEnvironment("BackchannelLogout__DispatchDelayMilliseconds", "15000")
    .WithEnvironment("Poc__SigningCertificatePath", "/app/issuer-certificates/signing.pfx")
    .WithEnvironment("Poc__EncryptionCertificatePath", "/app/issuer-certificates/encryption.pfx")
    .WithBindMount(issuerCertificateDirectory, "/app/issuer-certificates", isReadOnly: true)
    .WithEnvironment("Poc__RefreshResponseDelayMilliseconds", "50000")
    .WithEnvironment("BackchannelLogout__Clients__rockpedia-bff-poc",
        "http://authgateway-poc-bff:8080/bff/backchannel-logout")
    .WithReference(database)
    .WaitFor(database);


// A second issuer process shares the issuer database, Data Protection key ring and
// signing/encryption credentials. Both dispatchers compete for the same durable
// outbox; lease fencing must ensure only one sends a given delivery at a time.
builder.AddDockerfile("authgateway-poc-api-replica", "../AuthGateway.Poc.Api")
    .WithHttpEndpoint(port: 7005, targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("OpenIddict__Issuer", "http://localhost:7001/")
    .WithEnvironment("BackchannelLogout__DispatchEnabled", "true")
    .WithEnvironment("BackchannelLogout__AckDelayMilliseconds", "35000")
    .WithEnvironment("BackchannelLogout__DispatchDelayMilliseconds", "15000")
    .WithEnvironment("BackchannelLogout__Clients__rockpedia-bff-poc",
        "http://authgateway-poc-bff:8080/bff/backchannel-logout")
    .WithEnvironment("Poc__SigningCertificatePath", "/app/issuer-certificates/signing.pfx")
    .WithEnvironment("Poc__EncryptionCertificatePath", "/app/issuer-certificates/encryption.pfx")
    .WithBindMount(issuerCertificateDirectory, "/app/issuer-certificates", isReadOnly: true)
    .WithReference(database)
    .WaitFor(database)
    .WaitFor(api);

// The public issuer remains localhost:7001 for browser redirects. The BFF uses
// the Docker DNS name only for server-to-server discovery, JWKS and token calls.
// Its sessions and Data Protection keys live in a separate consumer-owned database.
var bff = builder.AddDockerfile("authgateway-poc-bff", "../AuthGateway.Poc.Bff")
    .WithHttpEndpoint(port: 7002, targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("Oidc__Authority", "http://localhost:7001/")
    .WithEnvironment("Oidc__BackchannelAuthority", "http://authgateway-poc-api:8080/")
    .WithEnvironment("Oidc__ClientSecret", "poc-bff-secret")
    .WithEnvironment("Oidc__EnableRefreshTokens", "true")
    .WithReference(bffDatabase)
    .WaitFor(bffDatabase)
    .WaitFor(api);

// A second independent BFF process shares only the consumer-owned session database
// and persisted Data Protection key ring. It is used to prove that an opaque browser
// cookie issued by the first process is readable and revocable by another replica.
builder.AddDockerfile("authgateway-poc-bff-replica", "../AuthGateway.Poc.Bff")
    .WithHttpEndpoint(port: 7004, targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("Oidc__Authority", "http://localhost:7001/")
    .WithEnvironment("Oidc__BackchannelAuthority", "http://authgateway-poc-api-replica:8080/")
    .WithEnvironment("Oidc__AuthorizationEndpointOverride", "http://localhost:7005/connect/authorize")
    .WithEnvironment("Oidc__ClientSecret", "poc-bff-secret")
    .WithEnvironment("Oidc__EnableRefreshTokens", "true")
    .WithReference(bffDatabase)
    .WaitFor(bffDatabase)
    .WaitFor(api)
    .WaitFor(bff);

// A dedicated browser-test BFF uses the same server-side session store, but forces
// Secure cookies while the existing HTTP smoke clients keep Development/SameAsRequest.
// Its distinct resource name keeps the Python crash test's primary-BFF container filter stable.
builder.AddDockerfile("authgateway-browser-bff", "../AuthGateway.Poc.Bff")
    .WithHttpEndpoint(port: 7006, targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("Bff__ForceSecureCookies", "true")
    .WithEnvironment("Oidc__Authority", "http://localhost:7001/")
    // The primary issuer has a 50-second successful refresh-response delay injected
    // for the separate crash-recovery smoke. Keep the browser proof's public redirect
    // on the primary, but send its server-to-server discovery/token calls to the
    // shared-state replica, which has no artificial delay.
    .WithEnvironment("Oidc__BackchannelAuthority", "http://authgateway-poc-api-replica:8080/")
    .WithEnvironment("Oidc__PublicOrigin", "http://localhost:7006")
    .WithEnvironment("Oidc__ClientSecret", "poc-bff-secret")
    .WithEnvironment("Oidc__EnableRefreshTokens", "true")
    .WithReference(bffDatabase)
    .WaitFor(bffDatabase)
    .WaitFor(api)
    .WaitFor(bff);

builder.Build().Run();
