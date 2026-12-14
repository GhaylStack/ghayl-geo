using GhaylGeo.Framework.Shared.Identity.Authorization;
using GhaylGeo.Modules.Notifications.Contracts.Authorization;
using GhaylGeo.Modules.Notifications.Contracts.v1.Commands;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylGeo.Modules.Notifications.Features.v1.MarkNotificationRead;

public static class MarkNotificationReadEndpoint
{
    internal static RouteHandlerBuilder MapMarkNotificationReadEndpoint(this IEndpointRouteBuilder endpoints)
        => endpoints.MapPost("/{id:guid}/read",
                async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
                {
                    await mediator.Send(new MarkNotificationReadCommand(id), cancellationToken);
                    return Results.NoContent();
                })
            .WithName("MarkNotificationRead")
            .WithSummary("Mark a single notification as read")
            .RequirePermission(NotificationPermissions.Inbox.MarkRead);
}
