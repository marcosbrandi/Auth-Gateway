using AuthGateway.Bff.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace AuthGateway.Bff.PostgreSql.Tests;

internal static class PostgreSqlTestDatabase
{
    public static async Task EnsureTablesCreatedInCurrentSchemaAsync(
        AuthGatewayBffDbContext db,
        CancellationToken cancellationToken = default)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "SELECT to_regclass('bff_sessions') IS NOT NULL";
            var sessionTableExists = (bool)(await command.ExecuteScalarAsync(cancellationToken) ?? false);

            if (!sessionTableExists)
            {
                await db.GetService<IRelationalDatabaseCreator>()
                    .CreateTablesAsync(cancellationToken);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
