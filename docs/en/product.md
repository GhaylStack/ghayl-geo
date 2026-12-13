# Ghayl Geo

Open **Ghayl Geo** at `/geo` in the organization dashboard. This is a connected point register for inspectors. The local WGS84 grid draws registered assets without calling a public tile or geocoding service. A reachable application server is required.

## Inspect an asset in Muscat

1. Register A-01, “Community hall”, category “Facilities”, longitude 58.4059 and latitude 23.5880. Register A-02 at 58.4200, 23.5900. Use decimal degrees and check the coordinate order before saving.
2. Select a numbered marker or the corresponding list row. East stays on the right in Arabic and English. The grid recenters for the filtered set. Overlapping points can always be selected from the list.
3. Record **Needs repair** and a finding. Filter to that condition. With export permission, download the matching GeoJSON and verify a single Point with coordinates [58.4059, 23.5880]. Author IDs and notes are omitted from the export.
4. Record **Good condition**. Return to **All** and verify the two dated inspections, newest first. The latest saved observation determines the condition. Author IDs come from the server.

## Choose the access layer first

The shared register is visible to every tenant user with Geo View. Choose a restricted unit before entering sensitive positions. Unit registers require current organization grants. Each named unit is an access layer. Category layers filter within it and confer no permissions. Put confidential categories in separate restricted units. Select the register first, then combine category, code or bilingual name and latest condition. Use the list for coincident points. Export uses the current server state, so refresh after another editor saves.

## API and checks

Use the authenticated tenant dashboard. All routes under `/api/v1/geo` require `Permissions.Geo.Workspace.View`. For a restricted register send `?unit=<uuid>` on every data route. The server checks that the unit is active and verifies grants for View and the action. The Organizations AccessAll grant covers all units in the current tenant. Omission selects only the shared register.

| Route | Additional grant | Behavior |
| --- | --- | --- |
| GET field-access | Inspect and Export | Return authenticated tenant, actor and authorized unit for the offline page. Use the same-origin API proxy |
| GET units, GET workspace | — | List visible units or load one register and revision |
| POST manage | Manage | Send code, label, category, longitude and latitude |
| POST import | Manage | Submit a GeoJSON FeatureCollection as `collection`. Each feature requires Point geometry, numeric [longitude, latitude] and properties code, label and category |
| POST relocate | Manage | Supply id, longitude, latitude and reason. Confirm axes in the dashboard. Changes preserve both positions, author and UTC time |
| POST update | Inspect | Supply id, condition good or repair, note and a unique requestId UUID. Reuse that UUID only for the identical retry |
| GET export | Export | Combine `condition=good|repair|unknown`, exact `category` and `q` for name or code. Omit empty filters |

Every POST includes revision. A 409 calls for review and reload. A 422 can indicate an out-of-bounds point, duplicate code, invalid finding or capacity limit. The import preview accepts UTF-8 up to 2 MB. A failing feature returns one-based invalidRow and cancels the entire batch. Preserve leading zeros in codes by using strings. Trimmed codes are unique ignoring case.

## Photos and device location

With Inspect and Files.Upload, select one private JPEG or PNG up to 5 MiB. Files reserves, uploads and finalizes the object for GeoAsset and the selected asset UUID. The inspection stores its file UUID as attachment. Remove EXIF, comments and embedded profiles before upload. Each side is limited to 8,192 pixels and total area to 16 megapixels. The server decodes a separate private copy and preserves the original accepted bytes. Use authenticated GET /api/v1/files/{id}/evidence after linking the inspection. Every download checks current access. Geo no longer issues signed download links. Retry a failed inspection before uploading again. Independently monitor orphaned uploads. The location button requests one device fix, shows time and accuracy and never changes an asset automatically.

## Local aerial and satellite imagery

Open **Aerial and satellite imagery** and select a north-up JPEG or PNG in geographic WGS84 (EPSG:4326). Use a rectangular image up to 1 MiB and 4,096 pixels per side. Obtain the source, attribution, rights and outer bounds from the image provider. Enter west and east longitudes, south and north latitudes in decimal degrees. Confirm display and offline storage rights, then choose **Add image layer**.

The grid fits both the image and filtered points. Check recognizable locations and the axis order before relying on the overlay. The browser cannot infer the projection or correct rotation. Reproject Web Mercator imagery before import. Split areas crossing the antimeridian. The image is a reference for orientation only.

The tab holds one local image. The browser converts pixels to a JPEG preview up to 2,048 pixels per side. No provider receives point coordinates. The image is excluded from GeoJSON and API writes. Hide it to save a points-only area. A new encrypted area includes the visible image, credit and license. Existing areas keep their previous content. Sync all visits before replacing an area. On the field page, use **Hide image** or **Show image** to compare against local points.

## Disconnected visits

1. With Inspect and Export, filter to 1–250 points. Check size and layer. Use a dedicated device and a unique passphrase of at least 12 characters. Save the area over HTTPS or localhost, then open the field page before leaving coverage.
2. Reopen `/geo-field/index.html` on the same origin. Unlock and choose a point. Queue up to 100 findings. The local WGS84 grid uses the selected records only. Pending findings remain on this browser. The field page locks after 15 minutes or on expiry.
3. Reconnect within 24 hours. Return to the original register and use Review and sync. Check current records before confirming a revision change. If a position changed, compare the old and current coordinates. Check only visits you can associate with the new position and confirm. Unchecked visits stay on the device while other visits sync. Never erase the only copy of an unsynced visit.
4. After confirmation erase the area. Sign-out, tenant changes and impersonation transitions remove the encrypted copy. Remote revocation cannot recall a disconnected copy. Opening the field page online or reconnecting an unlocked page rechecks access. A 403 clears that copy. For an expired session, return to the dashboard to renew before unlocking again. Expiry prevents unlock, with cleanup on the next valid unlock attempt. No passphrase recovery is available.

See [limitations](known-limitations.md), [deployment](deployment.md) and [tests](testing.md).
