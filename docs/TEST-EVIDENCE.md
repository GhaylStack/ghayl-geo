# Ghayl Geo verification record

[Actions](https://github.com/GhaylStack/ghayl-geo/actions) · [English procedure](en/testing.md) · [إجراءات التحقق](ar/testing.md)

This file lists the evidence required for a candidate commit. No CI outcome is asserted here. Check the run for that exact commit and record failed or skipped jobs separately.

لا يثبت وجود أوامر الاختبار نجاحها. طابق معرّف النسخة مع تشغيل GitHub Actions وأرفق النتائج الفعلية وسجّل أي إخفاق أو تخطٍّ.

| Check | Evidence to retain |
| --- | --- |
| Foundation | Pinned commit `8de49efb83121816f5842628946ce6a6096fc94b`, prepared solution and reviewed `InitialGeo` migration |
| Domain | Release build, architecture report and `Geo.Tests` results |
| Persistence | Docker-backed integration report with `FullyQualifiedName~GeoWorkspaceHttpTests` and tenant isolation results |
| Browser | Chromium report and screenshots for `tests/geo/workspace.spec.ts`. HTTP is mocked. |
| Deployment | PostgreSQL upgrade, restart, second migration and backup restoration with synthetic records |

## Live acceptance

Register A-01 in Muscat at longitude 58.4059 and latitude 23.5880. Record a repair need and check the exported coordinate order.

سجّل A-01 في مسقط عند خط الطول 58.4059 وخط العرض 23.5880، وسجّل حاجته إلى إصلاح وراجع ترتيب الإحداثيات في الملف.

```sh
dotnet build src/GhaylGeo.slnx -c Release -warnaserror
dotnet test src/Tests/Geo.Tests/Geo.Tests.csproj -c Release
dotnet test src/Tests/Architecture.Tests/Architecture.Tests.csproj -c Release
dotnet test src/Tests/Integration.Tests/Integration.Tests.csproj -c Release --filter "FullyQualifiedName~GeoWorkspaceHttpTests"
npm ci --prefix clients/dashboard
npm run build --prefix clients/dashboard
npm run lint --prefix clients/dashboard
cd clients/dashboard
npx --no-install playwright install chromium
npm run test:e2e -- --project=chromium tests/geo/workspace.spec.ts
```

## 2026-12-13 · Linux x64 · private candidate

Application tree [bee7edf](https://github.com/GhaylStack/ghayl-geo/commit/bee7edfdb05b7bc215e62acaaea60f617c1eb213) · Git tree `88c5b30cc182067c32aa9ac4e83ad4e3c5a35e60`. The local code commit and the GitHub connector commit have identical trees. Documentation changes follow that commit. Results apply to the identified code and fixtures only.

اجتاز المصدر المحدد ٢٩٣ اختبار ‎.NET، منها ١٤٧ حالة تكامل، دون فشل أو تخطٍّ في المجموعات المحددة. اجتاز Chromium أيضًا حالتين بواجهات خلفية محاكية. لا تشمل هذه الأعداد جميع اختبارات المنصة أو بدء Aspire بالكامل على Windows وLinux.

| Check | Observed result |
| --- | --- |
| Preparation | Verified pinned starter HEAD and packed 1.1.0. Bootstrap copied 2,995 files without overwriting overlays. Integration rerun produced no changes. InitialGeo already existed, no generation plan. EF generated ScopeGeoByUnit separately. |
| SDK / Node | 11.0.101 and 26.14.0. Release solution build succeeded with 0 warnings and 0 errors. EF tooling 11.0.0 warned about runtime 11.0.1. No pending Geo model changes. |
| .NET tests | 11 Geo including SQLite isolation and limits, 64 architecture, 71 auditing, 147 integration. Total 293 passed, 0 failed, 0 skipped. TRX selection validated by check-product.py. Test platform emitted a temporary artifacts directory fallback message. |
| Integration breakdown | 72 Files, 49 Auditing, 18 Sessions, 5 Organizations and 3 Geo. Disposable postgres:18.7-alpine and rustfs/rustfs:1.0.7. Tested two tenants, live grant and revocation, read-only denial, atomic duplicate rollback, stale writes, unchanged retry IDs, filtered export, image header rejection and exact downloaded bytes. |
| Browser with API | One of the three Geo tests serves dashboard dist on loopback. Playwright forwards actual HTTP requests and bearer headers to ASP.NET TestServer. Realtime negotiation is excluded. Two disconnected page reloads, two encrypted queued observations, two sync attempts, exactly two persisted records. A third visit stopped on relocation. No external HTTP host during the field scenario. Browser process restart and physical GPS remain open. |
| Route browser | Two additional Playwright tests with mocked HTTP passed in Chromium 159.0.8154.6. Inspected phone screenshots at 390 × 844, Arabic dark and English light. Verified eastward orientation, keyboard selection, filtering, no horizontal overflow and viewer controls. |
| Web | npm ci and builds succeeded on both clients. ESLint returned 0 errors, 12 dashboard warnings and 8 admin warnings. Root docs install and render produced 18 articles and 22 HTML files. Verified 490 local href/src references. |
| Dependencies | npm audit returned 0 reported vulnerabilities in each of root, admin, dashboard. NuGet listed 65 projects with no reported vulnerable packages including transitive dependencies. Reports reflect the configured feeds on this date. |
| Capacity sample | One Release in-memory run created 1,000 assets and 3,000 inspections in 148 ms, serialized 1,000 exported features in 5 ms and rejected overflow. No network or database latency is included. |
| Clean checkout | A fresh remote clone at db7c1df restored and built with the pinned tools. 11 Geo, 64 architecture and 93 focused integration cases passed before the separate audit masking change. These counts overlap the final suite. |
| Recovery | DbMigrator apply --seed, apply and list-pending all exited 0. Catalog reported 0 pending. The tenant table had four columns. Separate EF SQL rehearsal created both migrations, inserted a synthetic point at [58.4059,23.588], dumped, restarted PostgreSQL and restored into a new database. Row hashes matched. Down to InitialGeo and back preserved the shared point. No production data or object-store restore was used. |

### Reproduction

Use disposable databases and isolated test credentials. The following commands run from the repository root with the pinned tools installed.

```sh
python3 scripts/bootstrap-foundation.py ../starter
python3 scripts/integrate-product.py
python3 scripts/validate-repository.py
python3 scripts/prepare-migrations.py
python3 .github/scripts/check-product.py
npm ci --ignore-scripts --no-audit --no-fund
node scripts/build-docs.mjs
npm audit --json
for app in dashboard admin; do
  npm ci --prefix clients/$app
  npm run build --prefix clients/$app
  npm run lint --prefix clients/$app
  npm audit --prefix clients/$app --json
done
(cd clients/dashboard && npx --no-install playwright install chromium && npm run test:e2e -- --project=chromium tests/geo/workspace.spec.ts)
export GEO_DASHBOARD_DIST="$PWD/clients/dashboard/dist"
dotnet restore src/GhaylGeo.slnx
dotnet build src/GhaylGeo.slnx -c Release --no-restore -warnaserror
dotnet package list --project src/GhaylGeo.slnx --vulnerable --include-transitive --no-restore
dotnet tool restore
export ASPNETCORE_ENVIRONMENT=Development DOTNET_ENVIRONMENT=Development
dotnet ef migrations has-pending-model-changes --project src/Host/GhaylGeo.Migrations.PostgreSQL --startup-project src/Host/GhaylGeo.Api --context GeoDbContext --configuration Release --no-build
for t in Architecture.Tests Geo.Tests Auditing.Tests Integration.Tests; do
  args=()
  if [[ "$t" = Integration.Tests ]]; then
    args+=(--filter 'FullyQualifiedName~GeoWorkspaceHttpTests|FullyQualifiedName~GeoBrowserTests|FullyQualifiedName~Tests.Files.|FullyQualifiedName~Tests.Sessions.|FullyQualifiedName~Tests.Auditing.|FullyQualifiedName~Tests.Organizations.')
  fi
  dotnet test src/Tests/$t -c Release --no-build "${args[@]}" --logger "trx;LogFileName=$t.trx" --results-directory "$PWD/TestResults"
done
python3 .github/scripts/check-product.py --results
```

For the schema rehearsal use `dotnet ef migrations script` with the same project, host and context, then `psql -v ON_ERROR_STOP=1`, `pg_dump -Fc`, `docker restart`, `pg_restore --exit-on-error` and `diff` of the two `md5(row_to_json(w)::text)` results. See [operations](en/deployment.md) and [دليل التشغيل](ar/deployment.md).

### Unverified gates

The clean Linux launcher reached Aspire and a healthy Mailpit, then failed to build serviced dependency images. Direct Docker retries returned connection refused from proxy.golang.org for gosu and TLS errors fetching Alpine indexes for Valkey and RustFS. No TLS or package checks were disabled. The integration fixtures use upstream disposable images. Windows was unavailable in this environment. [Prepare](https://github.com/GhaylStack/ghayl-geo/actions/runs/49101497874) and [Product CI](https://github.com/GhaylStack/ghayl-geo/actions/runs/49101497892) failed on the original foundation commit. The coordinator reported account billing limits. No hosted pass is claimed for the draft.

تعذّر تشغيل كامل الحزمة بسبب اتصال بناء الصور بمستودعات Go وAlpine. لم تتوفر بيئة Windows. لم تُخفّف فحوص الحزم أو الشهادات. راجع [بوابات الإصدار](../RELEASE-CHECKLIST.md) قبل أي اعتماد.

## Windows follow-up · 2026-12-13

Without a PYTHONUTF8 override, `python scripts/validate-repository.py`, `python .github/scripts/check-product.py` and `git diff --check` passed on the implementation changes.

After the [second QA cycle](https://github.com/GhaylStack/ghayl-geo/blob/9b40be4/docs/QA-CYCLE-2.md) at `9b40be4`, field sync checks the encrypted copy, session and fixed expiry again after review and before each send. A storage event resets stale review prompts. GPS readings older than 60 seconds or with future or invalid times get a bilingual retry message. Both Python gates now read text as UTF-8 explicitly.

Windows, Node 26.13.1, `node --test --test-timeout=20000 scripts/geo-vault.test.mjs` passed 4/4, zero skips. The first run stalled after expiry with synchronous lock callbacks. Async callbacks fixed the rerun. Tests use Web Crypto, Web Locks and simulated local storage for stale writers, deadline and extension, sign-out and quota retry. The pinned runtime is 26.14.0.

تُراجع صلاحية المنطقة والجلسة قبل إرسال كل فحص. اجتازت اختبارات التخزين الأربع محليًا، ويبقى التحقق على جهاز ميداني.

Recheck tests/geo/workspace.spec.ts, GeoBrowserTests and the field page on the pinned runtime. Verify stale GPS and permission denial on physical devices, suspended tabs and service worker upgrade with a pending visit.


## Windows laptop verification · a56590e

Existing Windows 11 Pro, SDK 11.0.101, Docker Linux 29.10.1, PostgreSQL 18.7, RustFS 1.0.7, Node 26.13.1, Playwright 1.65.2. Baseline **a56590e**. Launcher preflight passed.

- Source and test selection passed with Python 3.13.16 using the default Windows encoding environment. Release solution build passed with -warnaserror. Geo.Tests 13/13, Architecture.Tests 64/64, HTTP filter FullyQualifiedName~GeoWorkspaceHttpTests 2/2. Separate session, file, health and organization HTTP filter 106/106. Counts are passed/total.
- Both web clients built. npm audit reported zero known vulnerabilities per client. The transitive NuGet scan returned no vulnerable packages across 65 projects.
- Chromium, one worker, tests/geo/workspace.spec.ts with mocked routes, 2 passed. The original long Windows PATH prevented command resolution. Retried with a process-local PATH and an isolated Vite port. Mocked SignalR warnings do not establish a live connection.
- Separate disposable services used random loopback ports. DbMigrator apply passed twice. pg_dump and pg_restore into another database on the same instance produced identical sorted schema/table inventories (60 tables). This checks the inventory only.
- A separate seeded run reached /health/ready HTTP 200. Chromium signed in with two independent Acme tenant administrator sessions at 360 px Arabic RTL and 1440 px English LTR, read the authenticated profile and opened /geo without horizontal overflow. On a separate empty PostgreSQL fixture, EF generated the reverse SQL and psql executed it with ON_ERROR_STOP. DbMigrator then restored the original schema, table, column name, type and nullability inventory. Result: reversed 20261213111802_ScopeGeoByUnit to 20261213000100_InitialGeo reapplied 643 columns. No operational data was downgraded. A signed-in browser created a synthetic record through the dashboard API client, reloaded and confirmed it persisted. Baseline a56590e passed 62/64 architecture tests. GetPrivateEvidenceEndpoint now returns RouteHandlerBuilder and follows the required verb convention. Release, every listed .NET suite, live login, scoped import and reload passed again at 89a9b6b. The separate GeoBrowserTests offline restart and double-sync scenario passed 1/1 with GEO_DASHBOARD_DIST set. Browser mocks, schema and dependency checks refer to a56590e. No database, dependency or client code changed between those commits.

Reproduce from the solution root using the project and filters in product.json. Use dotnet build src/GhaylGeo.slnx -c Release -warnaserror -m:2, dotnet test for each project with -c Release --no-build and the indicated filters, npm run build per client and the Chromium product spec with --workers=1. The live probe ran the Release API and Vite directly with test-only PostgreSQL, Valkey, RustFS and Mailpit. No stock Aspire startup, clean OS install, production data rollback, off-host object recovery or final CI pass is inferred.

## Field and photo candidate · 0f51c48

Only `git diff --cached --check` ran before this checkpoint. No build or suite result is attributed to this SHA yet. [Acceptance ledger](ACCEPTANCE.md). The new browser fixture forwards authenticated API traffic to the ASP.NET test host. It deliberately drops two successful update replies, injects a stale GPS callback, simulates quota exhaustion and upgrades an earlier cache version. The ClamAV protocol test uses a loopback fixture. It does not verify a signature database.

## Candidate HTTP

Windows 11, SDK 11.0.101, Node 26.13.1, two .NET processors, PostgreSQL 18.7 and RustFS 1.0.7 in disposable Docker services. Source and test-selection gates passed at `1da7a1b`. The initial Release build failed on CA2000 and S4581 in test fixtures. The rerun at `3ec07e9` passed with zero warnings and errors. Geo.Tests passed 17/17 and Architecture.Tests 64/64. The first integration run passed 30/31 with zero skips. The browser failure and fix are recorded below.

- GeoWorkspaceHttpTests passed 3/3. View-only and foreign writes, unauthorized exports, all three scoped field grants, grant revocation, transactional duplicate rejection, concurrent retry and private photo access were checked. The test asserted the configured WindowsDefender engine, rejected invalid, truncated and metadata-bearing uploads, and compared approved bytes after a subsequent staging write. A different asset could not bind the evidence. Revocation denied both metadata and authenticated downloads. No infected sample was used.
- Unit cases covered longitude 181, latitude 91, missing and non-numeric coordinates, unsupported geometry, pixel decoding, JPEG metadata, size mismatches, trailing bytes and malformed or unavailable scanner responses. An additional size boundary assertion at `830949e` used a closed stream to verify rejection of a 5,242,881-byte declaration before any read. The initial synchronous disposal raised CA1849 and S6966. Async disposal fixed the warnings-as-errors build of Geo.Tests with --no-dependencies. The rerun passed 17/17. The ClamAV test used a loopback protocol fixture. A real clamd process requires separate validation.
- TenantHeaderOverrideTests 8/8, PermissionCacheInvalidationTests 5/5, TenantThemeTests 12/12 and TenantThemeCacheTests 1/1 passed. The identity and scope changes from `eee7248` and `c8ba45a` were included.
- GeoLoadTests 1/1. Importing 1,000 points took 262.9 ms. The test inserted 3,000 observations directly, rejected both overflows and checked 250 filtered features. Ten batches of four concurrent reads produced p50/p95/max 442.5/1309.3/1337.8 ms. Forty filtered exports gave 299.7/1461.6/1496.2 ms. These are shared laptop samples using the ASP.NET test host under concurrent QA load.

## Candidate browser

Node at `1da7a1b` passed 6/6 vault tests. Cases include a same-tenant account swap, concurrent writers, expiry, sign-out, quota and denial cleanup after a newer write. The browser test at `3ec07e9` timed out on the last relocation confirmation. Disabling the form before collecting selections omitted checked visits. Commit `d21d311` captures the choices on submit. TypeScript and Vite rebuilt the dashboard. GeoBrowserTests alone then passed 1/1 in 55 seconds with no skip and the same backend.

Chromium used a persistent profile at 390 px. Requests were forwarded to the authenticated ASP.NET test host. The test selected coincident points by keyboard, rejected a stale area export, preserved manual input on denied, stale and fresh GPS callbacks, and displayed accuracy. GPS values and quota failure were injected. Two visits survived tab contention, offline browser process restart, cache v2 to v3 worker update and two syncs. The worker update used an earlier cache name with the current shell. Two intentionally dropped successful responses yielded one extra inspection after retries. Map, list and downloaded GeoJSON matched without private fields. An unchanged site synced while the moved visit remained pending until checked. Expiry and role revocation on reconnect prevented unlock. No external page request was observed.

At `08befbc`, the separate Chromium mocked-route suite passed 3/3 with one worker. This covered Arabic RTL dark, English LTR light, keyboard and eastward orientation at 390 px, longitude-first import preview and dashboard sign-out locking another field tab. Mocks do not prove API behavior. At `cdbd3dc` the regenerated handbook passed 22 pages and 584 local references with the read-only scope branch checker.

## Candidate restart

At `d21d311` the isolated Windows harness ran DbMigrator apply with seed, seed-demo, the Release API and Vite on ports 16720 and 16721. Readiness returned 200. Chromium signed into a synthetic tenant in Arabic RTL at 360 px and English LTR at 1440 px. It imported two points via the authenticated client, posted Arabic repair and good notes with identical retries, and checked both dates, author presence, order, IDs, category and Arabic search, an empty intersection and eastward marker orientation. After terminating and restarting the API process against the same disposable services, a fresh login in both languages read the same two observations. This checks process restart on one host. Database and object restoration require separate verification.

## Reproduce the candidate checks

Run from a restored checkout on an isolated Windows machine with Defender active and local Docker resources. Use the script from the scope branch only as a read-only checker. The private live harness uses temporary test credentials and is separate from the checked-in browser fixture.

```powershell
$env:DOTNET_PROCESSOR_COUNT='2'
$env:Geo__EvidenceScanner='WindowsDefender'
$env:GEO_DASHBOARD_DIST="$PWD/clients/dashboard/dist"
python scripts/validate-repository.py
python .github/scripts/check-product.py
node --test --test-timeout=20000 scripts/geo-vault.test.mjs
dotnet build src/GhaylGeo.slnx -c Release -warnaserror --no-restore -m:2
dotnet test src/Tests/Geo.Tests -c Release --no-build
dotnet test src/Tests/Architecture.Tests -c Release --no-build
npm run build --prefix clients/dashboard
dotnet test src/Tests/Integration.Tests -c Release --no-build --filter 'FullyQualifiedName~Tests.Geo.|FullyQualifiedName~TenantHeaderOverrideTests|FullyQualifiedName~PermissionCacheInvalidationTests|FullyQualifiedName~TenantThemeCacheTests|FullyQualifiedName~TenantThemeTests'
dotnet test src/Tests/Integration.Tests -c Release --no-build --filter 'FullyQualifiedName~GeoBrowserTests'
npm run test:e2e --prefix clients/dashboard -- --project=chromium --workers=1 tests/geo/workspace.spec.ts
node scripts/build-docs.mjs
git show origin/codex/release-scope:scripts/check-handbook.py | python -X utf8 -
```

The local run invoked tsc and Vite directly and used an isolated Playwright config on 16721. The equivalent project scripts above use their default port. No physical-device, Linux scanner, hosted CI or production pass is claimed by this run.

## Populated recovery rehearsal Â· 4e5a23a

Loaded synthetic capacity data by SQL, retaining an inspection with a private PNG uploaded via the application. After paired restore the authorized workspace returned 1000 points and 3000 inspections. Verified every GeoJSON feature ID and coordinate pair and the original photo bytes. Overflow attempts for an asset and a finding both returned 422 with no revision change. One authenticated read took 285 ms and export 153 ms on this machine. These are individual observations, not percentiles.

The private photo route used a separate loopback ClamAV container. The daemon reported ClamAV 1.5.5/28196/Sun Nov 29 06:25:42 2026. This verifies scanner interoperability only. Refresh and verify signature age before deployment. Windows Defender evidence remains separate.

Populated rollback exited nonzero at the ScopeGeoByUnit guard. It requires archiving scoped registers before reversal. Database and file recovery completed independently.

Used isolated Windows Release binaries, PostgreSQL 18.7, Valkey and RustFS with synthetic data. Signed in, finalized a private file, checked its downloaded SHA-256 and denied metadata and download to another tenant. Stopped the writer, captured the database with pg_dump -Fc and read the object inventory. Restored the dump to a populated rehearsal copy before executing reverse SQL only on that copy. The reverse migration was refused by PostgreSQL.

Used pg_restore --exit-on-error with a fresh empty target and a separate object store. Compared deterministic row SHA-256 values for all 72 application and infrastructure tables, 1018 rows including 254 audit entries. Manifest SHA-256 was c620afa7eb67522a2916ba0c3c1332ed3498003482d6a3383e94374adf218fdc. All 2 object digests matched. Reapplied migrations and restarted with fresh Valkey. Owner read and digest passed again, both cross-tenant access attempts were denied. Stopping the restored database yielded 503 on readiness and 200 on liveness. The source snapshot was unchanged.

For rollback, suspend writes and jobs. Preserve the failed state and reconcile subsequent writes before reopening. Restore the matching binaries, databases and object versions to a fresh environment and compare row digests, audit history and permission checks. Do not run destructive reverse SQL on operational data. An independent recovery host is still required.

## Button contrast and focus at f6ad8c1

The default button inherited bright preset fills and a translucent focus ring. The shared component now limits background lightness and chroma while retaining the hue, uses white text and offsets the solid foreground outline by 3 px. This includes the admin signal alias.

Both clients built with npm run build. Both lint processes exited 0. The existing Fast Refresh warnings remain (dashboard 12, admin 8). With production CSS and classes read from the actual Button component, a Chromium keyboard fixture used Tab and checked focus-visible with a solid 3 px outline and 3 px gap on a card. Covered 6 dashboard accents in both themes and 7 admin accents in both themes for the default and signal variants. All 40 states passed. Minimum computed text contrast 5.78 to 1, modeled at 1.05 hover brightness 5.35 to 1 and focus outline against card 15.67 to 1. This focused fixture complements connected browser evidence. It does not certify every screen, custom palette or assistive technology.

## Local aerial imagery · 2026-12-14 · 00a9471

Windows with Node 26.13.1 and Chromium. The dashboard TypeScript build and production Vite build passed. Targeted lint on the Geo page, field pack, raster controls and aerial test exited 0. Node vault tests passed 6/6. The handbook rendered 18 articles, and 22 HTML pages with 586 local references passed validation. The coordinator owns the separate landing page.

A single Chromium worker exercised the production preview on 127.0.0.1 ports 19252–19254. Geo workspace tests and the new synthetic raster tests passed 5/5. Both imagery cases passed again with an operator-provided NASA EOSDIS GIBS MODIS Terra Corrected Reflectance True Color JPEG over Oman, dated 2024-01-15. The supplied image measured 1024 × 768 pixels, with west 57, south 22, east 60 and north 24.25 degrees. The operator supplied the credit and permission label. No imagery or real credentials are included in the repository.

Arabic RTL at 360 px and English LTR at 1280 px rejected reversed bounds and placed the two synthetic points within one CSS pixel of their expected positions. A real service worker reloaded the encrypted area offline. The decoded image, source, license, visibility toggle and pending visit worked without network access. Offline grid captures in both languages showed the coastline beneath the markers. Cache Storage held only the six static allowlisted files. No third-party request was observed. A simulated 401 on the next save locked the page and preserved the previous encrypted packet.

To repeat, run `node --test --test-timeout=20000 scripts/geo-vault.test.mjs` at repository root. In `clients/dashboard` run `npm run build` and `npm run test:e2e -- --project=chromium --workers=1 tests/geo/`. For the optional second run set `GEO_OMAN_TEST_IMAGE` to the local test JPEG path and select `tests/geo/aerial.spec.ts`. The normal test configuration uses Vite dev. This run used a local Playwright configuration pointing to Vite preview with the built dashboard. Identity, workspace, export and permission replies were mocked. No Docker or new backend run is claimed for this client-only feature. The existing C# browser fixture now targets cache v3 to v4 and still needs a rerun. No inference about sensor accuracy, imagery registration quality or production licensing follows from these checks.

## Local GeoJSON layers

Windows, 2026-12-14. Client implementation `7ccc886` on `codex/geo-release`. No runtime API, schema, permission or third-party service changes. TypeScript and Vite production build succeeded. Targeted ESLint on the affected dashboard modules and Geo browser specs exited 0.

- `node --test scripts/geo-geometry.test.mjs` passed 7/7. Fixtures cover longitude and latitude bounds, malformed positions and lines, unclosed, backtracking and crossing rings, touching, nested and exterior holes, ring winding, boundary inclusion, nearest line segment, point radius, feature limits and GeoJSON round trips.
- Chromium, one worker, Vite preview on 127.0.0.1 port 19382. The full `tests/geo/` suite passed 7/7 in 59.5 seconds. After adding pointer drawing assertions, `tests/geo/layers.spec.ts` passed 2/2 in 31.1 seconds. These reruns overlap. Arabic RTL at 360 px and English LTR at 1280 px rejected a malformed second feature without partial import. A route identified one of three assets. A polygon with a hole selected the other two. The list, map and asset file agreed. A separate layer download retained IDs, properties and geometry. Hiding the layer cleared the filter. Manual vertices created an area, grid clicks created a route and undo remained available.
- The real v5 service worker opened the encrypted area without a network. Three reference paths and two filtered assets were present. Restoring with the correct passphrase and authorized register on the dashboard recovered both layers. No external request or local marker string in observed requests was detected. Aerial and sign-out regression cases also passed.

Reproduce with `npm run build --prefix clients/dashboard` and `npm run test:e2e --prefix clients/dashboard -- --project=chromium --workers=1 tests/geo/`. The project default runs the dev server. This run pointed the browser at the production preview. Identity, field authorization, register and point-export replies were intercepted locally. These tests establish client behavior, not a new backend or physical device result. The C# upgrade fixture now uses cache v4 to v5 and awaits its next integrated run. No remote map, WMS, WFS or GIS service was contacted.

The handbook-only generation produced 18 articles and bilingual search. The scope checker verified 23 HTML pages and 667 local references. The separate product tour belongs to the coordinator.
