using GhaylGeo.Framework.Shared.Persistence;
using GhaylGeo.Modules.Tickets.Contracts.Dtos;
using Mediator;

namespace GhaylGeo.Modules.Tickets.Contracts.v1.Tickets;

public sealed record ListTrashedTicketsQuery(int PageNumber = 1, int PageSize = 20)
    : IQuery<PagedResponse<TicketDto>>;
