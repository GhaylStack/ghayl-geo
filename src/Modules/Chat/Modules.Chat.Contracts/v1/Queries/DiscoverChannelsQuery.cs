using System.Collections.ObjectModel;
using GhaylGeo.Modules.Chat.Contracts.v1.DTOs;
using Mediator;

namespace GhaylGeo.Modules.Chat.Contracts.v1.Queries;

public sealed record DiscoverChannelsQuery(string? Search, int Page = 1, int PageSize = 50)
    : IQuery<ReadOnlyCollection<ChannelDto>>;
