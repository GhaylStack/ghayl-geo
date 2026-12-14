# Deployment

Rehearse a database upgrade on disposable tenant copies before considering a rollout.

## Migration review

`GeoDbContext` · `InitialGeo` + `ScopeGeoByUnit` · `src/Host/GhaylGeo.Migrations.PostgreSQL/Geo`

Inspect the checked-in migration and model snapshot.

Back up the tenant catalog and every affected tenant database. Test a restore with matching application binaries. Keep secrets in the deployment secret store. Run the one-shot migrator with DDL privileges and the API with a separate restricted identity.

```sh
dotnet run --project src/Host/GhaylGeo.DbMigrator -c Release
```

## Verification and rollback

Run the migrator again and verify no pending migrations. Review role grants before testing.

`Permissions.Geo.Workspace.View` · `Permissions.Geo.Workspace.Manage` · `Permissions.Geo.Workspace.Inspect` · `Permissions.Geo.Workspace.Export`

Register A-01 in Muscat at longitude 58.4059 and latitude 23.5880. Record a repair need and check the exported coordinate order.

If verification fails, stop writes. Preserve current data, reconcile changes after the backup and restore the matching application and database versions. Compare tenant record counts and access checks before reopening.

## Upgrade and recovery

Stop writes for a maintenance window. Migration `20261213111802_ScopeGeoByUnit` takes a table lock, adds UnitId with the zero UUID default for existing records and rebuilds the primary key on TenantId and UnitId. Review the previous shared register before granting View. Run these steps on a disposable target with the connection injected through the secret store. Repeat the database backup per tenant and retain a matching private object-store snapshot and encryption keys separately.

```sh
pg_dump -Fc -f before.dump
dotnet run --project src/Host/GhaylGeo.DbMigrator -c Release -- apply
dotnet run --project src/Host/GhaylGeo.DbMigrator -c Release -- list-pending
pg_restore --exit-on-error -d isolated_empty_database before.dump
```

Use a new empty restore database. Verify row counts, revisions, coordinate order and access to referenced objects with two test accounts. Compare private file hashes. Re-run the migrator and validate API readiness before resuming traffic. The down migration refuses any nonzero unit ID to avoid merging or disclosing data. Preserve subsequent writes and restore a consistent snapshot with compatible binaries if rollback is necessary.

## Storage, audit and map approval

Require HTTPS, the private Files bucket, allowed upload origins, scanning, restricted audit storage and an approved URL lifetime. Confirm `/geo-field/index.html` and `/geo-field/sw.js` are served as static files with correct MIME types. The worker scope must remain `/geo-field/`. Never cache API responses in it. Treat failed-delivery audit files as private operational data. Monitor retries, drops and orphaned uploads.

The built-in grid uses register positions and no external map. Before enabling any provider record the owner, endpoint, data residency, transmitted fields, attribution in both directions, fonts and style licenses, retention, redistribution, export and offline rights, quotas, cost approval, expiry and fallback test. No provider is approved here. The [OSMF tile policy](https://operations.osmfoundation.org/policies/tiles/) forbids bulk downloads and offline prefetch. Review [OpenStreetMap attribution](https://www.openstreetmap.org/copyright) separately for data use.
