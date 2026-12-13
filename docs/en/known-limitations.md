# Known limitations

Each register supports 1,000 points, 3,000 inspections and 1,000 location corrections within four million serialized characters. The encrypted field page queues observations for a filtered subset. No public basemap or live telemetry is enabled.

## Access boundary

The shared register is visible to every tenant user with Geo View. Choose a restricted unit before entering sensitive positions. Unit registers require current organization grants.

Each register shares one revision and a 4,000,000-character serialized limit. Two unrelated edits may conflict.

## Deployment decision

The route tests mock HTTP. GeoBrowserTests separately exercises the ASP.NET test host with PostgreSQL. Verify real persistence, access denial, backups and recovery in your environment before handling operational records.

[Testing](testing.md) · [Roadmap](roadmap.md)

## Field and file safety

Use a managed browser supporting Web Crypto, Web Locks, service workers and Uint8Array base64 methods. Clearing browser data, losing the passphrase, signing out or reaching expiry can lose unsynced work. One pack per origin, one writer, no offline photos or external basemap. A moved point blocks synchronization until manual reconciliation. Device positioning requires permission. The grid is schematic.

File checks cover ownership, private visibility, size, declared type and signature headers. The inherited scanner is a no-op. Deploy a real scanner, verify image decoding and review location metadata before admitting operational uploads. Existing signed links expire independently of permission changes. Duplicate uploads can leave unattached objects.
