using GhaylGeo.Framework.Shared.Identity.Authorization;
using GhaylGeo.Modules.Organizations.Contracts.Authorization;
using GhaylGeo.Modules.Organizations.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylGeo.Modules.Organizations.Features.v1.GetOrganizationCapabilities;

public static class GetOrganizationCapabilitiesEndpoint
{
    internal static RouteHandlerBuilder MapGetOrganizationCapabilitiesEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/capabilities", async (Guid? unitId, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetOrganizationCapabilitiesQuery(unitId), ct).ConfigureAwait(false)))
            .WithName("GetOrganizationCapabilities").RequirePermission(OrganizationsPermissions.View);
}
