using GhaylGeo.Modules.Identity.Contracts.DTOs;
using Mediator;

namespace GhaylGeo.Modules.Identity.Contracts.v1.Sessions.GetUserSessions;

public sealed record GetUserSessionsQuery(Guid UserId) : IQuery<List<UserSessionDto>>;