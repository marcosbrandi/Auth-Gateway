var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume();

var database = postgres.AddDatabase("authgateway-poc");

var api = builder.AddDockerfile("authgateway-poc-api", "../AuthGateway.Poc.Api")
    .WithHttpEndpoint(port: 7001, targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("OpenIddict__Issuer", "http://localhost:7001/")
    .WithReference(database)
    .WaitFor(database);

// The public issuer remains localhost:7001 for browser redirects. The BFF uses
// the Docker DNS name only for server-to-server discovery, JWKS and token calls.
builder.AddDockerfile("authgateway-poc-bff", "../AuthGateway.Poc.Bff")
    .WithHttpEndpoint(port: 7002, targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("Oidc__Authority", "http://localhost:7001/")
    .WithEnvironment("Oidc__BackchannelAuthority", "http://authgateway-poc-api:8080/")
    .WithEnvironment("Oidc__ClientSecret", "poc-bff-secret")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
