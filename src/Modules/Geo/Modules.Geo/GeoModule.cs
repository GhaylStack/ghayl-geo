using GhaylGeo.Modules.Auditing.Contracts;
using Asp.Versioning;
using GhaylGeo.Modules.Organizations.Contracts;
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
        builder.Services.AddSingleton<EvidenceScanner>();
        builder.Services.AddScoped<GhaylGeo.Modules.Files.Contracts.IFileAccessPolicy, GeoFilePolicy>();
        builder.Services.AddScoped(provider =>
        {
            var query = provider.GetRequiredService<IHttpContextAccessor>().HttpContext!.Request.Query;
            return new GeoRequest(query.TryGetValue("unit", out var unit) ? unit.ToString() : null);
        });
        builder.Services.AddSingleton<IOrganizationScopePermissions, GeoScopes>();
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
            .NoAuditBody().WithTags("Geo").WithApiVersionSet(versions).RequireAuthorization();

        group.MapGet("/units", async (IOrganizationParticipants units, CancellationToken ct) =>
            Results.Ok(await units.ListActiveUnitsAsync(GeoPermissions.View, ct).ConfigureAwait(false)))
            .WithName("ListGeoUnits").RequirePermission(GeoPermissions.View);
        group.MapGet("/field-access", (WorkspaceService service, CancellationToken ct) => service.FieldAccessAsync(ct))
            .WithName("GetGeoFieldAccess").RequirePermission(GeoPermissions.View, GeoPermissions.Inspect, GeoPermissions.Export);
        group.MapGet("/workspace", (WorkspaceService service, CancellationToken ct) => service.ReadAsync(ct))
            .WithName("GetGeoWorkspace").RequirePermission(GeoPermissions.View);
        group.MapPost("/manage", (ManageWorkspace command, WorkspaceService service, CancellationToken ct) =>
            service.ApplyAsync(command.Revision, (state, actor) => state.Manage(command, actor), ct))
            .WithName("ManageGeoWorkspace").RequirePermission(GeoPermissions.View, GeoPermissions.Manage);
        group.MapPost("/relocate", (RelocateAsset command, WorkspaceService service, CancellationToken ct) =>
            service.ApplyAsync(command.Revision, (state, actor) => state.Relocate(command, actor), ct))
            .WithName("RelocateGeoAsset").RequirePermission(GeoPermissions.View, GeoPermissions.Manage);
        group.MapPost("/import", (ImportWorkspace command, WorkspaceService service, CancellationToken ct) =>
            service.ApplyAsync(command.Revision, null, ct, batch: command))
            .WithName("ImportGeoWorkspace").RequirePermission(GeoPermissions.View, GeoPermissions.Manage);
        group.MapPost("/update", (UpdateWorkspace command, WorkspaceService service, CancellationToken ct) =>
            service.ApplyAsync(command.Revision, (state, actor) => state.Update(command, actor), ct, GeoPermissions.Inspect, command))
            .WithName("UpdateGeoWorkspace").RequirePermission(GeoPermissions.View, GeoPermissions.Inspect);
        group.MapGet("/export", (string? condition, string? category, string? q, WorkspaceService service, CancellationToken ct) =>
            service.ExportAsync(condition, ct, category, q))
            .WithName("ExportGeoWorkspace").RequirePermission(GeoPermissions.View, GeoPermissions.Export);
    }
}

internal sealed record GeoRequest(string? Unit);

internal sealed class GeoScopes : IOrganizationScopePermissions
{
    public IReadOnlyCollection<string> Permissions { get; } =
        [GeoPermissions.View, GeoPermissions.Manage, GeoPermissions.Inspect, GeoPermissions.Export];
}
