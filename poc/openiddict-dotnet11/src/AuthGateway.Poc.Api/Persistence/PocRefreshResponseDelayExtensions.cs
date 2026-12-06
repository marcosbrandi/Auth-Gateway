using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;

namespace AuthGateway.Poc.Api.Persistence;

public static class PocRefreshResponseDelayExtensions
{
    public static WebApplication UsePocRefreshResponseDelay(
        this WebApplication app,
        TimeSpan delay)
    {
        if (delay <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(delay));
        }

        app.Use(async (context, next) =>
        {
            if (!HttpMethods.IsPost(context.Request.Method) ||
                !string.Equals(context.Request.Path, "/connect/token", StringComparison.Ordinal))
            {
                await next();
                return;
            }

            context.Request.EnableBuffering();
            var form = await context.Request.ReadFormAsync(context.RequestAborted);
            context.Request.Body.Position = 0;
            if (!string.Equals(form["grant_type"], "refresh_token", StringComparison.Ordinal))
            {
                await next();
                return;
            }

            var originalBody = context.Response.Body;
            await using var responseBuffer = new MemoryStream();
            context.Response.Body = responseBuffer;
            try
            {
                await next();

                if (context.Response.StatusCode is >= 200 and < 300)
                {
                    var state = context.RequestServices.GetRequiredService<PocRefreshResponseDelayState>();
                    state.MarkResponsePending();
                    try
                    {
                        // The issuer has rotated the token. Keep the response pending
                        // even if the BFF disappears, preserving the ambiguous outcome.
                        await Task.Delay(delay, CancellationToken.None);
                    }
                    finally
                    {
                        state.MarkResponseCompleted();
                    }
                }

                responseBuffer.Position = 0;
                try
                {
                    await responseBuffer.CopyToAsync(originalBody, context.RequestAborted);
                }
                catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
                {
                    // Expected when the BFF is killed while the issuer holds the response.
                }
                catch (IOException) when (context.RequestAborted.IsCancellationRequested)
                {
                    // The client socket may already be gone after the simulated process crash.
                }
            }
            finally
            {
                context.Response.Body = originalBody;
            }
        });

        return app;
    }

    public static WebApplication MapPocRefreshResponseDiagnostics(this WebApplication app)
    {
        app.MapGet("/test/refresh-response-state", (PocRefreshResponseDelayState state) =>
            Results.Json(new
            {
                refreshResponses = state.RefreshResponses,
                pendingResponses = state.PendingResponses
            }));

        return app;
    }
}
