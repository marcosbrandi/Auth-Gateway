using AuthGateway.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AuthGateway.Issuer;

/// <summary>
/// Runs bounded token-entry cleanup once per day. A PostgreSQL session advisory
/// lock ensures only one issuer replica performs the cleanup at a time.
/// </summary>
public sealed class TokenEntryAssociationCleanupWorker(
    IServiceScopeFactory scopeFactory,
    TokenEntryAssociationCleanupOptions options,
    TimeProvider timeProvider,
    ILogger<TokenEntryAssociationCleanupWorker> logger) : BackgroundService
{
    private const int AdvisoryLockNamespace = 1_096_040_776;
    private const int AdvisoryLockKey = 1;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Enabled)
        {
            logger.LogInformation("Token-entry cleanup is disabled by configuration.");
            return;
        }

        logger.LogInformation(
            "Token-entry cleanup is enabled. RetentionDays={RetentionDays}, AssociationBatchSize={AssociationBatchSize}, RunAtUtc={RunAtUtc}.",
            options.RetentionDays,
            options.AssociationBatchSize,
            options.RunAtUtc);

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = timeProvider.GetUtcNow();
            var nextRun = GetNextRunUtc(now, options.RunAtUtc);
            await Task.Delay(nextRun - now, stoppingToken);

            try
            {
                await RunCleanupAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "The scheduled token-entry cleanup failed. It will be retried at the next scheduled run.");
            }
        }
    }

    public static DateTimeOffset GetNextRunUtc(DateTimeOffset now, TimeSpan runAtUtc)
    {
        if (runAtUtc < TimeSpan.Zero || runAtUtc >= TimeSpan.FromDays(1))
        {
            throw new ArgumentOutOfRangeException(nameof(runAtUtc));
        }

        var utc = now.ToUniversalTime();
        var next = new DateTimeOffset(
            utc.Year, utc.Month, utc.Day,
            runAtUtc.Hours, runAtUtc.Minutes, runAtUtc.Seconds,
            TimeSpan.Zero).AddMilliseconds(runAtUtc.Milliseconds);

        return next > utc ? next : next.AddDays(1);
    }

    private async Task RunCleanupAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthGatewayDbContext>();

        if (!db.Database.IsNpgsql())
        {
            logger.LogWarning("Scheduled token-entry cleanup requires PostgreSQL; this execution was skipped.");
            return;
        }

        await db.Database.OpenConnectionAsync(cancellationToken);
        var connection = db.Database.GetDbConnection();
        var lockAcquired = false;

        try
        {
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = $"SELECT pg_try_advisory_lock({AdvisoryLockNamespace}, {AdvisoryLockKey});";
                lockAcquired = Convert.ToBoolean(await command.ExecuteScalarAsync(cancellationToken));
            }

            if (!lockAcquired)
            {
                logger.LogDebug("Another issuer replica owns the token-entry cleanup lock; this execution was skipped.");
                return;
            }

            var cleanup = scope.ServiceProvider.GetRequiredService<TokenEntryAssociationCleanupService>();
            var now = timeProvider.GetUtcNow();
            var threshold = now.AddDays(-options.RetentionDays);
            var result = await cleanup.PruneAndDeleteOrphanedAsync(
                threshold,
                options.AssociationBatchSize,
                cancellationToken);

            logger.LogInformation(
                "Scheduled token-entry cleanup finished. TokensPruned={TokensPruned}, AssociationsPruned={AssociationsPruned}, CreationDateThreshold={CreationDateThreshold}.",
                result.TokenEntriesPruned,
                result.AssociationsPruned,
                threshold);
        }
        finally
        {
            if (lockAcquired)
            {
                await using var command = connection.CreateCommand();
                command.CommandText = $"SELECT pg_advisory_unlock({AdvisoryLockNamespace}, {AdvisoryLockKey});";
                await command.ExecuteScalarAsync(CancellationToken.None);
            }

            await db.Database.CloseConnectionAsync();
        }
    }
}
