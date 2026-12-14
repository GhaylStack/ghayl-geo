using GhaylGeo.Modules.Reporting.Contracts;
using GhaylGeo.Modules.Organizations.Reporting;
using GhaylGeo.Modules.Organizations.Features.v1.RevokeScopeGrant;
using GhaylGeo.Modules.Organizations.Features.v1.AddScopeGrant;
using GhaylGeo.Modules.Organizations.Features.v1.EndMembership;
using GhaylGeo.Modules.Organizations.Features.v1.AddMembership;
using GhaylGeo.Modules.Organizations.Features.v1.SetUnitActivity;
using GhaylGeo.Modules.Organizations.Features.v1.MoveUnit;
using GhaylGeo.Modules.Organizations.Features.v1.UpdateUnit;
using GhaylGeo.Modules.Organizations.Features.v1.CreateUnit;
using GhaylGeo.Modules.Organizations.Features.v1.SaveUnitType;
using GhaylGeo.Modules.Organizations.Features.v1.GetUnitHistory;
using GhaylGeo.Modules.Organizations.Features.v1.GetScopeGrants;
using GhaylGeo.Modules.Organizations.Features.v1.GetMemberships;
using GhaylGeo.Modules.Organizations.Features.v1.GetUnit;
using GhaylGeo.Modules.Organizations.Features.v1.GetUnitTree;
using GhaylGeo.Modules.Organizations.Features.v1.SearchUnits;
using GhaylGeo.Modules.Organizations.Features.v1.ListUnitTypes;
using GhaylGeo.Modules.Organizations.Features.v1.GetOrganizationCapabilities;
using Asp.Versioning;
using GhaylGeo.Framework.Persistence;
using GhaylGeo.Framework.Shared.Constants;
using GhaylGeo.Framework.Web.Modules;
using GhaylGeo.Modules.Organizations.Authorization;
using GhaylGeo.Modules.Organizations.Contracts;
using GhaylGeo.Modules.Organizations.Contracts.Authorization;
using GhaylGeo.Modules.Organizations.Data;
using GhaylGeo.Modules.Organizations.Features;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[assembly: GhaylModule(typeof(GhaylGeo.Modules.Organizations.OrganizationsModule), 900)]

namespace GhaylGeo.Modules.Organizations;

public sealed class OrganizationsModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddScoped<IReportDirectoryScope, DirectoryScope>();
        PermissionConstants.Register(OrganizationsPermissions.All);
        builder.Services.AddHeroDbContext<OrganizationsDbContext>();
        builder.Services.AddScoped<IDbInitializer, OrganizationsDbInitializer>();
        builder.Services.AddScoped<OrganizationAccess>();
        builder.Services.AddScoped<IOrganizationAccess>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<IOrganizationDuty>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<IOrganizationParticipants>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<OrganizationWriter>();
        builder.Services.AddHealthChecks().AddDbContextCheck<OrganizationsDbContext>("db:organizations");
    }

    public void ConfigureMiddleware(IApplicationBuilder app) { }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var versionSet = endpoints.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).ReportApiVersions().Build();
        var group = endpoints.MapGroup("api/v{version:apiVersion}/organizations")
            .WithTags("Organizations").WithApiVersionSet(versionSet).RequireAuthorization();

        group.MapGetOrganizationCapabilitiesEndpoint();
        group.MapListUnitTypesEndpoint();
        group.MapSearchUnitsEndpoint();
        group.MapGetUnitTreeEndpoint();
        group.MapGetUnitEndpoint();
        group.MapGetMembershipsEndpoint();
        group.MapGetScopeGrantsEndpoint();
        group.MapGetUnitHistoryEndpoint();
        group.MapSetUnitTypeEndpoint();
        group.MapCreateUnitEndpoint();
        group.MapUpdateUnitEndpoint();
        group.MapSetUnitParentEndpoint();
        group.MapSetUnitActivityEndpoint();
        group.MapAddMembershipEndpoint();
        group.MapEndMembershipEndpoint();
        group.MapAddScopeGrantEndpoint();
        group.MapRevokeScopeGrantEndpoint();
    }
}
