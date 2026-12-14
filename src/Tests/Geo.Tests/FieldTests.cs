using System.Diagnostics;
using System.Text.Json;
using GhaylGeo.Modules.Geo.Features.v1;
using Xunit;

namespace Geo.Tests;

public sealed class FieldTests(ITestOutputHelper output)
{
    [Fact]
    public void Relocation_validates_before_recording_previous_position()
    {
        var state = new Workspace();
        Assert.True(state.Manage(new(0, "A", "Hall", "Sites", 10, 20), "manager"));
        var request = new RelocateAsset(1, state.Assets.Single().Id, 180, -90, "Survey");
        Assert.False(state.Relocate(request with { Longitude = 181 }, "manager"));
        Assert.False(state.Relocate(request with { Reason = "  " }, "manager"));
        Assert.Empty(state.Changes);
        Assert.True(state.Relocate(request, "manager"));
        Assert.Equal(10, Assert.Single(state.Changes).PreviousLongitude);
        Assert.Equal(-90, Assert.Single(state.Assets).Latitude);
        Assert.False(state.Relocate(request, "manager"));
    }

    [Theory]
    [InlineData("Point", "[181,0]")]
    [InlineData("Point", "[0,91]")]
    [InlineData("Point", "[0,null]")]
    [InlineData("Point", "[0]")]
    [InlineData("Point", "[0,1,2]")]
    [InlineData("Point", "[\"58\",23]")]
    [InlineData("Polygon", "[58,23]")]
    public void Import_reports_the_bad_row_without_persisting_earlier_rows(string type, string coordinates)
    {
        var valid = new { type = "Feature", properties = new { code = "A-01", label = "مرفق", category = "Public" },
            geometry = new { type = "Point", coordinates = JsonSerializer.SerializeToElement(new[] { 58, 23 }) } };
        var invalid = valid with { properties = valid.properties with { code = "A-02" },
            geometry = new { type, coordinates = JsonSerializer.Deserialize<JsonElement>(coordinates) } };
        var batch = JsonSerializer.SerializeToElement(new { type = "FeatureCollection", features = new[] { valid, invalid } });
        var state = new Workspace();
        Assert.Equal(2, state.Import(batch, "actor"));
        Assert.Empty(state.Assets);
    }

    [Fact]
    public void Capacity_and_filtered_export_preserve_private_fields()
    {
        var state = new Workspace();
        var clock = Stopwatch.StartNew();
        for (int i = 0; i < 1000; i++)
            Assert.True(state.Manage(new(0, $"Point-{i}", $"مسقط {i}", "Sites", -180, 90), "creator"));
        Assert.False(state.Manage(new(0, "overflow", "extra", "Sites", 1, 1), "creator"));
        for (int i = 0; i < 3000; i++)
            Assert.True(state.Update(new(1, state.Assets[i % 1000].Id, "repair", "private", Guid.NewGuid()), "author"));
        Assert.False(state.Update(new(1, state.Assets[0].Id, "good", "overflow"), "author"));
        var elapsed = clock.ElapsedMilliseconds;
        clock.Restart();
        var all = JsonSerializer.SerializeToElement(state.Export("repair"));
        output.WriteLine($"Create 1000 + 3000: {elapsed} ms. Serialize 1000 features: {clock.ElapsedMilliseconds} ms.");
        Assert.Equal(1000, all.GetProperty("features").GetArrayLength());
        Assert.DoesNotContain("private", all.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("author", all.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("creator", all.GetRawText(), StringComparison.Ordinal);
        var match = JsonSerializer.SerializeToElement(state.Export("repair", "Sites", "مسقط 999"));
        Assert.Equal(1, match.GetProperty("features").GetArrayLength());
        Assert.Equal(0, JsonSerializer.SerializeToElement(state.Export(null, "Other")).GetProperty("features").GetArrayLength());
    }
}
