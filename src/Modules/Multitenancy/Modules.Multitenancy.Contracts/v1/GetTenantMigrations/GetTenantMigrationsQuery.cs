using GhaylGeo.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylGeo.Modules.Multitenancy.Contracts.v1.GetTenantMigrations;

public sealed record GetTenantMigrationsQuery : IQuery<IReadOnlyCollection<TenantMigrationStatusDto>>;