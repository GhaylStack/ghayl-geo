using GhaylGeo.Framework.Web.Idempotency;
using GhaylGeo.Framework.Shared.Identity.Authorization;
using GhaylGeo.Modules.Workflows.Contracts;
using GhaylGeo.Modules.Workflows.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylGeo.Modules.Workflows.Features.v1.CreateWorkflowRequest;

public static class CreateWorkflowRequestEndpoint
{
    internal static RouteHandlerBuilder MapCreateWorkflowRequestEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/requests", async (CreateWorkflowRequestCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command, ct).ConfigureAwait(false)))
            .WithName("CreateWorkflowRequest").RequirePermission(WorkflowPermissions.Request)
            .WithIdempotency();
}
