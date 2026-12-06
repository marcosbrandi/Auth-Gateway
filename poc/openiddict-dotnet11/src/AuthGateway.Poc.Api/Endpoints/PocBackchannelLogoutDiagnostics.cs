using AuthGateway.Poc.Api.Data;
using AuthGateway.Poc.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AuthGateway.Poc.Api.Endpoints;

public static class PocBackchannelLogoutDiagnostics
{
    public static IEndpointRouteBuilder MapPocBackchannelLogoutDiagnostics(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/test/backchannel-logout-outbox-state", async (
            PocDbContext database,
            PocBackchannelLogoutAckState acknowledgementState,
            PocBackchannelLogoutDispatchState dispatchState) =>
        {
            var latest = await database.BackchannelLogoutOutbox
                .AsNoTracking()
                .OrderByDescending(record => record.CreatedAt)
                .Select(record => new
                {
                    record.TokenId,
                    record.Status,
                    record.Attempts,
                    record.DeliveredAt,
                    record.LeaseExpiresAt
                })
                .FirstOrDefaultAsync();

            return Results.Ok(new
            {
                pendingAcknowledgements = acknowledgementState.PendingAcknowledgements,
                pendingDispatches = dispatchState.PendingDispatches,
                latest
            });
        });

        return endpoints;
    }
}
