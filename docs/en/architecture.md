# Architecture

The tenant dashboard calls versioned ASP.NET Core endpoints in one modular application.

## Request path

1. `/geo` → `clients/dashboard/src/pages/geo/page.tsx`
2. `GET /api/v1/geo/workspace` · `POST /api/v1/geo/manage`
3. `src/Modules/Geo/Modules.Geo` → `GeoDbContext` → PostgreSQL 18.7

Use the second write endpoint for operational updates. `POST /api/v1/geo/update` · `GET /api/v1/geo/export?condition=repair`

## Permissions and storage

`Permissions.Geo.Workspace.View` · `Permissions.Geo.Workspace.Manage` · `Permissions.Geo.Workspace.Inspect` · `Permissions.Geo.Workspace.Export`

The shared register is visible to every tenant user with Geo View. Choose a restricted unit before entering sensitive positions. Unit registers require current organization grants.

Each tenant and unit pair has one JSONB register. The zero UUID denotes the legacy shared register. The revision protects the entire row. Reload on HTTP 409 before reapplying an edit, even if the other writer changed a different record.

The API and DbMigrator share module registration. Apply migrations through DbMigrator. Use Contracts for cross-module references.

[GitHub](https://github.com/GhaylStack/ghayl-geo/tree/codex/ghayl-experience/src/Modules/Geo) · [Development](development.md)
