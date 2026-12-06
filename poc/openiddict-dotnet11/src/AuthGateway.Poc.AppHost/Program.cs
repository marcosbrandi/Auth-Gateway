var builder = DistributedApplication.CreateBuilder(args);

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
    .WithEnvironment("BackchannelLogout__AckDelayMilliseconds", "50000")
    .WithEnvironment("Poc__RefreshResponseDelayMilliseconds", "50000")
    .WithEnvironment("BackchannelLogout__Clients__rockpedia-bff-poc",
        "http://authgateway-poc-bff:8080/bff/backchannel-logout")
    .WithReference(database)
    .WaitFor(database);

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
    .WithEnvironment("Oidc__BackchannelAuthority", "http://authgateway-poc-api:8080/")
    .WithEnvironment("Oidc__ClientSecret", "poc-bff-secret")
    .WithEnvironment("Oidc__EnableRefreshTokens", "true")
    .WithReference(bffDatabase)
    .WaitFor(bffDatabase)
    .WaitFor(api)
    .WaitFor(bff);

builder.Build().Run();
