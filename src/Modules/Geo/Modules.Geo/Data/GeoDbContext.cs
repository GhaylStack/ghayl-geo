using GhaylGeo.Modules.Auditing.Contracts;
using Finbuckle.MultiTenant.Abstractions;
using GhaylGeo.Framework.Persistence.Context;
using GhaylGeo.Framework.Shared.Multitenancy;
using GhaylGeo.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace GhaylGeo.Modules.Geo.Data;

public sealed class GeoDbContext : BaseDbContext
{
    public const string Schema = "geo";

    public GeoDbContext(
        IMultiTenantContextAccessor<AppTenantInfo> multiTenantContextAccessor,
        DbContextOptions<GeoDbContext> options,
        IOptions<DatabaseOptions> settings,
        IHostEnvironment environment) : base(multiTenantContextAccessor, options, settings, environment) { }

    internal DbSet<WorkspaceRow> Workspaces => Set<WorkspaceRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        var row = modelBuilder.Entity<WorkspaceRow>();
        row.ToTable("Workspaces");
        row.HasKey(x => new { x.TenantId, x.UnitId });
        row.Property(x => x.Payload).HasColumnType("jsonb");
        row.Property(x => x.Revision).IsConcurrencyToken();
        base.OnModelCreating(modelBuilder);
    }
}

internal sealed class WorkspaceRow
{
    public Guid UnitId { get; init; }
    public required string TenantId { get; init; }
    [AuditSensitive]
    public required string Payload { get; set; }
    public long Revision { get; set; }
}
