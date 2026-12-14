<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-geo/index.en.html"><img src="branding/showcase/cover.svg" width="100%" alt="Ghayl Geo — Geographic assets and inspections"></a>
</p>

<p align="center"><strong>From a point on the map to a field record.</strong><br>
See inspection points and their status together. Find nearby sites still awaiting inspection and record each visit against its location to help prevent repeat trips.</p>

<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-geo/index.en.html#case"><strong>Try the scenario →</strong></a> ·
  <a href="https://github.com/GhaylStack/ghayl-geo/releases/download/source-2026.12/ghayl-geo-2026.12-source.zip"><strong>Download source ZIP</strong></a> ·
  <a href="https://ghaylstack.github.io/ghayl-geo/index.en.html#start"><strong>Run locally →</strong></a>
  · <a href="https://github.com/GhaylStack/ghayl-geo/releases/download/source-2026.12/ghayl-geo-2026.12-source.zip.sha256">SHA-256</a>
</p>

<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-geo/index.en.html#modules">Features</a> ·
  <a href="https://ghaylstack.github.io/ghayl-geo/index.en.html#records">Sample records</a> ·
  <a href="https://ghaylstack.github.io/ghayl-geo/index.en.html#architecture">Architecture</a> ·
  <a href="https://ghaylstack.github.io/ghayl-geo/docs/en/">Developer handbook</a> ·
  <a href="START-HERE.md">Offline setup</a>
</p>

<p align="center">
  <a href="https://github.com/GhaylStack/ghayl-geo/actions/workflows/ci.yml"><img alt="Product CI" src="https://github.com/GhaylStack/ghayl-geo/actions/workflows/ci.yml/badge.svg?branch=main"></a>
  <a href="https://github.com/GhaylStack/ghayl-geo/actions/workflows/compose-acceptance.yml"><img alt="Compose acceptance" src="https://github.com/GhaylStack/ghayl-geo/actions/workflows/compose-acceptance.yml/badge.svg?event=pull_request"></a>
  <a href="https://github.com/GhaylStack/ghayl-geo/actions/workflows/pages/pages-build-deployment"><img alt="Pages deployment" src="https://github.com/GhaylStack/ghayl-geo/actions/workflows/pages/pages-build-deployment/badge.svg?branch=main"></a>
</p>

<p align="center"><strong>English</strong> · <a href="README.ar.md">العربية</a> · <a href="RELEASE-CHECKLIST.md">Release checklist</a></p>

## Explore Ghayl Geo

<p align="center">
  <a href="https://ghaylstack.github.io/ghayl-geo/index.en.html#tour">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="site/showcase/desktop-en-dark.png">
      <img src="site/showcase/desktop-en-light.png" width="100%" alt="Ghayl Geo · Geographic assets and inspections">
    </picture>
  </a>
</p>

<p align="center">
  <a href="site/showcase/desktop-en-light.png">English</a> ·
  <a href="site/showcase/desktop-ar-light.png">العربية</a> ·
  <a href="docs/en/architecture.md">Architecture</a>
</p>

Use **Admin** for tenant settings and **Dashboard** for daily work. Open `/geo` after signing in.

### Try it in your browser

**[Inspection round](https://ghaylstack.github.io/ghayl-geo/index.en.html#case)** · A crew is checking pumping stations around Muscat. Set a search radius, show outstanding sites and record a visit to see the list change.

[Additional exercise](https://ghaylstack.github.io/ghayl-geo/index.en.html#example). Move the search centre east and compare which inspection points fall inside the circle. The sample points stay fixed. Reset to start again. The sample uses fictional data and needs no account.

### First task after local setup

Register A-01 in Muscat at longitude 58.4059 and latitude 23.5880. Record a repair need and check the exported coordinate order.

## What you can do

| Capability | What to try |
| --- | --- |
| Locations | Use a WGS84 grid without a public map service |
| Point list | Select coincident points from separate rows |
| Inspections | Compare dated observations with the latest condition |
| Field visits | Queue observations for a filtered set while disconnected |
| GeoJSON | Export matching points without author IDs or inspection notes |

[User guide](docs/en/product.md) · [Current limits](docs/en/known-limitations.md) · [Roadmap](docs/en/roadmap.md)

### From a map point to an inspection report

Each register supports 1,000 points, 3,000 inspections and 1,000 location corrections within four million serialized characters. The encrypted field page queues observations for a filtered subset. No public basemap or live telemetry is enabled.

![From a map point to an inspection report · Location · Coordinates · Inspection · Filter · Export](branding/showcase/request.svg)

## Architecture

![Admin, Dashboard and optional Mobile connect to the ASP.NET Core API](branding/showcase/system.svg)

Both web applications use an ASP.NET Core 11 API with tenant isolation and permission checks. PostgreSQL stores application data, Valkey provides caching, and RustFS stores files. Aspire coordinates local development.

[Explore the architecture](docs/en/architecture.md)

## Get started · Ghayl Geo

### 1. Prepare your workspace

Download the [2026.12 source](https://github.com/GhaylStack/ghayl-geo/releases/download/source-2026.12/ghayl-geo-2026.12-source.zip) and its [checksum](https://github.com/GhaylStack/ghayl-geo/releases/download/source-2026.12/ghayl-geo-2026.12-source.zip.sha256). [Verify the ZIP](START-HERE.md) before extraction.

Extract the ZIP into a short path. Open `site/index.en.html` for the offline demo. To start the full application, use an isolated development environment. Install .NET SDK 11.0.101, Node.js 26.14.0 and Docker with Linux containers. The bundled guide reflects the release. The [newer scenario](https://ghaylstack.github.io/ghayl-geo/index.en.html#case) is available online.

Start Docker first. Before upgrading, back up persistent data and keys and review the [database ownership instructions](deploy/docker/README.md).

### 2. Check and run the source checkout

From the repository root in PowerShell, run the preflight, then start Aspire.

~~~powershell
.\run-local.cmd -CheckOnly
if ($LASTEXITCODE) { throw "Preflight" }
.\run-local.cmd
~~~

- Windows · `.\run-local.cmd`
- Bash · `bash run-local.sh`
- Dashboard default · `http://localhost:5174/geo` · Check the assigned port in Aspire.

### 3. Set up access

The shared register is visible to every tenant user with Geo View. Choose a restricted unit before entering sensitive positions. Unit registers require current organization grants.

`Permissions.Geo.Workspace.View` · `Permissions.Geo.Workspace.Manage` · `Permissions.Geo.Workspace.Inspect` · `Permissions.Geo.Workspace.Export`

## Release quality

The [2026.12 source release](https://github.com/GhaylStack/ghayl-geo/releases/tag/source-2026.12) passed seven isolated checks, including database permissions and a write after restore. Site integrations, physical devices and live infrastructure were outside their scope.

[Application tests](https://github.com/GhaylStack/ghayl-geo/actions/runs/49372694177) · [Deployment and recovery](https://github.com/GhaylStack/ghayl-geo/actions/runs/49372692824)

[GitHub Actions](https://github.com/GhaylStack/ghayl-geo/actions) · [Acceptance criteria](docs/ACCEPTANCE.md) · [Historical test notes](docs/TEST-EVIDENCE.md) · [Release checklist](RELEASE-CHECKLIST.md)

Before deployment, review the [known limitations](KNOWN-LIMITATIONS.md) and the [HTTPS deployment guide](docs/DEPLOY-HTTPS.md). Validate secrets, backups and recovery on the target system.

## Documentation and community

| I want to… | Go to |
| --- | --- |
| Start or troubleshoot | [Introduction](docs/en/introduction.md) · [Quick start](https://ghaylstack.github.io/ghayl-geo/docs/en/quickstart/) · [Windows guide](docs/WINDOWS-LOCAL.md) |
| Use the app | [User guide](docs/en/product.md) · [Online handbook](https://ghaylstack.github.io/ghayl-geo/docs/en/) |
| Develop and test | [Development](docs/en/development.md) · [Testing](docs/en/testing.md) |
| Deploy and recover | [Deployment](docs/en/deployment.md) · [Progress](PROGRESS.md) |
| Report a problem | [Issues](https://github.com/GhaylStack/ghayl-geo/issues) · [Security](SECURITY.md) |

Build the local handbook with `npm ci --ignore-scripts` then `npm run docs:build`. Open `site/index.en.html`.

[Competitor research](docs/research/competitors.md) · [Historical test notes](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

[MIT license](LICENSE) · [NOTICE](NOTICE) · [Third-party notices](THIRD-PARTY-NOTICES.md)

Keep the original LICENSE, NOTICE, third-party notices and font licenses with redistributed source.
