using System.Net;
using AuthGateway.Poc.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace AuthGateway.Poc.Api.Persistence;

public static class PocBackchannelLogoutOutboxStates
{
    public const string Pending = "pending";
    public const string Processing = "processing";
    public const string Delivered = "delivered";
}

public sealed class PocBackchannelLogoutDispatcher(
    IServiceScopeFactory scopeFactory,
    IHttpClientFactory httpClientFactory,
    TimeProvider timeProvider,
    ILogger<PocBackchannelLogoutDispatcher> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan DeliveryLease = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var processed = await ProcessNextAsync(stoppingToken);
                if (!processed)
                {
                    await Task.Delay(PollInterval, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "The BCL outbox dispatcher encountered an unexpected error.");
                await Task.Delay(PollInterval, stoppingToken);
            }
        }
    }

    private async Task<bool> ProcessNextAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<PocDbContext>();
        var now = timeProvider.GetUtcNow();

        var eligible = database.BackchannelLogoutOutbox.Where(record =>
            (record.Status == PocBackchannelLogoutOutboxStates.Pending &&
             record.NextAttemptAt <= now) ||
            (record.Status == PocBackchannelLogoutOutboxStates.Processing &&
             record.LeaseExpiresAt <= now));

        var id = await eligible
            .OrderBy(record => record.NextAttemptAt)
            .Select(record => record.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (id == Guid.Empty)
        {
            return false;
        }

        var claimed = await database.BackchannelLogoutOutbox
            .Where(record => record.Id == id &&
                ((record.Status == PocBackchannelLogoutOutboxStates.Pending &&
                  record.NextAttemptAt <= now) ||
                 (record.Status == PocBackchannelLogoutOutboxStates.Processing &&
                  record.LeaseExpiresAt <= now)))
            .ExecuteUpdateAsync(update => update
                .SetProperty(record => record.Status, PocBackchannelLogoutOutboxStates.Processing)
                .SetProperty(record => record.LeaseExpiresAt, now.Add(DeliveryLease))
                .SetProperty(record => record.Attempts, record => record.Attempts + 1),
                cancellationToken);

        if (claimed == 0)
        {
            return true;
        }

        var delivery = await database.BackchannelLogoutOutbox
            .AsNoTracking()
            .SingleAsync(record => record.Id == id, cancellationToken);

        try
        {
            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["logout_token"] = delivery.LogoutToken
            });
            using var response = await httpClientFactory
                .CreateClient("backchannel-logout")
                .PostAsync(delivery.Endpoint, content, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                await MarkDeliveredAsync(database, id, timeProvider.GetUtcNow(), cancellationToken);
            }
            else
            {
                await ScheduleRetryAsync(
                    database,
                    id,
                    delivery.Attempts + 1,
                    $"http-{(int)response.StatusCode}",
                    timeProvider.GetUtcNow(),
                    cancellationToken);
            }
        }
        catch (Exception exception) when (
            exception is HttpRequestException or TaskCanceledException &&
            !cancellationToken.IsCancellationRequested)
        {
            await ScheduleRetryAsync(
                database,
                id,
                delivery.Attempts + 1,
                exception.GetType().Name,
                timeProvider.GetUtcNow(),
                cancellationToken);
        }

        return true;
    }

    private static async Task MarkDeliveredAsync(
        PocDbContext database,
        Guid id,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await database.BackchannelLogoutOutbox
            .Where(record => record.Id == id)
            .ExecuteUpdateAsync(update => update
                .SetProperty(record => record.Status, PocBackchannelLogoutOutboxStates.Delivered)
                .SetProperty(record => record.DeliveredAt, now)
                .SetProperty(record => record.LeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(record => record.LastError, (string?)null),
                cancellationToken);
    }

    private static async Task ScheduleRetryAsync(
        PocDbContext database,
        Guid id,
        int attempts,
        string failure,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var delaySeconds = Math.Min(3600d, 5d * Math.Pow(2d, Math.Min(attempts, 9)));
        await database.BackchannelLogoutOutbox
            .Where(record => record.Id == id)
            .ExecuteUpdateAsync(update => update
                .SetProperty(record => record.Status, PocBackchannelLogoutOutboxStates.Pending)
                .SetProperty(record => record.NextAttemptAt, now.AddSeconds(delaySeconds))
                .SetProperty(record => record.LeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(record => record.LastError, failure),
                cancellationToken);
    }
}
