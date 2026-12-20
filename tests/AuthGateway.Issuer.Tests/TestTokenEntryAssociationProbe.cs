using Microsoft.AspNetCore.Http;
using OpenIddict.Server;

namespace AuthGateway.Issuer.Tests;

public sealed class TestTokenEntryAssociationProbe(IHttpContextAccessor accessor) :
    IOpenIddictServerHandler<OpenIddictServerEvents.GenerateTokenContext>
{
    public ValueTask HandleAsync(OpenIddictServerEvents.GenerateTokenContext context)
    {
        if (accessor.HttpContext?.Request.Headers["X-Test-Fail-Token-Association"].ToString() == "true")
            throw new InvalidOperationException("Injected token association persistence failure.");
        return ValueTask.CompletedTask;
    }
}
