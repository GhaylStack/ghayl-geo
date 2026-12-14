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

## Local GeoJSON layers

Use **Local GeoJSON layers** for reference routes, service areas and landmarks. The register still stores inspected point assets. Local features are independent overlays. An imported feature is never registered or sent to the server.

1. Choose a UTF-8 GeoJSON FeatureCollection in longitude, latitude order. Use geographic WGS84 and two numbers per position. Point, LineString and Polygon features can share a file. A polygon may have an exterior and up to 11 holes. Each ring must close explicitly. The importer rejects self-intersections, overlapping or touching rings, duplicate adjacent positions and edges crossing the antimeridian. Correct an invalid feature and import again. The whole file is checked before adding a layer.
2. To draw, enter a layer name, choose Route or Area, then choose **Draw on grid** and tap an existing grid. For keyboard entry or an empty register, enter one pair per line, for example `58.40,23.58` then `58.42,23.59`. Add a third distinct vertex for an area. Choose **Add shape**. Drawn areas close automatically.
3. In **Find assets by feature**, choose a boundary or route. Area results include boundary points and exclude hole interiors. For a point or route, choose an approximate distance in metres. Distances use the closest point on a finite segment in a local tangent plane. Use short local routes away from the poles. These calculations are unsuitable for surveying or navigation.
4. Search and category filters combine with the selected feature. Map, list, authorized asset download and new field area use that intersection. Export always requests fresh authorized server points and filters them locally. The server never receives the reference shape. Hiding or removing a layer clears the spatial filter.
5. Use **Download layer** to save a portable, unencrypted copy of your own overlay. It includes IDs and properties. Save private files in approved storage. To retain layers offline, explicitly include them when saving a new encrypted field area. This includes complete visible layers and their properties, even outside the filtered asset set. On return to an empty layer panel in the same register, enter the passphrase and choose **Restore local layers**. This checks current field permission without syncing visits. Existing packs are unchanged until replaced.

Limit each tab to four layers. Per file, use at most 256,000 bytes, 100 features and 2,000 positions, with at most 500 positions per line or polygon. Split multipart geometries and reproject non-WGS84 data before import. Export normalizes ring winding and excludes foreign metadata. Unsaved layers disappear on reload or when changing register.

## Disconnected visits

1. With Inspect and Export, filter to 1–250 points. Check size and layer. Use a dedicated device and a unique passphrase of at least 12 characters. Save the area over HTTPS or localhost, then open the field page before leaving coverage.
2. Reopen `/geo-field/index.html` on the same origin. Unlock and choose a point. Queue up to 100 findings. The local WGS84 grid uses the selected records only. Pending findings remain on this browser. The field page locks after 15 minutes or on expiry.
3. Reconnect within 24 hours. Return to the original register and use Review and sync. Check current records before confirming a revision change. If a position changed, compare the old and current coordinates. Check only visits you can associate with the new position and confirm. Unchecked visits stay on the device while other visits sync. Never erase the only copy of an unsynced visit.
4. After confirmation erase the area. Sign-out, tenant changes and impersonation transitions remove the encrypted copy. Remote revocation cannot recall a disconnected copy. Opening the field page online or reconnecting an unlocked page rechecks access. A 403 clears that copy. For an expired session, return to the dashboard to renew before unlocking again. Expiry prevents unlock, with cleanup on the next valid unlock attempt. No passphrase recovery is available.

See [limitations](known-limitations.md), [deployment](deployment.md) and [tests](testing.md).

## Distance and geographic boundaries

Choose a point and a radius such as 250 metres to find nearby assets. Across the date line, distance uses the shorter longitude difference. Edges at 180 and −180 degrees represent the same boundary. If a shape is unsupported, review the validation message. Your previous layer remains available.

## Check an import before sending it

Open **Register asset** in the intended register. Choose a UTF-8 FeatureCollection containing WGS84 Points. Each feature needs text properties `code` (40 characters), `label` (140) and `category` (80) at most. Keep leading zeros by writing codes as strings. Blank fields and null characters are invalid.

Try two rows with `"A-01"` and `" a-01 "`. The second row points back to the first. A code already in the register is flagged even when a map filter hides it. The browser checks trimmed codes with ASCII case folding. The server performs the final Unicode comparison, authorization and revision checks. The register can hold 1,000 assets including existing records.

The preview lists the first ten affected rows and counts any others. Correct the indicated fields and choose the file again, even if its name is unchanged. No rows are submitted during preview. Check longitude first and the remaining capacity, then select **Import all points**. If the server rejects the batch, reload the register and review the file again.
