using GhaylGeo.Modules.Identity.Contracts.DTOs;
using Mediator;

namespace GhaylGeo.Modules.Identity.Contracts.v1.Users.GetUsers;

public sealed record GetUsersQuery : IQuery<List<UserDto>>;