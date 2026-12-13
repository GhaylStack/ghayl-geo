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
