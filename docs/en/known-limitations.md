# Known limitations

Each register supports 1,000 points, 3,000 inspections and 1,000 location corrections within four million serialized characters. The encrypted field page queues observations for a filtered subset. No public basemap or live telemetry is enabled.

## Access boundary

The shared register is visible to every tenant user with Geo View. Choose a restricted unit before entering sensitive positions. Unit registers require current organization grants.

Each register shares one revision and a 4,000,000-character serialized limit. Two unrelated edits may conflict.

## Deployment decision

The route tests mock HTTP. GeoBrowserTests separately exercises the ASP.NET test host with PostgreSQL. Verify real persistence, access denial, backups and recovery in your environment before handling operational records.

[Testing](testing.md) · [Roadmap](roadmap.md)

## Field and file safety

Use a managed browser supporting Web Crypto, Web Locks, service workers and Uint8Array base64 methods. Clearing browser data, losing the passphrase, signing out or reaching expiry can lose unsynced work. One pack per origin, one writer, no offline evidence uploads or external tile service. One licensed local image can be included in the encrypted area. Visits to moved points require individual approval. A lost grant cannot recall data from an offline device. Use the same-origin /api proxy for field checks. Device positioning requires permission. The grid is schematic.

The server checks declared size and format, container structure, allowed metadata and pixel decoding on upload and download. It rejects embedded EXIF, comments, profiles, animation and trailing bytes. Review visible personal information before upload. Geo requires its own local scanner outside Development. Set `Geo__EvidenceScanner=WindowsDefender` on a Windows host with active Defender, MpCmdRun and a private service temp directory. Alternatively use `Geo__EvidenceScanner=ClamAV` with `Geo__ClamdPort` pointing to a trusted loopback clamd listener with current signatures and a stream limit above 5 MiB. The server rejects unavailable scanners or non-clean results. An unset scanner in Development skips antivirus checks. This policy covers Geo evidence only. Validate the selected engine before operational use. Legacy signed links expire on their existing schedule. Revocation cannot recall downloaded copies. Monitor abandoned staging objects and unbound uploads, including interrupted finalizations.
