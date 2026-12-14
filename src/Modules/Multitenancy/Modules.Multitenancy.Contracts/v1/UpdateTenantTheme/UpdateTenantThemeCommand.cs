using GhaylGeo.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylGeo.Modules.Multitenancy.Contracts.v1.UpdateTenantTheme;

public sealed record UpdateTenantThemeCommand(TenantThemeDto Theme) : ICommand;