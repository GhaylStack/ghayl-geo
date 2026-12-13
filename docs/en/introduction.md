# Introduction

A field inspector can locate a registered point, record its condition and give a supervisor a filtered GeoJSON file.

## A first decision

Register A-01 in Muscat at longitude 58.4059 and latitude 23.5880. Record a repair need and check the exported coordinate order.

Follow the [user guide](product.md) with synthetic data. Read the [current limits](known-limitations.md) before entering sensitive records.

## Who can use it

The shared register is visible to every tenant user with Geo View. Choose a restricted unit before entering sensitive positions. Unit registers require current organization grants.

`Permissions.Geo.Workspace.View` · `Permissions.Geo.Workspace.Manage` · `Permissions.Geo.Workspace.Inspect` · `Permissions.Geo.Workspace.Export`

This private development repository owns its application source. Its pinned foundation is [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b). [GitHub](https://github.com/GhaylStack/ghayl-geo) · [Quick start](quickstart.md)
