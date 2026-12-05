namespace AuthGateway.Poc.Bff;

/// <summary>
/// Development-only routing adapter: keep the public OIDC issuer in browser-facing
/// metadata while directing BFF backchannel HTTP calls to the API container DNS name.
/// </summary>
public sealed class IssuerAuthorityRewriteHandler : DelegatingHandler
{
    private readonly Uri _publicAuthority;
    private readonly Uri _backchannelAuthority;

    public IssuerAuthorityRewriteHandler(string publicAuthority, string backchannelAuthority)
    {
        _publicAuthority = new Uri(publicAuthority, UriKind.Absolute);
        _backchannelAuthority = new Uri(backchannelAuthority, UriKind.Absolute);

        if (_publicAuthority.Scheme != _backchannelAuthority.Scheme)
        {
            throw new ArgumentException("The public and internal OIDC authorities must use the same scheme.");
        }
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.RequestUri is { IsAbsoluteUri: true } requestUri &&
            string.Equals(
                requestUri.GetLeftPart(UriPartial.Authority),
                _publicAuthority.GetLeftPart(UriPartial.Authority),
                StringComparison.OrdinalIgnoreCase))
        {
            var builder = new UriBuilder(requestUri)
            {
                Host = _backchannelAuthority.Host,
                Port = _backchannelAuthority.IsDefaultPort ? -1 : _backchannelAuthority.Port
            };

            request.RequestUri = builder.Uri;

            // Keep the HTTP Host header aligned with the public issuer. OpenIddict
            // uses the incoming request host when publishing endpoint URLs.
            request.Headers.Host = _publicAuthority.Authority;
        }

        return base.SendAsync(request, cancellationToken);
    }
}
