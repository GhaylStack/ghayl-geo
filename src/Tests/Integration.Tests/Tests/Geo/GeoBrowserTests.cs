using Integration.Tests.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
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
        var scenario = new OrganizationScenario(factory);
        var (inspector, email) = await scenario.CreateUserAsync(admin, "Permissions.Geo.Workspace.View",
            "Permissions.Geo.Workspace.Manage", "Permissions.Geo.Workspace.Export", "Permissions.Geo.Workspace.Inspect");
        var token = await auth.GetTokenAsync(email, TestConstants.DefaultPassword);
        const string prefix = "/api/v1/geo";
        var initial = await admin.GetFromJsonAsync<JsonElement>(prefix + "/workspace");
        var code = Guid.NewGuid().ToString("N")[..10];
        var create = await admin.PostAsJsonAsync(prefix + "/manage", new {
            revision = initial.GetProperty("revision").GetInt64(), code, label = "مرفق", category = "Facilities",
            longitude = 58.4059, latitude = 23.588
        });
        create.EnsureSuccessStatusCode();
        var seeded = await create.Content.ReadFromJsonAsync<JsonElement>();
        using var secondPoint = await admin.PostAsJsonAsync(prefix + "/manage", new {
            revision = seeded.GetProperty("revision").GetInt64(), code = code + "-B", label = "مرفق آخر", category = "Facilities",
            longitude = 58.4059, latitude = 23.588
        });
        secondPoint.EnsureSuccessStatusCode();
        var both = await secondPoint.Content.ReadFromJsonAsync<JsonElement>();
        var targetId = both.GetProperty("data").GetProperty("assets").EnumerateArray()
            .Single(item => item.GetProperty("code").GetString() == code).GetProperty("id").GetGuid();
        var dist = Environment.GetEnvironmentVariable("GEO_DASHBOARD_DIST")!;
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = builder.Build();
        using var provider = new PhysicalFileProvider(dist);
        var upgrade = false;
        var worker = await File.ReadAllTextAsync(Path.Combine(dist, "geo-field", "sw.js"));
        app.Use(async (context, next) =>
        {
            if (context.Request.Path != "/geo-field/sw.js" || Volatile.Read(ref upgrade))
            {
                await next(context);
                return;
            }
            context.Response.ContentType = "text/javascript";
            await context.Response.WriteAsync(worker.Replace("ghayl-geo-field-v2", "ghayl-geo-field-v0", StringComparison.Ordinal)
                .Replace("ghayl-geo-field-v3", "ghayl-geo-field-v2", StringComparison.Ordinal));
        });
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
        var lostReplies = 0;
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
                if (request.Url.EndsWith("/geo/update", StringComparison.Ordinal) && response.IsSuccessStatusCode &&
                    Volatile.Read(ref lostReplies) > 0)
                {
                    Interlocked.Decrement(ref lostReplies);
                    await route.AbortAsync();
                    return;
                }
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
        var markers = page.Locator("main button[title]");
        await Assertions.Expect(markers).ToHaveCountAsync(2);
        await markers.Last.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(page.Locator("main section h2").Last).ToContainTextAsync(code + "-B");
        await markers.First.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Assertions.Expect(markers.First).ToHaveAttributeAsync("aria-pressed", "true");
        await first.GrantPermissionsAsync([], new() { Origin = origin });
        (await page.EvaluateAsync<string>("async () => (await navigator.permissions.query({name: 'geolocation'})).state"))
            .ShouldBe("denied");
        await page.Locator("summary", new() { HasText = "Register asset" }).ClickAsync();
        var manual = page.Locator("input[placeholder='23.5880']");
        await manual.FillAsync("23.5");
        await page.GetByText("Show my location once", new() { Exact = true }).ClickAsync();
        await page.GetByText("Location unavailable. Check device permission.", new() { Exact = true }).WaitForAsync();
        await Assertions.Expect(manual).ToHaveValueAsync("23.5");
        await page.EvaluateAsync("() => { navigator.geolocation.getCurrentPosition = success => success({timestamp: Date.now() - 61000, coords: {}}); }");
        await page.GetByText("Show my location once", new() { Exact = true }).ClickAsync();
        await page.GetByText("Location reading is stale", new() { Exact = false }).WaitForAsync();
        await Assertions.Expect(manual).ToHaveValueAsync("23.5");
        await page.EvaluateAsync("() => { navigator.geolocation.getCurrentPosition = success => success({timestamp: Date.now(), coords: {longitude: 57.5, latitude: 24.25, accuracy: 6.25}}); }");
        await page.GetByText("Show my location once", new() { Exact = true }).ClickAsync();
        await page.GetByText("57.500000 · 24.250000 · ±7 m", new() { Exact = false }).WaitForAsync();
        await Assertions.Expect(manual).ToHaveValueAsync("23.5");
        (await admin.PostAsJsonAsync(prefix + "/relocate", new {
            id = targetId, revision = both.GetProperty("revision").GetInt64(),
            longitude = 58.41m, latitude = 23.59m, reason = "Changed before area download"
        })).EnsureSuccessStatusCode();
        await page.GetByText("Offline fieldwork", new() { Exact = true }).ClickAsync();
        var pass = Guid.NewGuid().ToString("N");
        await page.Locator("input[name=pass]").FillAsync(pass);
        await page.GetByText("Save filtered area", new() { Exact = true }).ClickAsync();
        await page.GetByText("The selection changed", new() { Exact = false }).WaitForAsync();
        (await page.EvaluateAsync<bool>("() => !localStorage.getItem('GhaylGeo.dashboard.field.v1')")).ShouldBeTrue();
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
        // Two actual field tabs. One commit invalidates the second before a conflicting write.
        var otherTab = await first.NewPageAsync();
        await otherTab.GotoAsync(origin + "/geo-field/index.html");
        await otherTab.Locator("input").FillAsync(pass);
        await otherTab.Locator("#open").ClickAsync();
        await Assertions.Expect(otherTab.Locator("#pending li")).ToHaveCountAsync(2);
        await otherTab.EvaluateAsync("() => { window.previousWrite = Storage.prototype.setItem; Storage.prototype.setItem = () => {throw new DOMException('Full', 'QuotaExceededError')}; }");
        await otherTab.Locator("textarea").FillAsync("Quota test");
        await otherTab.Locator("#queue").ClickAsync();
        await otherTab.GetByText("Unavailable or expired", new() { Exact = false }).WaitForAsync();
        await Assertions.Expect(otherTab.Locator("#pending li")).ToHaveCountAsync(2);
        await otherTab.EvaluateAsync("async pass => { Storage.prototype.setItem = window.previousWrite; const v = await (await import('/geo-field/vault.js')).openVault(pass); await v.save(v.data); }", pass);
        await page.BringToFrontAsync();
        await page.Locator("#unlock").WaitForAsync();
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
        Volatile.Write(ref upgrade, true);
        await page.EvaluateAsync("async () => { const r = await navigator.serviceWorker.ready; await r.update(); }");
        await page.WaitForFunctionAsync("async () => (await caches.has('ghayl-geo-field-v3')) && !(await caches.has('ghayl-geo-field-v2'))");
        await second.SetOfflineAsync(true);
        await page.ReloadAsync();
        await page.Locator("input").FillAsync(pass);
        await page.Locator("#open").ClickAsync();
        await Assertions.Expect(page.Locator("#pending li")).ToHaveCountAsync(2);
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
        await page.Locator("main input[type=search]").Last.FillAsync("مرفق");
        await page.GetByRole(AriaRole.Button, new() { Name = "Needs repair", Exact = true }).ClickAsync();
        var matching = page.Locator("main button[title]");
        await Assertions.Expect(matching).ToHaveCountAsync(1);
        await Assertions.Expect(matching).ToHaveAttributeAsync("title", code);
        await Assertions.Expect(page.Locator("main section button.block[aria-pressed]")).ToHaveCountAsync(1);
        var download = await page.RunAndWaitForDownloadAsync(async () =>
            await page.GetByText("Export filtered GeoJSON", new() { Exact = true }).ClickAsync());
        await using (var file = await download.CreateReadStreamAsync())
        {
            using var json = await JsonDocument.ParseAsync(file);
            var exported = json.RootElement.GetProperty("features").EnumerateArray().Single();
            exported.GetProperty("id").GetGuid().ShouldBe(targetId);
            exported.GetProperty("geometry").GetProperty("coordinates")[0].GetDecimal().ShouldBe(58.41m);
            foreach (var key in new[] { "note", "author", "attachment", "url" }) exported.GetRawText().ShouldNotContain(key);
        }
        Volatile.Write(ref lostReplies, 2);
        await page.Locator("select[name=condition]").SelectOptionAsync("good");
        await page.Locator("input[name=note]").FillAsync("تم الإصلاح");
        await page.GetByText("Save inspection", new() { Exact = true }).ClickAsync();
        for (var attempt = 0; attempt < 2; attempt++)
        {
            await page.GetByText("Change not saved", new() { Exact = false }).WaitForAsync();
            await page.GetByText("Retry", new() { Exact = true }).ClickAsync();
        }
        await page.GetByText("Saved.", new() { Exact = true }).WaitForAsync();
        await Assertions.Expect(matching).ToHaveCountAsync(0);
        await page.ReloadAsync();
        await page.Locator("main input[type=search]").Last.FillAsync(code);
        await page.GetByText("تم الإصلاح", new() { Exact = true }).WaitForAsync();
        state = await admin.GetFromJsonAsync<JsonElement>(prefix + "/workspace");
        var visits = state.GetProperty("data").GetProperty("inspections").EnumerateArray()
            .Where(i => i.GetProperty("assetId").GetGuid() == targetId).ToArray();
        visits.Length.ShouldBe(3);
        visits[^1].GetProperty("condition").GetString().ShouldBe("good");
        visits[^1].GetProperty("author").GetGuid().ShouldBe(inspector);
        visits[0].GetProperty("note").GetString().ShouldBe("زيارة أولى");
        visits[0].GetProperty("recorded").GetDateTimeOffset().ShouldBeLessThanOrEqualTo(visits[^1].GetProperty("recorded").GetDateTimeOffset());
        await page.GetByText("Offline fieldwork", new() { Exact = true }).ClickAsync();
        // A third queued visit cannot be attached silently after a relocation.
        await page.Locator("a[href='/geo-field/index.html']").ClickAsync();
        await page.Locator("input").FillAsync(pass);
        await page.Locator("#open").ClickAsync();
        await page.Locator("textarea").FillAsync("Pending review");
        await page.Locator("#queue").ClickAsync();
        await page.GetByText("Pending review", new() { Exact = false }).WaitForAsync();
        await page.Locator("#asset").SelectOptionAsync(new SelectOptionValue { Index = 1 });
        await page.Locator("textarea").FillAsync("Unchanged site");
        await page.Locator("#queue").ClickAsync();
        await page.GetByText("Unchanged site", new() { Exact = false }).WaitForAsync();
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
        var confirm = page.GetByText("Confirm after review", new() { Exact = true });
        await confirm.ClickAsync();
        await page.GetByText("A point moved", new() { Exact = false }).WaitForAsync();
        var partial = await admin.GetStringAsync(prefix + "/workspace");
        partial.ShouldContain("Unchanged site");
        partial.ShouldNotContain("Pending review");
        await page.Locator("input[name=approve]").CheckAsync();
        await confirm.ClickAsync();
        await page.GetByText("All queued visits synced.", new() { Exact = true }).WaitForAsync();
        (await admin.GetStringAsync(prefix + "/workspace")).ShouldContain("Pending review");
        await page.Locator("a[href='/geo-field/index.html']").ClickAsync();
        await page.Locator("input").FillAsync(pass);
        await page.Locator("#open").ClickAsync();
        await page.Locator("#area").WaitForAsync();
        await second.SetOfflineAsync(true);
        await page.Locator("#lock").ClickAsync();
        await page.Locator("#unlock").WaitForAsync();
        await page.EvaluateAsync("() => { const expired = Date.now() + 86400001; Date.now = () => expired; }");
        await page.Locator("input").FillAsync(pass);
        await page.Locator("#open").ClickAsync();
        await page.GetByText("Unavailable or expired", new() { Exact = false }).WaitForAsync();
        (await page.EvaluateAsync<bool>("() => !localStorage.getItem('GhaylGeo.dashboard.field.v1')")).ShouldBeTrue();
        await second.SetOfflineAsync(false);
        await page.Locator("#sync").ClickAsync();
        await page.Locator("main input[type=search]").Last.FillAsync(code);
        await page.GetByText("Offline fieldwork", new() { Exact = true }).ClickAsync();
        await page.Locator("input[name=pass]").FillAsync(pass);
        await page.GetByText("Save filtered area", new() { Exact = true }).ClickAsync();
        await page.Locator("a[href='/geo-field/index.html']").ClickAsync();
        await page.Locator("input").FillAsync(pass);
        await page.Locator("#open").ClickAsync();
        await page.Locator("#area").WaitForAsync();
        await second.SetOfflineAsync(true);
        await page.Locator("textarea").FillAsync("Revoked");
        await page.Locator("#queue").ClickAsync();
        await page.GetByText("Revoked", new() { Exact = false }).WaitForAsync();
        await scenario.RemoveTestRoleAsync(inspector);
        await second.SetOfflineAsync(false);
        await page.WaitForFunctionAsync("() => !localStorage.getItem('GhaylGeo.dashboard.field.v1')");
        await Assertions.Expect(page.Locator("#area")).ToBeHiddenAsync();
        await page.Locator("input").FillAsync(pass);
        await page.Locator("#open").ClickAsync();
        await page.GetByText("Unavailable or expired", new() { Exact = false }).WaitForAsync();
        (await admin.GetStringAsync(prefix + "/workspace")).ShouldNotContain("Revoked");
        externalRequests.ShouldBeEmpty();
    }

    private sealed class BrowserProfile : IDisposable
    {
        public DirectoryInfo Directory { get; } = System.IO.Directory.CreateTempSubdirectory();
        public void Dispose() => Directory.Delete(recursive: true);
    }
}
