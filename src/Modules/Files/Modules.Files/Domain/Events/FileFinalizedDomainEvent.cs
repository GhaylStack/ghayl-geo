using GhaylGeo.Framework.Core.Domain;
using GhaylGeo.Modules.Files.Contracts.v1.DTOs;

namespace GhaylGeo.Modules.Files.Domain.Events;

public sealed record FileFinalizedDomainEvent(
    Guid FileAssetId,
    string OwnerType,
    Guid? OwnerId,
    FileAssetStatus FinalStatus,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
