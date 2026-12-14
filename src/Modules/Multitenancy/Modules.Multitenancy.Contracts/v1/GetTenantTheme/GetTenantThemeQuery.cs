using GhaylGeo.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylGeo.Modules.Multitenancy.Contracts.v1.GetTenantTheme;

public sealed record GetTenantThemeQuery : IQuery<TenantThemeDto>;