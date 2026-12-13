# Ghayl Geo · مصفوفة ميزات غيل جيو

**Release decision · In development.** A field inspector must be able to identify the right point, save an observation and tell whether it reached the server. A supervisor needs the same filtered results on the map, in the list and in the exported file.

**قرار النطاق** تعمل شبكة النقاط الحالية دون مزود خرائط، ويتطلب حفظ الفحص اتصالًا بالخادم. يتطلب الإطلاق التحقق من جميع بنود P0 وP1، ومنها المرفقات الخاصة والعمل دون اتصال. تحتاج خرائط الأساس إلى بيانات مرخصة، ولا يجوز تنزيل بلاطات OSM العامة مسبقًا.

## First-party observations · accessed 2026-12-13

| Product | Workflow and interaction | Setup, operation and integration |
| --- | --- | --- |
| [ArcGIS Field Maps Designer](https://doc.arcgis.com/en/field-maps/12.0/prepare-maps/configure-the-map.htm) | Field workers filter map features. Designers configure forms and map content. | Configure filterable layers and fields before deployment. Some layer types cannot participate in those filters. |
| [QField](https://github.com/opengisch/QField) | A touch-oriented client supports QGIS projects in connected and disconnected use. | QFieldCloud is an optional synchronization service for field and office teams. |
| [ODK Collect](https://docs.getodk.org/collect-offline-maps/) | Users select a local reference layer for point, trace and shape questions. | Import MBTiles into a project and choose the reference layer. An opaque layer can serve as the basemap. |

**Ghayl decision.** Keep observation storage independent of imagery. Show basemap availability and each observation's save state separately. Adopt local layer packages and explicit sync review with original Ghayl interfaces. No vendor compatibility or field benchmark is implied. See the [earlier study](docs/research/competitors.md) for licensing boundaries.

## Release matrix

Baseline `ef24b2b` · [Workspace](src/Modules/Geo/Modules.Geo/Features/v1/Workspace.cs) · [Domain tests](src/Tests/Geo.Tests/WorkspaceTests.cs). Existing means source observed. Partial indicates missing work. Pending means candidate acceptance remains unverified.

| Feature | Problem | Priority / decision | Baseline and implementation | Acceptance | Test status |
| --- | --- | --- | --- | --- | --- |
| Location access | Tenant-wide View can expose sensitive sites | P0 adopt | Partial. Enforce tenant, organization, unit, layer and View, Manage, Inspect and Export permissions server-side across queries and attachments. | Viewer cannot inspect or export. Foreign IDs, counts, layer queries and file requests expose no protected data. | Pending HTTP |
| Point register and import | Bad coordinates corrupt surveys | P0 adopt | Partial. Keep normalized codes and WGS84 bounds. Add GeoJSON Point preview with labeled axes, row errors and transactional import. | Accept [58.4059,23.5880]. Reject duplicate code, missing number, 181 longitude, 91 latitude or non-Point without partial writes. | Pending import + API |
| Grid and selection | Overlapping points cause wrong inspections | P0 adopt | Existing schematic grid and list. Pair stable IDs, keyboard focus and text labels. Keep east to the right in RTL. | Two co-located points remain selectable separately. Changing language preserves target and orientation with no public tile request. | Pending live browser |
| Inspection history | A later finding hides earlier evidence | P0 adopt | Existing server-stamped notes and conditions. Keep author, order and history through reload. Derive current condition from latest committed finding. | Enter Arabic repair note then good. Both remain after restart. Repair filter excludes the point. Uninspected points remain unknown. | Pending persistence |
| Concurrent and failed saves | A retry creates a duplicate or false success | P0 adopt | Partial. Pair workspace revision with unique operation IDs and visible unsaved state. Audit accepted changes. | Disconnect during save. Reconnect and retry twice. Persist one finding. A conflicting revision triggers review. | Pending network + race |
| Filtered GeoJSON | Downloads contain unrelated locations | P0 adopt | Existing condition filter and minimal Point export. Enforce same authorized predicate for list, map and download. | A-01 repair and A-02 unknown produce one repair feature with longitude first, no note, file URL or author. | Pending HTTP + file |
| Search and layers | Inspectors cannot find one site in a dense area | P1 adopt | Planned. Combine named local overlays, category, code, bilingual label search and condition. Pass filters to export. | Hide a category and search by Arabic name. Map, list and file IDs match including zero results. | Pending browser |
| Private attachments | Supervisors need evidence of damage | P1 adopt | Planned. Bind Files contract IDs to observations. Check type, size, membership and current access on upload and download. | Reject invalid content and foreign references. Authorized download matches upload. Revocation prevents subsequent download. | Pending storage + API |
| Device location | A stale fix looks current | P1 adopt | Planned. Request permission explicitly and display accuracy and timestamp. Require operator confirmation before editing a location. | Denial keeps manual entry usable. A stale fix cannot silently replace surveyed coordinates. | Pending device |
| Disconnected areas | Weak coverage loses visits | P1 adopt | Planned. Provide bounded area downloads with size, freshness and attribution. Protect queued edits, show pending, synced and failed states and resolve conflicts. | Record two findings offline, restart, reconnect twice and observe exactly two records. Review concurrent relocation. Verify revocation on reconnect and logout cleanup. | Pending offline device |
| Extended geometry and GIS links | Point records cannot represent routes or parcels | P2 defer | Add line and polygon validation and standards-based adapters after defining interchange requirements. | Round-trip supported geometries and deny access outside the permitted extent. | Deferred |

## Service boundaries

- The local schematic grid needs no external provider. It cannot support survey-grade measurements. Connected writes require the application server and private evidence requires configured storage.
- Street labels, aerial imagery and offline basemaps require approved local data or a provider permitting each use. Address search would require a separate geocoder. No external location transmission by default.
- The [OSMF raster tile policy](https://operations.osmfoundation.org/policies/tiles/) prohibits offline prefetch from the standard public service. Exclude it from download and cache jobs. Test offline operation with an authorized fixture and verify network logs and visible attribution in both languages.

**Verification path.** Follow [candidate checks](docs/TEST-EVIDENCE.md), then run connected browser scenarios in both themes and languages with keyboard and narrow-screen checks. Exercise 1,000 points and 3,000 inspections plus overflow, restore into an isolated database and compare counts and export coordinates. Record measured latency, exact SHA, test counts, provider configuration and device coverage. Keep mocked results separate.

## Initial validation · 2026-12-13

Baseline commit ef24b2bd69e8384a4a23ddcd962c3499617e413b

GitHub blocked runner allocation due to account payment or spending limits. No tests ran. Review billing before retrying.

- [Product CI](https://github.com/GhaylStack/ghayl-geo/actions/runs/49101497892) · attempt 1 · failure
- [Prepare foundation](https://github.com/GhaylStack/ghayl-geo/actions/runs/49101497874) · attempt 1 · failure

تعذّر بدء المهام بسبب الفوترة. لم تُنفَّذ اختبارات التطبيق في هذه التشغيلات. راجع [معايير القبول](FEATURE-MATRIX.md) قبل اعتماد الإصدار.

[Independent Windows checks by commit](WINDOWS-VERIFICATION.md) · [Implementation review](https://github.com/GhaylStack/ghayl-geo/pull/2)
