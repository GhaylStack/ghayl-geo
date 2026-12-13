using Integration.Tests.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Playwright;
using System.Text.Json;

namespace Integration.Tests.Tests.Geo;

[Collection(GhaylCollectionDefinition.Name)]
public sealed class GeoBrowserTests(GhaylWebApplicationFactory factory)
{
    public static bool HasDashboard => Directory.Exists(Environment.GetEnvironmentVariable("GEO_DASHBOARD_DIST"));

    [Fact(SkipUnless = nameof(HasDashboard), Skip = "Build dashboard and set GEO_DASHBOARD_DIST to its absolute dist directory.")]
    public async Task Offline_restart_and_double_sync_against_real_http()
    {
        var auth = new AuthHelper(factory);
        using var admin = await auth.CreateRootAdminClientAsync();
        var token = await auth.GetRootAdminTokenAsync();
        const string prefix = "/api/v1/geo";
        var initial = await admin.GetFromJsonAsync<JsonElement>(prefix + "/workspace");
        var code = Guid.NewGuid().ToString("N")[..10];
        var create = await admin.PostAsJsonAsync(prefix + "/manage", new {
            revision = initial.GetProperty("revision").GetInt64(), code, label = "مرفق", category = "Facilities",
            longitude = 58.4059, latitude = 23.588
        });
        create.EnsureSuccessStatusCode();
        var dist = Environment.GetEnvironmentVariable("GEO_DASHBOARD_DIST")!;
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        using var provider = new PhysicalFileProvider(dist);
        app.UseStaticFiles(new StaticFileOptions { FileProvider = provider });
        app.MapGet("/geo", () => Microsoft.AspNetCore.Http.Results.File(Path.Combine(dist, "index.html"), "text/html"));
        await app.StartAsync();
        using var playwright = await Playwright.CreateAsync();
        using var profile = new BrowserProfile();
        Task<IBrowserContext> StartAsync(bool offline) => playwright.Chromium.LaunchPersistentContextAsync(
            profile.Directory.FullName, new() { Headless = true, Offline = offline, ViewportSize = new() { Width = 390, Height = 844 } });
        await using var first = await StartAsync(false);
        var page = first.Pages[0];
        var origin = app.Urls.Single();
        var externalRequests = new System.Collections.Concurrent.ConcurrentBag<string>();
        using var api = factory.CreateClient();
        async Task ConfigureAsync(IPage target)
        {
            target.Request += (_, request) =>
            {
                var url = new Uri(request.Url);
                if (url.Scheme is "http" or "https" && !url.IsLoopback) externalRequests.Add(url.Host);
            };
            // Forward the browser's actual credentials and body to the in-process ASP.NET test server.
            await target.RouteAsync(origin + "/api/v1/**", async route =>
            {
                var request = route.Request;
                if (request.Url.Contains("/realtime/", StringComparison.Ordinal) || request.Url.Contains("/sse/", StringComparison.Ordinal))
                {
                    await route.AbortAsync();
                    return;
                }
                using var message = new HttpRequestMessage(new HttpMethod(request.Method), new Uri(request.Url).PathAndQuery);
                foreach (var key in new[] { "authorization", "tenant" })
                    if (request.Headers.TryGetValue(key, out var value)) message.Headers.TryAddWithoutValidation(key, value);
                if (request.PostData is string body) message.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
                using var response = await api.SendAsync(message);
                await route.FulfillAsync(new() { Status = (int)response.StatusCode, Body = await response.Content.ReadAsStringAsync(),
                    ContentType = response.Content.Headers.ContentType?.MediaType ?? "application/json" });
            });
        }
        await ConfigureAsync(page);
        await page.GotoAsync(origin + "/config.json");
        await page.EvaluateAsync(@"value => {
            localStorage.setItem('GhaylGeo.dashboard.accessToken',value);
            localStorage.setItem('GhaylGeo.dashboard.tenant','root');
            localStorage.setItem('GhaylGeo.dashboard.lng','en-US');
        }", token.AccessToken);
        await page.GotoAsync(origin + "/geo");
        await page.Locator("main input[type=search]").Last.FillAsync(code);
        await first.GrantPermissionsAsync([], new() { Origin = origin });
        (await page.EvaluateAsync<string>("async () => (await navigator.permissions.query({name: 'geolocation'})).state"))
            .ShouldBe("denied");
        await page.Locator("summary", new() { HasText = "Register asset" }).ClickAsync();
        var manual = page.Locator("input[placeholder='23.5880']");
        await manual.FillAsync("23.5");
        await page.GetByText("Show my location once", new() { Exact = true }).ClickAsync();
        await page.GetByText("Location unavailable. Check device permission.", new() { Exact = true }).WaitForAsync();
        await Assertions.Expect(manual).ToHaveValueAsync("23.5");
        await page.GetByText("Offline fieldwork", new() { Exact = true }).ClickAsync();
        var pass = Guid.NewGuid().ToString("N");
        await page.Locator("input[name=pass]").FillAsync(pass);
        await page.GetByText("Save filtered area", new() { Exact = true }).ClickAsync();
        await page.Locator("a[href='/geo-field/index.html']").ClickAsync();
        await page.Locator("#unlock").WaitForAsync();
        await page.Context.SetOfflineAsync(true);
        foreach (string note in new[] { "زيارة أولى", "زيارة ثانية" })
        {
            await page.ReloadAsync();
            await page.Locator("input").FillAsync(pass);
            await page.Locator("#open").ClickAsync();
            await page.Locator("textarea").FillAsync(note);
            await page.Locator("#queue").ClickAsync();
            await page.GetByText(note, new() { Exact = false }).WaitForAsync();
        }
        externalRequests.ShouldBeEmpty();
        (await page.EvaluateAsync<string>("() => localStorage.getItem('GhaylGeo.dashboard.field.v1')"))
            .ShouldNotContain("زيارة");
        await first.CloseAsync();
        await using var second = await StartAsync(true);
        page = second.Pages[0];
        await ConfigureAsync(page);
        await page.GotoAsync(origin + "/geo-field/index.html");
        (await page.EvaluateAsync<bool>("() => navigator.onLine")).ShouldBeFalse();
        await page.Locator("input").FillAsync(pass);
        await page.Locator("#open").ClickAsync();
        foreach (var note in new[] { "زيارة أولى", "زيارة ثانية" })
            await page.GetByText(note, new() { Exact = false }).WaitForAsync();
        externalRequests.ShouldBeEmpty();
        await second.SetOfflineAsync(false);
        await page.Locator("#sync").ClickAsync();
        await page.GetByText("Offline fieldwork", new() { Exact = true }).ClickAsync();
        for (int attempt = 0; attempt < 2; attempt++)
        {
            await page.Locator("input[name=pass]").FillAsync(pass);
            await page.GetByText("Review and sync", new() { Exact = true }).ClickAsync();
            await page.GetByText("All queued visits synced.", new() { Exact = true }).WaitForAsync();
            await Assertions.Expect(page.Locator("input[name=pass]")).ToHaveValueAsync("");
        }
        var state = await admin.GetFromJsonAsync<JsonElement>(prefix + "/workspace");
        var data = state.GetProperty("data");
        var asset = data.GetProperty("assets").EnumerateArray().Single(a => a.GetProperty("code").GetString() == code);
        data.GetProperty("inspections").EnumerateArray().Count(i => i.GetProperty("assetId").GetGuid() == asset.GetProperty("id").GetGuid()).ShouldBe(2);
        // A third queued visit cannot be attached silently after a relocation.
        await page.Locator("a[href='/geo-field/index.html']").ClickAsync();
        await page.Locator("input").FillAsync(pass);
        await page.Locator("#open").ClickAsync();
        await page.Locator("textarea").FillAsync("Pending review");
        await page.Locator("#queue").ClickAsync();
        await page.GetByText("Pending review", new() { Exact = false }).WaitForAsync();
        (await admin.PostAsJsonAsync(prefix + "/relocate", new {
            id = asset.GetProperty("id").GetGuid(), revision = state.GetProperty("revision").GetInt64(),
            longitude = 59m, latitude = 23m, reason = "Rechecked"
        })).EnsureSuccessStatusCode();
        await page.Locator("#sync").ClickAsync();
        await page.GetByText("Offline fieldwork", new() { Exact = true }).ClickAsync();
        await page.Locator("input[name=pass]").FillAsync(pass);
        await page.GetByText("Review and sync", new() { Exact = true }).ClickAsync();
        await page.GetByText("A point moved", new() { Exact = false }).WaitForAsync();
        (await admin.GetStringAsync(prefix + "/workspace")).ShouldNotContain("Pending review");
    }

    private sealed class BrowserProfile : IDisposable
    {
        public DirectoryInfo Directory { get; } = System.IO.Directory.CreateTempSubdirectory();
        public void Dispose() => Directory.Delete(recursive: true);
    }
}
