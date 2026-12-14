using GhaylGeo.Framework.Eventing.Abstractions;

namespace GhaylGeo.Modules.Workflows.Contracts.Events;

public sealed record WorkflowNotificationEvent(Guid Id, DateTime OccurredOnUtc, string? TenantId, string CorrelationId,
    string Source, Guid RequestId, Guid RecipientId, string Action, int Revision) : IIntegrationEvent;
