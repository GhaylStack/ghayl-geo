using GhaylGeo.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylGeo.Modules.Multitenancy.Contracts.v1.GetTenantStatus;

public sealed record GetTenantStatusQuery(string TenantId) : IQuery<TenantStatusDto>;