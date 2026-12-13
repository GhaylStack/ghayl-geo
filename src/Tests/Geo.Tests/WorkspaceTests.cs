using System.Text.Json;
using GhaylGeo.Modules.Geo.Features.v1;
using Xunit;

namespace Geo.Tests;

public sealed class WorkspaceTests
{
    [Fact]
    public void Export_filters_latest_observation_and_preserves_longitude_first()
    {
        var state = new Workspace();
        var point = new ManageWorkspace(0, "A-01", "مرفق", "Public", 58.4059m, 23.5880m);
        Assert.True(state.Manage(point, "manager"));
        Assert.False(state.Manage(point with { Code = " a-01 " }, "manager"));
        Assert.False(state.Manage(point with { Code = "A-02", Latitude = 91 }, "manager"));
        Assert.False(state.Manage(point with { Code = "A-02", Longitude = -181 }, "manager"));
        Assert.False(state.Manage(point with { Code = "A-02", Latitude = null }, "manager"));
        var id = state.Assets.Single().Id;
        Assert.False(state.Update(new(1, Guid.NewGuid(), "good", "Test"), "agent"));
        Assert.True(state.Update(new(1, id, "repair", "فحص"), "agent"));
        var exported = JsonSerializer.SerializeToElement(state.Export("repair"));
        var coordinates = exported.GetProperty("features")[0].GetProperty("geometry").GetProperty("coordinates");
        Assert.Equal(58.4059m, coordinates[0].GetDecimal());
        Assert.Equal(23.5880m, coordinates[1].GetDecimal());
        Assert.True(state.Update(new(2, id, "good", "Resolved"), "agent"));
        Assert.Equal(2, state.Inspections.Count);
        Assert.Equal(0, JsonSerializer.SerializeToElement(state.Export("repair")).GetProperty("features").GetArrayLength());
    }
}
