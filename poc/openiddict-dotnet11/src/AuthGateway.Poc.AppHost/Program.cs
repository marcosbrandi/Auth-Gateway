var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume();

var database = postgres.AddDatabase("authgateway-poc");

builder.AddDockerfile("authgateway-poc-api", "../AuthGateway.Poc.Api")
    .WithHttpEndpoint(port: 7001, targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("OpenIddict__Issuer", "http://localhost:7001/")
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();
