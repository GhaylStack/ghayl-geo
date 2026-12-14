using GhaylGeo.Framework.Web.Idempotency;
using GhaylGeo.Framework.Shared.Identity.Authorization;
using GhaylGeo.Modules.Workflows.Contracts;
using GhaylGeo.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylGeo.Modules.Workflows.Features.v1.ActivateWorkflowVersion;

public static class SetActiveWorkflowVersionEndpoint
{
    internal static RouteHandlerBuilder MapSetActiveWorkflowVersionEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/definitions/activate", async (ActivateWorkflowVersionCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false)))
            .WithName("SetActiveWorkflowVersion").RequirePermission(WorkflowPermissions.ManageDefinitions)
            .WithIdempotency();
}
