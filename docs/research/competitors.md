# Ghayl Geo | غيل للبيانات الجغرافية

Product discovery · 13 December 2026 · Proposed scope and release tests

## Decision

A field inspector needs to locate an asset, record a finding and leave a reliable inspection history. A supervisor needs to find unresolved findings and export the affected assets. Build a browser-based point asset register with a synchronized list and map. A dated observation describes what an inspector saw at that time. It provides no live telemetry, simulation or digital twin.

## Evidence and feature selection

| Product and primary sources | Documented behavior | Decision for Ghayl | License or edition boundary |
| --- | --- | --- | --- |
| [ArcGIS Field Maps Designer](https://doc.arcgis.com/en/field-maps/12.0/prepare-maps/configure-the-map.htm) | A map can combine layers, forms and feature templates. Designers can check offline readiness. | Pair a selected asset with a short inspection form. Show map availability and save state separately. | Commercial product. [User type](https://www.esri.com/en-us/arcgis/products/user-types/explore/mobile-worker) affects available capabilities. No Esri account, SDK or content assumed. |
| [QField](https://github.com/opengisch/QField) | Field users can work with QGIS projects offline and optionally synchronize via QFieldCloud. | Plan explicit download, pending edits and conflict resolution. Avoid promising QGIS project compatibility. | The client declares GPLv2 or later. Review the server separately before any integration. |
| [ODK Collect](https://docs.getodk.org/collect-offline-maps/) | Offline layers support point, trace and shape questions and map selection. | Keep form entry usable independently of basemap availability. Start with point selection and defer complex geometry. | The [Collect license](https://github.com/getodk/collect/blob/master/LICENSE.md) is Apache 2.0. Map content has independent rights. |

This comparison uses official documentation. It makes no claims about relative accuracy or field performance. Build original interactions and code without copying vendor assets or layouts.

## Proposed releases

- **P0 — Connected inspection.** A manager imports or creates point assets with stable workspace-unique codes, labels and categories. Validate WGS84 GeoJSON Point coordinates in longitude, latitude order. Link selection and filters between an accessible list and a map. Inspectors append dated findings with condition, note and authenticated author. Supervisors filter by latest condition and export matching assets to GeoJSON. Viewers have read-only access. Enforce scope on the server. Persist changes on the self-hosted server.
- **P1 — Disconnected fieldwork.** Add explicit area downloads with size and freshness information, licensed offline basemaps, device location by permission with accuracy and timestamp, queued observations with unique IDs, retry and conflict review. Show pending, synced and failed states. Define device retention, logout cleanup and revocation behavior before enabling downloads of sensitive locations.
- **P2 — Additional GIS workflows.** Consider lines and polygons with geometry validation, spatial queries and standards-based layer connections. Advanced cartography, 3D modeling and sensor integration require separate requirements and testing.

Support Arabic RTL and English LTR controls, labels, errors and keyboard navigation. Keep codes and numeric coordinates isolated in LTR. Preserve map orientation, longitude order and source names across languages. Provide text alternatives to color and marker-only interactions.

## Maps, licensing and network limits

A self-hosted server on a local network can work without public internet. P0 still requires a connection to that server for writes. Use a local coordinate grid and asset overlay when no basemap is configured. Label the fallback clearly and keep the list usable. Avoid sending viewport or asset locations to third parties by default.

- Record each provider's attribution, allowed use, caching, export and redistribution terms before activation. Fonts, styles, imagery, map data and rendering libraries may have distinct licenses.
- [OpenStreetMap data](https://www.openstreetmap.org/copyright) carries ODbL obligations. Follow the [OSMF attribution guidelines](https://osmfoundation.org/wiki/Licence/Attribution_Guidelines) and review share-alike requirements for derivative databases. Keep attribution readable in both interface directions.
- The [OSMF standard raster tile policy](https://operations.osmfoundation.org/policies/tiles/) prohibits offline downloads and bulk prefetching from tile.openstreetmap.org. Exclude this endpoint from offline jobs and service worker prefetch. Use authorized self-hosted tiles or a provider explicitly allowing offline packages. Do not assume a public tile service provides guaranteed availability.

## First end-to-end slice and acceptance tests

1. Import two points A-01 at [58.4059, 23.5880] and A-02 at [58.4200, 23.5900]. Verify two rows and two selectable positions. Reject duplicate codes, nonnumeric values, longitude 181, latitude 91 and unsupported geometry with row-level messages and no partial commit. Label axes and preview positions because swapped coordinates can both be valid numbers.
2. Select A-01 from the map. The list focuses the same record. Record “Needs repair” with an Arabic note. Reload and filter to that condition. Exactly A-01 appears in the list, map and exported FeatureCollection with its original coordinates. A-02 remains uninspected. Append a later “Good” finding and verify the filter clears A-01 while its history retains both entries.
3. Change language and verify east remains east. Disable basemap access and confirm points, attribution where applicable, forms and filters remain usable. Disconnect the server and verify an attempted write shows an unsaved state. No offline success message is allowed.
4. Verify read-only users cannot submit findings, unauthorized users cannot export and a second workspace cannot access records through direct IDs or spatial filters. Restart the server and verify authorized history survives.
5. **P1 release gate.** After a permitted area download, disconnect, record two findings, restart the client and reconnect twice. Exactly two observations reach the server. Concurrent edits to the same asset location trigger review without silently replacing either version. Confirm no offline request targets public OSM raster tiles.

## Workflow review · 2026-12-14

[ArcGIS Field Maps Designer](https://doc.arcgis.com/en/field-maps/12.0/prepare-maps/configure-the-map.htm) documents configuring layers and collection forms before fieldwork. Geo brings a preparation step to bulk point entry. Check required fields, duplicate codes and capacity in the selected register while preserving the existing server validation and atomic write. This is a documentation review only. No competitor code or assets were used.
