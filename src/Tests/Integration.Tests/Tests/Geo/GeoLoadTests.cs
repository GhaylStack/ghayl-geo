using System.Diagnostics;
using System.Text.Json;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylGeo.Framework.Shared.Multitenancy;
using GhaylGeo.Modules.Geo.Data;
using Integration.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Integration.Tests.Tests.Geo;

[Collection(GhaylCollectionDefinition.Name)]
public sealed class GeoLoadTests(GhaylWebApplicationFactory factory, ITestOutputHelper output)
{
    [Fact]
    public async Task Concurrent_reads_and_filtered_exports_at_register_capacity()
    {
        using var admin = await new AuthHelper(factory).CreateRootAdminClientAsync();
        var unit = await OrganizationScenario.UnitAsync(admin, await OrganizationScenario.TypeAsync(admin));
        const string prefix = "/api/v1/geo";
        var features = Enumerable.Range(0, 1000).Select(i => new
        {
            type = "Feature",
            properties = new { code = $"MCT-{i}", label = $"موقع مسقط {i}", category = i % 2 == 0 ? "Park" : "School" },
            geometry = new { type = "Point", coordinates = new[] { 58.36m + i % 50 * .002m, 23.55m + i / 50 * .001m } }
        }).ToArray();
        var start = Stopwatch.GetTimestamp();
        using var imported = await admin.PostAsJsonAsync($"{prefix}/import?unit={unit}",
            new { revision = 0, collection = new { type = "FeatureCollection", features } });
        imported.EnsureSuccessStatusCode();
        output.WriteLine($"Import ms {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F1}");
        var ids = (await imported.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("assets")
            .EnumerateArray().Select(a => a.GetProperty("id").GetGuid()).ToArray();
        ids.Length.ShouldBe(1000);
        var visits = JsonSerializer.Serialize(Enumerable.Range(0, 3000).Select(i => new
        {
            AssetId = ids[i % 1000], Author = "field", RequestId = Guid.NewGuid(), Recorded = DateTimeOffset.UtcNow.AddMinutes(i - 3000),
            Condition = i % 4 == 0 ? "repair" : "good", Note = $"زيارة ميدانية للتحقق من حالة الموقع {i}"
        }));
        // Seed history directly so this measurement isolates read/export cost.
        using (var scope = factory.Services.CreateScope())
        {
            var tenant = await scope.ServiceProvider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>()
                .GetAsync(TestConstants.RootTenantId);
            scope.ServiceProvider.GetRequiredService<IMultiTenantContextSetter>()
                .MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
            var db = scope.ServiceProvider.GetRequiredService<GeoDbContext>();
            (await db.Database.ExecuteSqlAsync($$"""
                UPDATE geo."Workspaces" SET "Payload" = jsonb_set("Payload", '{Inspections}', CAST({{visits}} AS jsonb)),
                    "Revision" = 2 WHERE "TenantId" = {{TestConstants.RootTenantId}} AND "UnitId" = {{unit}}
                """)).ShouldBe(1);
        }

        (await admin.PostAsJsonAsync($"{prefix}/manage?unit={unit}", new { revision = 2, code = "overflow",
            label = "Extra", category = "Park", longitude = 58, latitude = 23 })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await admin.PostAsJsonAsync($"{prefix}/update?unit={unit}", new { revision = 2, id = ids[0],
            condition = "repair", note = "Extra" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        async Task<double> MeasureAsync(bool export)
        {
            var path = export ? $"{prefix}/export?unit={unit}&category=Park&condition=repair" : $"{prefix}/workspace?unit={unit}";
            var stamp = Stopwatch.GetTimestamp();
            var body = await admin.GetFromJsonAsync<JsonElement>(path);
            var elapsed = Stopwatch.GetElapsedTime(stamp).TotalMilliseconds;
            if (export)
            {
                var points = body.GetProperty("features");
                points.GetArrayLength().ShouldBe(250);
                points[0].GetProperty("geometry").GetProperty("coordinates")[0].GetDecimal().ShouldBe(58.36m);
            }
            else
            {
                body.GetProperty("revision").GetInt64().ShouldBe(2);
                var data = body.GetProperty("data");
                data.GetProperty("assets").GetArrayLength().ShouldBe(1000);
                data.GetProperty("inspections").GetArrayLength().ShouldBe(3000);
            }
            return elapsed;
        }

        foreach (var export in new[] { false, true })
        {
            await MeasureAsync(export);
            var samples = new List<double>();
            var stamp = Stopwatch.GetTimestamp();
            for (int round = 0; round < 10; round++)
                samples.AddRange(await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => MeasureAsync(export))));
            var duration = Stopwatch.GetElapsedTime(stamp).TotalSeconds;
            samples.Sort();
            output.WriteLine($"Export={export} n=40 p50={samples[19]:F1}ms p95={samples[37]:F1}ms max={samples[39]:F1}ms rps={40 / duration:F1}");
        }
    }
}
