# Known limitations

The schematic grid supports points only. No offline queue, public basemap or live telemetry. Each tenant has room for up to 1,000 points and 3,000 inspections.

## Access boundary

The workspace is shared across the tenant. Grant these permissions only to people who may see all its records.

Each tenant shares one revision and a 4,000,000-character serialized limit. Two unrelated edits may conflict.

## Deployment decision

The browser tests use simulated HTTP responses. Verify real persistence, access denial, backups and recovery in your environment before handling operational records.

[Testing](testing.md) · [Roadmap](roadmap.md)
