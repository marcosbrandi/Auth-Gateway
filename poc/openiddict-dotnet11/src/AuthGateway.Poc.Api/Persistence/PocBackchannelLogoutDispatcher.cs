using System.Net;
using AuthGateway.Poc.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace AuthGateway.Poc.Api.Persistence;

public static class PocBackchannelLogoutOutboxStates
{
    public const string Pending = "pending";
    public const string Processing = "processing";
    public const string Delivered = "delivered";
    public const string Failed = "failed";
    public const string Expired = "expired";
}

public sealed class PocBackchannelLogoutDispatcher(
    IServiceScopeFactory scopeFactory,
    IHttpClientFactory httpClientFactory,
    TimeProvider timeProvider,
    IConfiguration configuration,
    PocBackchannelLogoutAckState acknowledgementState,
    PocBackchannelLogoutDispatchState dispatchState,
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

        await ExpireStaleDeliveriesAsync(database, now, cancellationToken);

        var eligible = database.BackchannelLogoutOutbox.Where(record =>
            record.ExpiresAt > now &&
            ((record.Status == PocBackchannelLogoutOutboxStates.Pending &&
              record.NextAttemptAt <= now) ||
             (record.Status == PocBackchannelLogoutOutboxStates.Processing &&
              record.LeaseExpiresAt <= now)));

        var id = await eligible
            .OrderBy(record => record.NextAttemptAt)
            .Select(record => record.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (id == Guid.Empty)
        {
            return false;
        }

        var leaseId = Guid.NewGuid();
        var claimed = await database.BackchannelLogoutOutbox
            .Where(record => record.Id == id &&
                record.ExpiresAt > now &&
                ((record.Status == PocBackchannelLogoutOutboxStates.Pending &&
                  record.NextAttemptAt <= now) ||
                 (record.Status == PocBackchannelLogoutOutboxStates.Processing &&
                  record.LeaseExpiresAt <= now)))
            .ExecuteUpdateAsync(update => update
                .SetProperty(record => record.Status, PocBackchannelLogoutOutboxStates.Processing)
                .SetProperty(record => record.LeaseExpiresAt, now.Add(DeliveryLease))
                .SetProperty(record => record.LeaseId, (Guid?)leaseId)
                .SetProperty(record => record.Attempts, record => record.Attempts + 1),
                cancellationToken);

        if (claimed == 0)
        {
            return true;
        }

        var delivery = await database.BackchannelLogoutOutbox
            .AsNoTracking()
            .SingleAsync(record => record.Id == id && record.LeaseId == leaseId, cancellationToken);

        try
        {
            if (delivery.Attempts == 1)
            {
                var dispatchDelayMilliseconds =
                    configuration.GetValue<int>("BackchannelLogout:DispatchDelayMilliseconds");
                if (dispatchDelayMilliseconds > 0)
                {
                    dispatchState.Begin();
                    try
                    {
                        await Task.Delay(
                            TimeSpan.FromMilliseconds(dispatchDelayMilliseconds),
                            cancellationToken);
                    }
                    finally
                    {
                        dispatchState.End();
                    }
                }
            }

            using var content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["logout_token"] = delivery.LogoutToken
            });
            using var response = await httpClientFactory
                .CreateClient("backchannel-logout")
                .PostAsync(delivery.Endpoint, content, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                if (delivery.Attempts == 1)
                {
                    var delayMilliseconds = configuration.GetValue<int>("BackchannelLogout:AckDelayMilliseconds");
                    if (delayMilliseconds > 0)
                    {
                        acknowledgementState.Begin();
                        try
                        {
                            await Task.Delay(TimeSpan.FromMilliseconds(delayMilliseconds), cancellationToken);
                        }
                        finally
                        {
                            acknowledgementState.End();
                        }
                    }
                }

                await MarkDeliveredAsync(database, id, leaseId, timeProvider.GetUtcNow(), cancellationToken);
            }
            else if (response.StatusCode == HttpStatusCode.RequestTimeout ||
                     response.StatusCode == HttpStatusCode.TooManyRequests ||
                     (int)response.StatusCode >= 500)
            {
                await ScheduleRetryAsync(
                    database,
                    id,
                    leaseId,
                    delivery.Attempts,
                    delivery.ExpiresAt,
                    $"http-{(int)response.StatusCode}",
                    timeProvider.GetUtcNow(),
                    cancellationToken);
            }
            else
            {
                await MarkFailedAsync(
                    database,
                    id,
                    leaseId,
                    $"http-{(int)response.StatusCode}",
                    cancellationToken);
            }
        }
        catch (Exception exception) when (
            (exception is HttpRequestException or TaskCanceledException) &&
            !cancellationToken.IsCancellationRequested)
        {
            await ScheduleRetryAsync(
                database,
                id,
                leaseId,
                delivery.Attempts,
                delivery.ExpiresAt,
                exception.GetType().Name,
                timeProvider.GetUtcNow(),
                cancellationToken);
        }

        return true;
    }

    private static async Task MarkDeliveredAsync(
        PocDbContext database,
        Guid id,
        Guid leaseId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await database.BackchannelLogoutOutbox
            .Where(record => record.Id == id && record.LeaseId == leaseId)
            .ExecuteUpdateAsync(update => update
                .SetProperty(record => record.Status, PocBackchannelLogoutOutboxStates.Delivered)
                .SetProperty(record => record.DeliveredAt, now)
                .SetProperty(record => record.LeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(record => record.LeaseId, (Guid?)null)
                .SetProperty(record => record.LastError, (string?)null),
                cancellationToken);
    }

    private static async Task ScheduleRetryAsync(
        PocDbContext database,
        Guid id,
        Guid leaseId,
        int attempts,
        DateTimeOffset expiresAt,
        string failure,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var delaySeconds = attempts switch
        {
            1 => 5,
            2 => 10,
            3 => 20,
            _ => 30
        };
        var nextAttemptAt = now.AddSeconds(delaySeconds);
        var expired = nextAttemptAt >= expiresAt;

        await database.BackchannelLogoutOutbox
            .Where(record => record.Id == id && record.LeaseId == leaseId)
            .ExecuteUpdateAsync(update => update
                .SetProperty(record => record.Status,
                    expired ? PocBackchannelLogoutOutboxStates.Expired : PocBackchannelLogoutOutboxStates.Pending)
                .SetProperty(record => record.NextAttemptAt, nextAttemptAt)
                .SetProperty(record => record.LeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(record => record.LeaseId, (Guid?)null)
                .SetProperty(record => record.LastError,
                    expired ? "logout-token-expired" : failure),
                cancellationToken);
    }

    private static Task<int> ExpireStaleDeliveriesAsync(
        PocDbContext database,
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        database.BackchannelLogoutOutbox
            .Where(record =>
                record.ExpiresAt <= now &&
                (record.Status == PocBackchannelLogoutOutboxStates.Pending ||
                 record.Status == PocBackchannelLogoutOutboxStates.Processing))
            .ExecuteUpdateAsync(update => update
                .SetProperty(record => record.Status, PocBackchannelLogoutOutboxStates.Expired)
                .SetProperty(record => record.LeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(record => record.LeaseId, (Guid?)null)
                .SetProperty(record => record.LastError, "logout-token-expired"),
                cancellationToken);

    private static Task<int> MarkFailedAsync(
        PocDbContext database,
        Guid id,
        Guid leaseId,
        string failure,
        CancellationToken cancellationToken) =>
        database.BackchannelLogoutOutbox
            .Where(record => record.Id == id && record.LeaseId == leaseId)
            .ExecuteUpdateAsync(update => update
                .SetProperty(record => record.Status, PocBackchannelLogoutOutboxStates.Failed)
                .SetProperty(record => record.LeaseExpiresAt, (DateTimeOffset?)null)
                .SetProperty(record => record.LeaseId, (Guid?)null)
                .SetProperty(record => record.LastError, failure),
                cancellationToken);
}
