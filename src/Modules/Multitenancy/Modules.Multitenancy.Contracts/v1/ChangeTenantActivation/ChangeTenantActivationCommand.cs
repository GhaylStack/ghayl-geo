using GhaylGeo.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylGeo.Modules.Multitenancy.Contracts.v1.ChangeTenantActivation;

public sealed record ChangeTenantActivationCommand(string TenantId, bool IsActive)
    : ICommand<TenantLifecycleResultDto>;