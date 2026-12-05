var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume();

postgres.AddDatabase("authgateway-poc");

builder.AddDockerfile("authgateway-poc-api", "../AuthGateway.Poc.Api")
    .WithHttpEndpoint(targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live");

builder.Build().Run();
