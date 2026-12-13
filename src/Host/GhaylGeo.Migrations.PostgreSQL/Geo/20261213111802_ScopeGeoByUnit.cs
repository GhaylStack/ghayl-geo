using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GhaylGeo.Migrations.PostgreSQL.Geo;

/// <inheritdoc />
public partial class ScopeGeoByUnit : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.DropPrimaryKey(
            name: "PK_Workspaces",
            schema: "geo",
            table: "Workspaces");

        migrationBuilder.AddColumn<Guid>(
            name: "UnitId",
            schema: "geo",
            table: "Workspaces",
            type: "uuid",
            nullable: false,
            defaultValue: Guid.Empty);

        migrationBuilder.AddPrimaryKey(
            name: "PK_Workspaces",
            schema: "geo",
            table: "Workspaces",
            columns: new[] { "TenantId", "UnitId" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        ArgumentNullException.ThrowIfNull(migrationBuilder);
        migrationBuilder.Sql("""
            LOCK TABLE geo."Workspaces" IN ACCESS EXCLUSIVE MODE;
            DO $$ BEGIN
                IF EXISTS (SELECT 1 FROM geo."Workspaces" WHERE "UnitId" <> '00000000-0000-0000-0000-000000000000') THEN
                    RAISE EXCEPTION 'Archive unit registers before reverting Geo scope';
                END IF;
            END $$;
            """);
        migrationBuilder.DropPrimaryKey(
            name: "PK_Workspaces",
            schema: "geo",
            table: "Workspaces");

        migrationBuilder.DropColumn(
            name: "UnitId",
            schema: "geo",
            table: "Workspaces");

        migrationBuilder.AddPrimaryKey(
            name: "PK_Workspaces",
            schema: "geo",
            table: "Workspaces",
            column: "TenantId");
    }
}
