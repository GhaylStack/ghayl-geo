using Asp.Versioning;
using GhaylGeo.Framework.Persistence;
using GhaylGeo.Framework.Shared.Constants;
using GhaylGeo.Framework.Shared.Identity.Authorization;
using GhaylGeo.Framework.Web.Modules;
using GhaylGeo.Modules.Geo.Contracts.Authorization;
using GhaylGeo.Modules.Geo.Data;
using GhaylGeo.Modules.Geo.Features.v1;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Geo.Tests")]
[assembly: GhaylModule(typeof(GhaylGeo.Modules.Geo.GeoModule), 1600)]

namespace GhaylGeo.Modules.Geo;

public sealed class GeoModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        PermissionConstants.Register(GeoPermissions.All);
        builder.Services.AddHeroDbContext<GeoDbContext>();
        builder.Services.AddScoped<IDbInitializer, GeoDbInitializer>();
        builder.Services.AddScoped<WorkspaceService>();
    }

    public void ConfigureMiddleware(IApplicationBuilder app)
    {
        // Standard host middleware handles tenant resolution and authentication.
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var versions = endpoints.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).ReportApiVersions().Build();
        var group = endpoints.MapGroup("api/v{version:apiVersion}/geo")
            .WithTags("Geo").WithApiVersionSet(versions).RequireAuthorization();

        group.MapGet("/workspace", (WorkspaceService service, CancellationToken ct) => service.ReadAsync(ct))
            .WithName("GetGeoWorkspace").RequirePermission(GeoPermissions.View);
        group.MapPost("/manage", (ManageWorkspace command, WorkspaceService service, CancellationToken ct) =>
            service.ApplyAsync(command.Revision, (state, actor) => state.Manage(command, actor), ct))
            .WithName("ManageGeoWorkspace").RequirePermission(GeoPermissions.View, GeoPermissions.Manage);
        group.MapPost("/update", (UpdateWorkspace command, WorkspaceService service, CancellationToken ct) =>
            service.ApplyAsync(command.Revision, (state, actor) => state.Update(command, actor), ct))
            .WithName("UpdateGeoWorkspace").RequirePermission(GeoPermissions.View, GeoPermissions.Inspect);
        group.MapGet("/export", (string? condition, WorkspaceService service, CancellationToken ct) =>
            service.ExportAsync(condition, ct))
            .WithName("ExportGeoWorkspace").RequirePermission(GeoPermissions.View, GeoPermissions.Export);
    }
}
