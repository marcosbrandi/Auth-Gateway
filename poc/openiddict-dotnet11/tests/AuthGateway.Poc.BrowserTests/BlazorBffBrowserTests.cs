using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AuthGateway.Poc.BrowserTests;

[TestClass]
public sealed class BlazorBffBrowserTests
{
    [TestMethod]
    public async Task Chromium_BlazorWasmUsesHttpOnlyCookieAndAntiforgeryWithoutCustomJavaScript()
    {
        var baseUrl = Environment.GetEnvironmentVariable("AUTHGATEWAY_BFF_BROWSER_BASE_URL")
            ?? "http://localhost:7006";
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true
        });
        var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        var bffResponseBodies = new ConcurrentBag<string>();
        var sessionCookieHeaders = new ConcurrentBag<string>();
        var browserRequests = new ConcurrentBag<string>();
        var browserCallbackUris = new ConcurrentBag<string>();
        var browserResponses = new ConcurrentBag<string>();
        var browserFailures = new ConcurrentBag<string>();

        page.Request += (_, request) =>
        {
            browserRequests.Add(DescribeUrl(request.Url));
            var requestUri = new Uri(request.Url);
            if (requestUri.AbsolutePath == "/connect/authorize" &&
                requestUri.Query.Length > 1)
            {
                var query = System.Web.HttpUtility.ParseQueryString(requestUri.Query);
                var callbackUri = query["redirect_uri"];
                if (!string.IsNullOrWhiteSpace(callbackUri))
                {
                    browserCallbackUris.Add(callbackUri);
                }
            }
        };
        page.Response += (_, response) =>
            browserResponses.Add($"{(int)response.Status} {DescribeUrl(response.Url)}");
        page.RequestFailed += (_, request) =>
            browserFailures.Add($"{DescribeUrl(request.Url)}: {request.Failure}");
        page.PageError += (_, error) => browserFailures.Add($"Page error: {error}");
        page.Console += (_, message) =>
        {
            if (message.Type == "error")
            {
                browserFailures.Add($"Console error: {message.Text}");
            }
        };
        page.Response += async (_, response) =>
        {
            if (!response.Url.StartsWith(baseUrl, StringComparison.Ordinal))
            {
                return;
            }

            var path = new Uri(response.Url).AbsolutePath;
            if (path.StartsWith("/bff/", StringComparison.Ordinal))
            {
                try
                {
                    bffResponseBodies.Add(await response.TextAsync());
                }
                catch
                {
                    // Empty/aborted responses are not part of the BFF DTO contract.
                }
            }

            if (path == "/signin-oidc")
            {
                var headers = await response.AllHeadersAsync();
                if (headers.TryGetValue("set-cookie", out var setCookie) &&
                    setCookie.Contains("rockpedia-bff.session=", StringComparison.Ordinal))
                {
                    sessionCookieHeaders.Add(setCookie);
                }
            }
        };

        await page.GotoAsync(baseUrl);
        await page.GetByRole(AriaRole.Heading, new()
        {
            Name = "Auth-Gateway Blazor WebAssembly BFF proof"
        }).WaitForAsync();

        await page.GetByRole(AriaRole.Link, new() { Name = "Sign in" }).ClickAsync();
        await page.GetByLabel("Username").FillAsync("poc-user");
        await page.GetByLabel("Password").FillAsync("poc-password");
        await page.GetByRole(AriaRole.Button, new() { Name = "Sign in" }).ClickAsync();

        try
        {
            await page.GetByText("Authenticated as POC User", new() { Exact = true })
                .WaitForAsync(new() { Timeout = 30_000 });
        }
        catch (TimeoutException)
        {
            var currentPath = DescribeUrl(page.Url);
            var bodyText = await page.Locator("body").InnerTextAsync(new() { Timeout = 5_000 });
            var documentOrigin = await page.EvaluateAsync<string>("() => JSON.stringify({ origin: location.origin, url: location.href, referrer: document.referrer, topOrigin: window.top?.location.origin })");
            Console.WriteLine($"Browser login diagnostic: URL={currentPath}");
            Console.WriteLine($"Browser login diagnostic: document={documentOrigin}");
            Console.WriteLine($"Browser login diagnostic: body={bodyText}");
            Console.WriteLine($"Browser login diagnostic: requests={string.Join(" | ", browserRequests)}");
            Console.WriteLine($"Browser login diagnostic: callbackUris={string.Join(" | ", browserCallbackUris)}");
            Console.WriteLine($"Browser login diagnostic: responses={string.Join(" | ", browserResponses)}");
            Console.WriteLine($"Browser login diagnostic: failures={string.Join(" | ", browserFailures)}");
            Console.WriteLine($"Browser login diagnostic: mainFrame={DescribeUrl(page.MainFrame.Url)}");
            throw;
        }

        var finalUri = new Uri(page.Url);
        Assert.AreEqual(new Uri(baseUrl).GetLeftPart(UriPartial.Authority),
            finalUri.GetLeftPart(UriPartial.Authority),
            "After the OIDC callback the browser must return to the same-origin Blazor application.");
        Assert.AreEqual("/", finalUri.AbsolutePath);
        Assert.AreEqual(string.Empty, finalUri.Query);

        Assert.IsTrue(browserCallbackUris.Contains("http://localhost:7006/signin-oidc"),
            "The authorization request must return to the same browser BFF instance that initiated login.");

        Assert.IsTrue(browserRequests.Any(url =>
        {
            var uri = new Uri(url);
            return uri.Host == "localhost" && uri.Port == 7001 && uri.AbsolutePath == "/connect/authorize";
        }), "The browser authorization redirect must reach the primary issuer.");
        Assert.IsFalse(browserRequests.Any(url =>
        {
            var uri = new Uri(url);
            return uri.Host == "localhost" && uri.Port == 7005 && uri.AbsolutePath == "/connect/authorize";
        }), "The browser authorization redirect must not reach the issuer replica.");

        var cookies = await context.CookiesAsync([baseUrl]);
        var sessionCookie = cookies.Single(cookie => cookie.Name == "rockpedia-bff.session");
        Assert.IsTrue(sessionCookie.HttpOnly, "The BFF session cookie must be HttpOnly.");
        Assert.IsTrue(sessionCookie.Secure, "The BFF session cookie must be Secure.");
        Assert.AreEqual(SameSiteAttribute.Lax, sessionCookie.SameSite);
        Assert.IsFalse(sessionCookie.Value.Contains("eyJ", StringComparison.Ordinal),
            "The browser cookie must be an opaque session handle, not a JWT.");

        var setCookieHeader = sessionCookieHeaders.FirstOrDefault();
        Assert.IsNotNull(setCookieHeader, "The OIDC callback must issue the BFF session cookie.");
        Assert.IsTrue(setCookieHeader.Contains("httponly", StringComparison.OrdinalIgnoreCase));
        Assert.IsTrue(setCookieHeader.Contains("secure", StringComparison.OrdinalIgnoreCase));
        Assert.IsTrue(setCookieHeader.Contains("samesite=lax", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(setCookieHeader.Contains("domain=", StringComparison.OrdinalIgnoreCase),
            "The BFF session cookie must remain host-only.");

        var browserStorageEntries = await page.EvaluateAsync<int>(
            "() => localStorage.length + sessionStorage.length");
        Assert.AreEqual(0, browserStorageEntries,
            "The BFF client must not persist tokens or session state in browser storage.");

        await page.GetByRole(AriaRole.Button, new() { Name = "Test missing-CSRF rejection" }).ClickAsync();
        try
        {
            await page.GetByText("Missing-CSRF logout rejected: HTTP 400.", new() { Exact = true })
                .WaitForAsync(new() { Timeout = 10_000 });
        }
        catch (TimeoutException)
        {
            Console.WriteLine($"Browser CSRF diagnostic: URL={DescribeUrl(page.Url)}");
            Console.WriteLine($"Browser CSRF diagnostic: body={await page.Locator("body").InnerTextAsync()}");
            Console.WriteLine($"Browser CSRF diagnostic: button={await page.GetByRole(AriaRole.Button, new() { Name = "Test missing-CSRF rejection" }).EvaluateAsync<string>("element => element.outerHTML")}");
            Console.WriteLine($"Browser CSRF diagnostic: app={await page.Locator("#app").EvaluateAsync<string>("element => element.innerHTML")}");
            Console.WriteLine($"Browser CSRF diagnostic: blazor={await page.EvaluateAsync<string>("() => JSON.stringify({ blazor: typeof Blazor, dotnet: typeof DotNet, wasm: typeof WebAssembly, ready: document.readyState })")}");
            Console.WriteLine($"Browser CSRF diagnostic: requests={string.Join(" | ", browserRequests)}");
            Console.WriteLine($"Browser CSRF diagnostic: responses={string.Join(" | ", browserResponses)}");
            Console.WriteLine($"Browser CSRF diagnostic: failures={string.Join(" | ", browserFailures)}");
            throw;
        }
        Assert.IsTrue(await page.GetByText("Authenticated as POC User", new() { Exact = true }).IsVisibleAsync(),
            "A rejected unsafe request must not mutate the authenticated session.");

        await page.GetByRole(AriaRole.Button, new() { Name = "Refresh session" }).ClickAsync();
        try
        {
            await page.GetByText("Refresh completed successfully.", new() { Exact = true })
                .WaitForAsync(new() { Timeout = 30_000 });
        }
        catch (TimeoutException)
        {
            Console.WriteLine($"Browser refresh diagnostic: URL={DescribeUrl(page.Url)}");
            Console.WriteLine($"Browser refresh diagnostic: body={await page.Locator("body").InnerTextAsync()}");
            Console.WriteLine($"Browser refresh diagnostic: requests={string.Join(" | ", browserRequests)}");
            Console.WriteLine($"Browser refresh diagnostic: responses={string.Join(" | ", browserResponses)}");
            Console.WriteLine($"Browser refresh diagnostic: failures={string.Join(" | ", browserFailures)}");
            Console.WriteLine($"Browser refresh diagnostic: bffResponses={string.Join(" | ", bffResponseBodies)}");
            throw;
        }

        var renewedCookies = await context.CookiesAsync([baseUrl]);
        var renewedCookie = renewedCookies.Single(cookie => cookie.Name == "rockpedia-bff.session");
        Assert.IsTrue(renewedCookie.HttpOnly, "The renewed BFF session cookie must remain HttpOnly.");
        Assert.IsTrue(renewedCookie.Secure, "The renewed BFF session cookie must remain Secure.");
        Assert.AreEqual(SameSiteAttribute.Lax, renewedCookie.SameSite);
        Assert.IsFalse(renewedCookie.Value.Contains("eyJ", StringComparison.Ordinal),
            "The renewed browser cookie must remain an opaque session handle, not a JWT.");

        // The cookie bytes themselves are not comparable across re-issuance: the
        // ASP.NET Core cookie handler Data-Protection-protects the server-side
        // session key with a random IV on every issuance, so the same opaque
        // handle produces different cookie values. Prove instead that the
        // ORIGINAL cookie still authenticates after refresh, i.e. refresh
        // renewed the same server-side session instead of replacing it.
        using var httpClient = new HttpClient();
        using var originalCookieRequest = new HttpRequestMessage(
            HttpMethod.Get,
            new Uri(new Uri(baseUrl), "/bff/browser/session"));
        originalCookieRequest.Headers.Add(
            "Cookie",
            $"rockpedia-bff.session={sessionCookie.Value}");
        using var originalCookieResponse = await httpClient.SendAsync(originalCookieRequest);
        Assert.IsTrue(originalCookieResponse.IsSuccessStatusCode,
            "The original session cookie must still be accepted after refresh.");
        var originalCookieBody = await originalCookieResponse.Content.ReadAsStringAsync();
        Assert.IsTrue(
            originalCookieBody.Contains("\"authenticated\":true", StringComparison.Ordinal),
            "Refresh must renew the same opaque server-side session handle: " +
            "the original cookie must still resolve to the authenticated session.");

        await page.ReloadAsync();
        await page.GetByText("Authenticated as POC User", new() { Exact = true })
            .WaitForAsync(new() { Timeout = 15_000 });

        await page.GetByRole(AriaRole.Button, new() { Name = "Sign out" }).ClickAsync();
        await page.GetByText("Not signed in", new() { Exact = true })
            .WaitForAsync(new() { Timeout = 15_000 });

        var afterLogoutCookies = await context.CookiesAsync([baseUrl]);
        Assert.IsFalse(afterLogoutCookies.Any(cookie => cookie.Name == "rockpedia-bff.session"),
            "Local logout must clear the browser's BFF session cookie.");

        Assert.IsFalse(browserRequests.Any(url => new Uri(url).AbsolutePath == "/connect/token"),
            "The browser must never call the OIDC token endpoint.");
        foreach (var body in bffResponseBodies)
        {
            Assert.IsFalse(body.Contains("access_token", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(body.Contains("refresh_token", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(body.Contains("id_token", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(Regex.IsMatch(body, @"eyJ[A-Za-z0-9_-]{12,}\.[A-Za-z0-9_-]{12,}"),
                "No JWT may be exposed in a BFF response.");
        }

        await context.CloseAsync();
    }
    private static string DescribeUrl(string value)
    {
        var uri = new Uri(value);
        return $"{uri.GetLeftPart(UriPartial.Authority)}{uri.AbsolutePath}";
    }
}
