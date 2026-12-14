using GhaylGeo.Framework.Shared.Identity.Authorization;
using GhaylGeo.Modules.Organizations.Contracts.Authorization;
using GhaylGeo.Modules.Organizations.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylGeo.Modules.Organizations.Features.v1.ListUnitTypes;

public static class ListUnitTypesEndpoint
{
    internal static RouteHandlerBuilder MapListUnitTypesEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/types", async (IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new ListUnitTypesQuery(), ct).ConfigureAwait(false)))
            .WithName("ListUnitTypes").RequirePermission(OrganizationsPermissions.View);
}
