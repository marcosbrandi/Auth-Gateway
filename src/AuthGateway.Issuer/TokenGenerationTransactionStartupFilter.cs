using AuthGateway.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AuthGateway.Issuer;

public sealed class TokenGenerationTransactionStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
        app =>
        {
            app.Use(async (context, nextRequest) =>
            {
                var path = context.Request.Path;
                var transactional = path.Equals("/connect/authorize", StringComparison.OrdinalIgnoreCase) ||
                                    path.Equals("/connect/token", StringComparison.OrdinalIgnoreCase) ||
                                    path.Equals("/connect/logout", StringComparison.OrdinalIgnoreCase);
                if (!transactional)
                {
                    await nextRequest(context);
                    return;
                }
                var db = context.RequestServices.GetRequiredService<AuthGatewayDbContext>();
                if (!db.Database.IsRelational())
                {
                    await nextRequest(context);
                    return;
                }
                await using var transaction = await db.Database.BeginTransactionAsync(context.RequestAborted);
                try
                {
                    await nextRequest(context);
                    // OIDC protocol errors may intentionally persist replay/security state.
                    await transaction.CommitAsync(CancellationToken.None);
                }
                catch
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    throw;
                }
            });
            next(app);
        };
}
