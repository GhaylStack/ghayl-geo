using GhaylGeo.Modules.Identity.Contracts.DTOs;
using Mediator;

namespace GhaylGeo.Modules.Identity.Contracts.v1.Roles.GetRole;

public sealed record GetRoleQuery(string Id) : IQuery<RoleDto?>;