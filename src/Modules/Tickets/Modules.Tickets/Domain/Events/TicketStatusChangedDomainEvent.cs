using GhaylGeo.Framework.Core.Domain;
using GhaylGeo.Modules.Tickets.Contracts.Dtos;

namespace GhaylGeo.Modules.Tickets.Domain.Events;

public sealed record TicketStatusChangedDomainEvent(
    Guid TicketId,
    TicketStatus PreviousStatus,
    TicketStatus NewStatus,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
