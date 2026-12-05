using Microsoft.EntityFrameworkCore;

namespace AuthGateway.Poc.Api.Data;

public sealed class PocDbContext(DbContextOptions<PocDbContext> options)
    : DbContext(options)
{
}
