using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AuthGateway.Infrastructure;

/// <summary>
/// Design-time factory used only to scaffold migrations. The connection
/// string is a placeholder that is never connected to during scaffolding;
/// real connection strings come from configuration at runtime.
/// </summary>
public sealed class AuthGatewayDbContextFactory : IDesignTimeDbContextFactory<AuthGatewayDbContext>
{
    public AuthGatewayDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AuthGatewayDbContext>()
            .UseNpgsql("Host=localhost;Database=auth-gateway-design-time;Username=design-time;Password=design-time")
            .UseOpenIddict()
            .Options;
        return new AuthGatewayDbContext(options);
    }
}
