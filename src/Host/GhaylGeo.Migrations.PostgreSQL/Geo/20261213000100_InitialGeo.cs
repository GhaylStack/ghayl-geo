using GhaylGeo.Modules.Geo.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace GhaylGeo.Migrations.PostgreSQL.Geo;

[DbContext(typeof(GeoDbContext))]
[Migration("20261213000100_InitialGeo")]
public sealed class InitialGeo : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.EnsureSchema(name: "geo");
        migrationBuilder.CreateTable(
            name: "Workspaces", schema: "geo",
            columns: table => new
            {
                TenantId = table.Column<string>(type: "text", nullable: false),
                Payload = table.Column<string>(type: "jsonb", nullable: false),
                Revision = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Workspaces", x => x.TenantId));
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.DropTable(name: "Workspaces", schema: "geo");
    }
}
