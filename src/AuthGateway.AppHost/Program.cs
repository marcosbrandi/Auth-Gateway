// Development only, localhost only: this AppHost runs the issuer in
// Development with development certificates and automatic Development migrations. Do not expose
// port 7001 beyond loopback or reuse this topology outside local development.
var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddPostgres("postgres")
    .WithDataVolume()
    .AddDatabase("auth-gateway-db");

builder.AddDockerfile("issuer", "../..", "src/AuthGateway.Issuer/Dockerfile")
    .WithReference(database)
    .WaitFor(database)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("ASPNETCORE_URLS", "http://+:8080")
    .WithEnvironment("Issuer__Uri", "http://localhost:7001/")
    .WithHttpEndpoint(port: 7001, targetPort: 8080, name: "http");

builder.Build().Run();
