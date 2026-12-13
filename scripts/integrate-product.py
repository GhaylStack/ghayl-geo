"""Integrate this overlay into a generated v1.1.0 application, idempotently."""
from pathlib import Path
import re

app = "GhaylGeo"
module = "Geo"
dashboard = Path("clients/dashboard/src")


def insert(path, anchor, addition):
    source = path.read_text()
    if addition in source:
        return
    if source.count(anchor) != 1:
        raise ValueError(f"Expected one {anchor!r} in {path}")
    path.write_text(source.replace(anchor, addition + anchor))


for host in ("Api", "DbMigrator", "Migrations.PostgreSQL"):
    name = f"{app}.{host}"
    folder = Path("src/Host") / name
    files = [folder / f"{name}.csproj"]
    if host != "Migrations.PostgreSQL":
        files.append(folder / "Program.cs")
    for path in files:
        source = path.read_text()
        lines = [line for line in source.splitlines(True) if
                 ("Modules.Catalog" in line or "typeof(CatalogModule)" in line)]
        if not lines:
            raise ValueError(f"No module registration in {path}")
        for line in lines:
            # Geo exposes minimal APIs only and has no Mediator messages.
            if "typeof(GhaylGeo.Modules.Catalog." in line:
                continue
            insert(path, line, line.replace("Catalog", module))

sln = Path("src") / f"{app}.slnx"
match = re.search(r'  <Folder Name="/Modules/Catalog/">.*?</Folder>\n', sln.read_text(), re.S)
if not match:
    raise ValueError("Catalog solution folder missing")
insert(sln, match[0], match[0].replace("Catalog", module))
anchor = '    <Project Path="Tests/Catalog.Tests/Catalog.Tests.csproj" />\n'
insert(sln, anchor, anchor.replace("Catalog", module))
insert(dashboard / "routes.tsx", "const BrandsPage =", 'const GeoPage = lazyNamed(() => import("@/pages/geo/page"), "GeoPage", ["geo"]);\n')
insert(dashboard / "routes.tsx", '          { path: "tickets",', '          { path: "geo", element: withSuspense(<GeoPage />) },\n')
insert(dashboard / "i18n.ts", "  catalog: () =>", '  geo: () => import("@/locales/en-US/geo.json"),\n')
insert(dashboard / "components/layout/nav-data.ts", '  { to: "/chat",',
       '  { to: "/geo", labelKey: "nav.geo", icon: Layers, perm: "Permissions.Geo.Workspace.View" },\n')
for locale, title in (("en-US", "Ghayl Geo"), ("ar-OM", "غيل للبيانات الجغرافية")):
    insert(dashboard / f"locales/{locale}/common.json", '  "nav.workflows":', f'  "nav.geo": "{title}",\n')
