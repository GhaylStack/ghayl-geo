using GhaylGeo.Modules.Geo.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace GhaylGeo.Migrations.PostgreSQL.Geo;

[DbContext(typeof(GeoDbContext))]
internal sealed class GeoDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema("geo")
            .HasAnnotation("ProductVersion", "11.0.0")
            .HasAnnotation("Relational:MaxIdentifierLength", 63);
        NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);
        modelBuilder.Entity("GhaylGeo.Modules.Geo.Data.WorkspaceRow", entity =>
        {
            entity.Property<string>("TenantId").IsRequired().HasColumnType("text");
            entity.Property<string>("Payload").IsRequired().HasColumnType("jsonb");
            entity.Property<long>("Revision").IsConcurrencyToken().HasColumnType("bigint");
            entity.HasKey("TenantId");
            entity.ToTable("Workspaces", "geo");
        });
    }
}
