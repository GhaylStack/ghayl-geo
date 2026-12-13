# Ghayl Geo

Open **Ghayl Geo** at `/geo` in the organization dashboard. This is a connected point register for inspectors. The local WGS84 grid draws registered assets without calling a public tile or geocoding service. A reachable application server is required.

## Inspect an asset in Muscat

1. Register A-01, “Community hall”, category “Facilities”, longitude 58.4059 and latitude 23.5880. Register A-02 at 58.4200, 23.5900. Use decimal degrees and check the coordinate order before saving.
2. Select a numbered marker or the corresponding list row. East stays on the right in Arabic and English. The grid recenters for the filtered set. Overlapping points can always be selected from the list.
3. Record **Needs repair** and a finding. Filter to that condition. With export permission, download the matching GeoJSON and verify a single Point with coordinates [58.4059, 23.5880]. Author IDs and notes are omitted from the export.
4. Record **Good condition**. Return to **All** and verify the two dated inspections, newest first. The latest saved observation determines the condition. Author IDs come from the server.

## Access and API

Under `Permissions.Geo.Workspace`, grant View to read GET `/api/v1/geo/workspace`. Add Manage for POST `/api/v1/geo/manage` to register assets, Inspect for POST `/api/v1/geo/update` to append inspections and Export for GET `/api/v1/geo/export?condition=repair`. Omit condition to export all. Other filters are good and unknown. Grant all four for the walkthrough. View exposes all tenant records, including locations and findings. Export controls the download endpoint only. Do not grant View where individual locations must remain hidden.

Send the workspace revision with writes. A stale revision returns 409. Reload and reapply the change. Invalid points, duplicate codes or capacity violations return 422. The limits are 1,000 assets, 3,000 inspections and 4,000,000 serialized characters per tenant. Codes are unique ignoring case and surrounding spaces. No correction or deletion workflow is included.

## Deployment and verification

Back up each affected tenant database before running DbMigrator with schema privileges. Migration `20261213000100_InitialGeo` adds `geo."Workspaces"` with a tenant primary key, JSONB payload and revision. The API needs ordinary data access. No demo assets are seeded. A rollback drops the table. Stop writes, archive it and test restoring the backup separately before recovery.

Run `dotnet test src/Tests/Geo.Tests/Geo.Tests.csproj -c Release` for domain and SQLite isolation tests. Verify PostgreSQL persistence after restart, permission denial, tenant switching, concurrent edits, disconnected saves, Arabic and English, narrow screens and both themes on a test deployment.

The grid is schematic. Avoid distance or area measurements. There is no imagery, bulk import, offline edit queue, GPS tracking, telemetry or digital twin. Review attribution, caching and redistribution rights before adding any basemap. Public OSM raster tiles prohibit offline prefetching.
