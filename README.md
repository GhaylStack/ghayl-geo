<p align="center">
  <a href="http://localhost:21483/?lang=en"><img src="branding/showcase/cover.svg" width="100%" alt="Ghayl Geo — Geographic assets and inspections"></a>
</p>

<p align="center"><strong>Find a site and record what needs repair.</strong><br>
A field inspector can locate a registered point, record its condition and give a supervisor a filtered GeoJSON file.</p>

<p align="center">
  <a href="http://localhost:21480/login?culture=en-US"><strong>Open the local trial →</strong></a> ·
  <a href="docs/en/quickstart.md"><strong>Run locally →</strong></a>
</p>

<p align="center">
  <a href="http://localhost:21483/?lang=en">Product site</a> ·
  <a href="docs/en/product.md">Product tour</a> ·
  <a href="http://localhost:21483/docs/en/">Local handbook</a> ·
  <a href="DEVELOPMENT.md">Developer guide</a>
</p>

<p align="center">
  <a href="https://github.com/GhaylStack/ghayl-geo/actions/workflows/ci.yml"><img alt="Product CI" src="https://github.com/GhaylStack/ghayl-geo/actions/workflows/ci.yml/badge.svg?branch=codex%2Fgeo-release"></a>
</p>

<p align="center"><strong>English</strong> · <a href="README.ar.md">العربية</a> · <a href="RELEASE-CHECKLIST.md">Private development build</a></p>

## Explore Ghayl Geo

[![Ghayl Geo · Geographic assets and inspections](site/showcase/en.webp)](site/showcase/en.webp)

<p align="center">
  <a href="site/showcase/en.webp">English</a> ·
  <a href="site/showcase/ar.webp">العربية</a> ·
  <a href="docs/en/architecture.md">Architecture</a>
</p>

Use **Admin** for tenant settings and **Dashboard** for daily work. Open [`/geo`](http://localhost:21480/geo) after signing in.

### Try it in your browser

The local trial links work while the trial services are running on this computer. Sign in with a test account and use synthetic data only.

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

Use the prepared checkout with the generated solution and migration. Install .NET SDK 11.0.101, Node.js 26.14.0 and Docker with Linux containers.

Start Docker first. Back up persistent data and keys before upgrading.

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

[GitHub Actions](https://github.com/GhaylStack/ghayl-geo/actions) · [Acceptance criteria](docs/ACCEPTANCE.md) · [Test evidence](docs/TEST-EVIDENCE.md) · [Release checklist](RELEASE-CHECKLIST.md)

Before deployment, review the [known limitations](KNOWN-LIMITATIONS.md) and the [HTTPS deployment guide](docs/DEPLOY-HTTPS.md). Validate secrets, backups and recovery on the target system.

## Documentation and community

| I want to… | Go to |
| --- | --- |
| Start or troubleshoot | [Introduction](docs/en/introduction.md) · [Quick start](docs/en/quickstart.md) · [Windows guide](docs/WINDOWS-LOCAL.md) |
| Use the app | [User guide](docs/en/product.md) · [Local handbook](http://localhost:21483/docs/en/) |
| Develop and test | [Development](docs/en/development.md) · [Testing](docs/en/testing.md) |
| Deploy and recover | [Deployment](docs/en/deployment.md) · [Progress](PROGRESS.md) |
| Report a problem | [Issues](https://github.com/GhaylStack/ghayl-geo/issues) · [Security](SECURITY.md) |

Build the local handbook with `npm install --ignore-scripts` then `npm run docs:build`. Open `site/index.html`.

[Competitor research](docs/research/competitors.md) · [Verification status](docs/TEST-EVIDENCE.md) · [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b)

[MIT license](LICENSE) · [NOTICE](NOTICE) · [Third-party notices](THIRD-PARTY-NOTICES.md)

Keep the original LICENSE, NOTICE, third-party notices and font licenses with redistributed source.
