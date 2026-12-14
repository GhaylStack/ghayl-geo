using GhaylGeo.Framework.Core.Domain;
using GhaylGeo.Modules.Chat.Contracts.v1.DTOs;

namespace GhaylGeo.Modules.Chat.Domain.Events;

public sealed record ChannelCreatedDomainEvent(
    Guid ChannelId,
    ChannelType Type,
    string? Name,
    string CreatedByUserId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
