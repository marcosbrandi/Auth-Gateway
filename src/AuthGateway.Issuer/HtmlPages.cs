using System.Net;
using Microsoft.AspNetCore.Antiforgery;

namespace AuthGateway.Issuer;

/// <summary>Minimal hosted pages, English only, no custom JavaScript.</summary>
public static class HtmlPages
{
    private static string Page(string title, string body) => $$"""
        <!doctype html>
        <html lang="en">
        <head><meta charset="utf-8"><title>{{WebUtility.HtmlEncode(title)}} - Auth-Gateway</title></head>
        <body>
          <main>
        {{body}}
          </main>
        </body>
        </html>
        """;

    private static string AntiforgeryField(HttpContext context)
    {
        var antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();
        var tokens = antiforgery.GetAndStoreTokens(context);
        return $"""<input type="hidden" name="{tokens.FormFieldName}" value="{WebUtility.HtmlEncode(tokens.RequestToken)}">""";
    }

    public static IResult SignIn(
        HttpContext context, string? returnUrl, bool developmentAccount,
        string? error = null,
        IReadOnlyList<(string Key, string DisplayName)>? providers = null)
    {
        var errorHtml = error is null ? string.Empty : $"<p role=\"alert\">{WebUtility.HtmlEncode(error)}</p>";
        var providerForms = string.Join("", (providers ?? []).Select(provider => $$"""
                <form method="post" action="/login/provider">
                  {{AntiforgeryField(context)}}
                  <input type="hidden" name="provider" value="{{WebUtility.HtmlEncode(provider.Key)}}">
                  <input type="hidden" name="returnUrl" value="{{WebUtility.HtmlEncode(returnUrl ?? "/")}}">
                  <button type="submit">Continue with {{WebUtility.HtmlEncode(provider.DisplayName)}}</button>
                </form>
            """));
        if (!developmentAccount && string.IsNullOrEmpty(providerForms))
        {
            return Results.Content(Page("Sign in", $$"""
                    <h1>Sign in</h1>
                    {{errorHtml}}
                    <p>No sign-in providers are enabled yet.</p>
                """), "text/html; charset=utf-8");
        }
        var developmentForm = developmentAccount ? $$"""
                <form method="post" action="/login">
                  {{AntiforgeryField(context)}}
                  <input type="hidden" name="returnUrl" value="{{WebUtility.HtmlEncode(returnUrl ?? "/")}}">
                  <label>Username <input name="username" autocomplete="username" required></label>
                  <label>Password <input name="password" type="password" autocomplete="current-password" required></label>
                  <button type="submit">Sign in</button>
                </form>
                <p>Development account only.</p>
            """ : string.Empty;
        return Results.Content(Page("Sign in", $$"""
                <h1>Sign in</h1>
                {{errorHtml}}
                {{providerForms}}
                {{developmentForm}}
            """), "text/html; charset=utf-8");
    }

    public static IResult Consent(HttpContext context, string clientDisplayName, IReadOnlyList<string> sensitiveScopes, string returnUrl)
    {
        var scopes = string.Join("", sensitiveScopes.Select(scope =>
            $"<li>{WebUtility.HtmlEncode(DescribeScope(scope))}</li>"));
        return Results.Content(Page("Consent", $$"""
                <h1>Consent</h1>
                <p><strong>{{WebUtility.HtmlEncode(clientDisplayName)}}</strong> is asking for additional access:</p>
                <ul>{{scopes}}</ul>
                <form method="post" action="/consent">
                  {{AntiforgeryField(context)}}
                  <input type="hidden" name="returnUrl" value="{{WebUtility.HtmlEncode(returnUrl)}}">
                  <button type="submit" name="decision" value="approve">Approve</button>
                  <button type="submit" name="decision" value="deny">Deny</button>
                </form>
            """), "text/html; charset=utf-8");
    }

    public static IResult SignOutConfirmation(
        HttpContext context, string? clientId, string? postLogoutRedirectUri, string? state, string? idTokenHint)
    {
        string Hidden(string name, string? value) => value is null
            ? string.Empty
            : $"""<input type="hidden" name="{name}" value="{WebUtility.HtmlEncode(value)}">""";
        return Results.Content(Page("Sign out", $$"""
                <h1>Sign out</h1>
                <form method="post" action="/connect/logout">
                  {{AntiforgeryField(context)}}
                  {{Hidden("client_id", clientId)}}
                  {{Hidden("post_logout_redirect_uri", postLogoutRedirectUri)}}
                  {{Hidden("state", state)}}
                  {{Hidden("id_token_hint", idTokenHint)}}
                  <label><input type="radio" name="scope" value="app" checked> Sign out of this app only</label>
                  <label><input type="radio" name="scope" value="everywhere"> Sign out everywhere</label>
                  <button type="submit">Sign out</button>
                </form>
            """), "text/html; charset=utf-8");
    }

    public static IResult SignedOut() => Results.Content(Page("Signed out", """
            <h1>Signed out</h1>
            <p>You have been signed out.</p>
        """), "text/html; charset=utf-8");

    private static string DescribeScope(string scope) => scope switch
    {
        "offline_access" => "Offline access: keep access while you are away (refresh tokens).",
        _ => scope
    };
}
