# Ghayl Geo · Windows verification

2026-12-13 · Windows, .NET SDK 11.0.101, Python 3.13.16, Docker Engine 29.10.1. Independent checkouts from the private implementation branch. Each result below applies only to its linked revision.

تخص النتائج الالتزام المحدد في كل قسم. لا تثبت هذه الفحوص نجاح GitHub Actions أو اكتمال متطلبات الإصدار.

## Commands

Run from a clean repository root with Python UTF-8 mode enabled. The HTTP step requires the source gate and a successful unit suite.

```powershell
$env:PYTHONUTF8=1
$env:DOTNET_PROCESSOR_COUNT=4
python scripts/validate-repository.py
python .github/scripts/check-product.py
dotnet test src/Tests/Geo.Tests/Geo.Tests.csproj -c Release --logger 'trx;LogFileName=unit.trx'
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter 'FullyQualifiedName~GeoWorkspaceHttpTests' --blame-hang-timeout 8min --blame-hang-dump-type none --logger 'trx;LogFileName=http.trx'
```

## [a27da4f7f489](https://github.com/GhaylStack/ghayl-geo/commit/a27da4f7f4891fef2a72784f830196f8cc8cf226)

Bilingual documentation, product metadata, XML and source provenance validated.
Verified GhaylGeo source, migration and test selection.

**unit** · 10/10 passed. Exit code 0.

- Passed · `Geo.Tests.FieldTests.Import_reports_the_bad_row_without_persisting_earlier_rows(type: "Point", coordinates: "[0,null]")`
- Passed · `Geo.Tests.FieldTests.Import_reports_the_bad_row_without_persisting_earlier_rows(type: "Point", coordinates: "[0,91]")`
- Passed · `Geo.Tests.FieldTests.Capacity_and_filtered_export_preserve_private_fields`
- Passed · `Geo.Tests.FieldTests.Import_reports_the_bad_row_without_persisting_earlier_rows(type: "Point", coordinates: "[181,0]")`
- Passed · `Geo.Tests.FieldTests.Import_reports_the_bad_row_without_persisting_earlier_rows(type: "Point", coordinates: "[0]")`
- Passed · `Geo.Tests.IsolationTests.Tenant_filters_and_revision_checks_prevent_lost_updates`
- Passed · `Geo.Tests.WorkspaceTests.Export_filters_latest_observation_and_preserves_longitude_first`
- Passed · `Geo.Tests.FieldTests.Import_reports_the_bad_row_without_persisting_earlier_rows(type: "Point", coordinates: "[\"58\",23]")`
- Passed · `Geo.Tests.FieldTests.Import_reports_the_bad_row_without_persisting_earlier_rows(type: "Polygon", coordinates: "[58,23]")`
- Passed · `Geo.Tests.FieldTests.Import_reports_the_bad_row_without_persisting_earlier_rows(type: "Point", coordinates: "[0,1,2]")`

**http** · 2/2 passed. Exit code 0.

- Passed · `Integration.Tests.Tests.Geo.GeoWorkspaceHttpTests.Persisted_workspace_requires_grants_and_never_crosses_tenants`
- Passed · `Integration.Tests.Tests.Geo.GeoWorkspaceHttpTests.Unit_import_private_photo_retry_and_revocation`

## [a3a3ffd9c8ea](https://github.com/GhaylStack/ghayl-geo/commit/a3a3ffd9c8ea963308ec6e779d8fe1c03d87f616)

Bilingual documentation, product metadata, XML and source provenance validated.
Verified GhaylGeo source, migration and test selection.

**unit** · 2/2 passed. Exit code 0.

- Passed · `Geo.Tests.IsolationTests.Tenant_filters_and_revision_checks_prevent_lost_updates`
- Passed · `Geo.Tests.WorkspaceTests.Export_filters_latest_observation_and_preserves_longitude_first`

**http** · 1/1 passed. Exit code 0.

- Passed · `Integration.Tests.Tests.Geo.GeoWorkspaceHttpTests.Persisted_workspace_requires_grants_and_never_crosses_tenants`

## [1cd63d430c64](https://github.com/GhaylStack/ghayl-geo/commit/1cd63d430c640bb2441f97e6e191efe26cb620cf)

Bilingual documentation, product metadata, XML and source provenance validated.
Verified GhaylGeo source, migration and test selection.

**unit** · 1/2 passed. Exit code 1.

- Passed · `Geo.Tests.WorkspaceTests.Export_filters_latest_observation_and_preserves_longitude_first`
- Failed · `Geo.Tests.IsolationTests.Tenant_filters_and_revision_checks_prevent_lost_updates`

http · no completed run recorded.

## Remaining checks

Re-run on the integrated head. Complete architecture, both web builds, live bilingual browser journeys, backup and restore, load tests and release verification. See [release scope](FEATURE-MATRIX.md).

## Handbook and launcher preflight

[Implementation 20881ddcbb58](https://github.com/GhaylStack/ghayl-geo/commit/20881ddcbb58eda58bc5f25b8b8aa14512bd1a44) with the docs/.gitattributes LF rule from this review. Windows, Node 26.14.0, npm 11.21.3. The archive SHA-256 matched the Node distribution manifest.

CheckOnly detected the SDK, Node and Docker Linux engine. It warned about PATH length. It starts no services.

Generated 22 HTML pages. Checked 584 local references, Arabic RTL and English LTR markup, and coverage of both search indexes. No changed or untracked site files after regeneration. External links and browser interactions need separate checks.

Use a fresh checkout containing both branches so the line-ending rule applies.

```powershell
.\run-local.cmd -CheckOnly
npm ci --ignore-scripts --no-audit --no-fund
node scripts/build-docs.mjs
python -X utf8 scripts/check-handbook.py
git diff --exit-code -- site
git ls-files --others --exclude-standard -- site
```
