using GhaylGeo.Framework.Shared.Identity.Authorization;
using GhaylGeo.Modules.Tickets.Contracts.Authorization;
using GhaylGeo.Modules.Tickets.Contracts.v1.Tickets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Mediator;

namespace GhaylGeo.Modules.Tickets.Features.v1.Tickets.SaveSlaPolicy;

public static class CreateSlaPolicyVersionEndpoint
{
    internal static RouteHandlerBuilder MapCreateSlaPolicyVersionEndpoint(this IEndpointRouteBuilder routes) =>
        routes.MapPost("/tickets/sla/policies", async (SaveSlaPolicyCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false)))
            .WithName("CreateSlaPolicyVersion").RequirePermission(TicketsPermissions.Tickets.ManageSla);
}
