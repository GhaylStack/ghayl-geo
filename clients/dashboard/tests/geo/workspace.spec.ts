import { seedAuthedSession, TEST_USER } from "../helpers/auth-seed";
import { installShellMocks } from "../helpers/shell-mocks";
import { expect, test } from "@playwright/test";

// Synthetic session and intercepted API calls. Exercise the real route, translations and role gates.
for (const locale of ["ar-OM", "en-US"]) {
  test(`Geo view-only workspace in ${locale}`, async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    const permissions = ["Permissions.Geo.Workspace.View"];
    await page.addInitScript(({ locale, permissions }) => {
      const token = btoa(JSON.stringify({ sub: "viewer", tenant: "acme", exp: Math.floor(Date.now() / 1000) + 3600 }));
      const prefix = "GhaylGeo.dashboard.";
      localStorage.setItem(prefix + "accessToken", "e30." + token + ".mock");
      localStorage.setItem(prefix + "tenant", "acme");
      localStorage.setItem(prefix + "permissions", JSON.stringify(permissions));
      localStorage.setItem(prefix + "lng", locale);
      localStorage.setItem("GhaylGeo.theme", locale === "ar-OM" ? "dark" : "light");
    }, { locale, permissions });
    const data = {
      assets: [
        { id: "w", code: "W01", label: "West", category: "Public", longitude: 58.4059, latitude: 23.588 },
        { id: "e", code: "E02", label: "East", category: "Public", longitude: 58.42, latitude: 23.59 },
      ],
      inspections: [],
    };
    await installShellMocks(page);
    await page.route("**/api/v*/**", async route => {
      const path = new URL(route.request().url()).pathname;
      if (path.endsWith("/identity/permissions")) return route.fulfill({ json: permissions });
      if (path.endsWith("/geo/workspace")) return route.fulfill({ json: { revision: 1, data } });
      if (path.endsWith("/geo/units")) return route.fulfill({ json: [] });
      return route.fallback();
    });
    await page.addInitScript(() => {
      let first = true;
      Object.defineProperty(navigator, "geolocation", { value: {
        getCurrentPosition(success: PositionCallback, denied: PositionErrorCallback) {
          if (first) {
            first = false;
            success({ timestamp: Date.now() - 120000, coords: { longitude: 58, latitude: 23, accuracy: 5 } } as GeolocationPosition);
          } else denied({ code: 1 } as GeolocationPositionError);
        },
      } });
    });
    await page.goto("/geo");
    await expect(page.getByRole("heading", { level: 1, name: locale === "ar-OM" ? "الأصول الميدانية" : "Field assets" })).toBeVisible();
    const west = page.getByRole("button", { name: "1 · W01 · West", exact: true });
    const east = page.getByRole("button", { name: "2 · E02 · East", exact: true });
    await expect(west).toHaveText("1");
    await expect(east).toHaveText("2");
    expect((await east.boundingBox())!.x).toBeGreaterThan((await west.boundingBox())!.x);
    const gps = page.getByRole("button", { name: locale === "ar-OM" ? "عرض موقعي مرة واحدة" : "Show my location once" });
    await gps.click();
    await expect(page.getByText(locale === "ar-OM" ? /قراءة الموقع قديمة/ : /reading is stale/)).toBeVisible();
    await gps.click();
    await expect(page.getByText(locale === "ar-OM" ? /تعذر تحديد الموقع/ : /Location unavailable/)).toBeVisible();
    await east.focus();
    await page.keyboard.press("Enter");
    await expect(east).toHaveAttribute("aria-pressed", "true");
    await expect(page.locator("html")).toHaveAttribute("dir", locale === "ar-OM" ? "rtl" : "ltr");
    await page.locator("main input[type=search]").last().fill("e02");
    await expect(west).toHaveCount(0);
    const filteredEast = page.getByRole("button", { name: "1 · E02 · East", exact: true });
    await expect(filteredEast).toHaveText("1");
    await expect(filteredEast).toBeVisible();
    await expect(filteredEast).toHaveAttribute("aria-pressed", "true");
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBeTruthy();
    await page.screenshot({ path: test.info().outputPath("geo.png"), fullPage: true });
    await expect(page.getByRole("button", { name: /GeoJSON/ })).toHaveCount(0);
    await expect(page.locator("input[name=note]")).toHaveCount(0);
  });
}

test("Geo import previews longitude first and dashboard sign-out locks the other field tab", async ({ page, context }) => {
  const permissions = ["View", "Manage", "Inspect", "Export"].map(action => "Permissions.Geo.Workspace." + action);
  await installShellMocks(page);
  await page.route("**/api/v1/identity/permissions", route => route.fulfill({ json: permissions }));
  await page.route("**/api/v1/geo/units", route => route.fulfill({ json: [] }));
  await page.route("**/api/v1/geo/workspace", route => route.fulfill({
    json: { revision: 0, data: { assets: [], inspections: [] } },
  }));
  await page.goto("/config.json");
  await page.evaluate(grants => {
    const token = btoa(JSON.stringify({ sub: "owner", tenant: "acme", exp: Math.floor(Date.now() / 1000) + 3600 }));
    localStorage.setItem("GhaylGeo.dashboard.accessToken", "e30." + token + ".mock");
    localStorage.setItem("GhaylGeo.dashboard.tenant", "acme");
    localStorage.setItem("GhaylGeo.dashboard.permissions", JSON.stringify(grants));
    localStorage.setItem("GhaylGeo.dashboard.lng", "en-US");
  }, permissions);
  await page.goto("/geo");
  const point = { code: "A-01", label: "مرفق", category: "Park" };
  const feature = { type: "Feature", geometry: { type: "Point", coordinates: [58.4059, 23.588] }, properties: point };
  await page.locator("main input[accept*='geojson']:not(#geo-layer-file)").setInputFiles({
    name: "mixed.geojson", mimeType: "application/geo+json",
    buffer: Buffer.from(JSON.stringify({ type: "FeatureCollection", features: [feature, { ...feature,
      geometry: { type: "LineString", coordinates: [[179, 0], [-179, 0]] } }] })),
  });
  await expect(page.getByRole("alert").filter({ hasText: "only WGS84 points" })).toContainText("2");
  await expect(page.getByRole("button", { name: /Import all points/ })).toHaveCount(0);
  await page.locator("main input[accept*='geojson']:not(#geo-layer-file)").setInputFiles({
    name: "points.geojson", mimeType: "application/geo+json",
    buffer: Buffer.from(JSON.stringify({ type: "FeatureCollection", features: [feature] })),
  });
  await expect(page.locator("main thead th")).toHaveText(["#", "Asset code", "Longitude", "Latitude"]);
  await expect(page.locator("main tbody td")).toHaveText(["1", "A-01", "58.4059", "23.588"]);
  const pass = await page.evaluate(async properties => {
    const modulePath = "/geo-field/vault.js";
    const { openVault } = await import(/* @vite-ignore */ modulePath);
    const passphrase = crypto.randomUUID();
    const created = Date.now();
    await openVault(passphrase, {
      scope: JSON.stringify(["acme", "owner", ""]), created, expires: created + 86400000, revision: 1,
      assets: [{ ...properties, id: "first", longitude: 58.4059, latitude: 23.588 }], pending: [],
    });
    return passphrase;
  }, point);
  const field = await context.newPage();
  await field.route("**/api/v1/geo/field-access", route => route.fulfill({
    json: { tenant: "acme", actor: "owner", unit: "" },
  }));
  await field.goto("/geo-field/index.html");
  await field.locator("input").fill(pass);
  await field.locator("#open").click();
  await expect(field.locator("#coordinates")).toHaveText("58.4059, 23.588");
  await page.bringToFront();
  await page.getByRole("button", { name: "Open profile menu" }).click();
  await page.getByRole("menuitem", { name: "Sign out" }).click();
  await page.getByRole("dialog").getByRole("button", { name: "Sign out" }).click();
  await expect(page).toHaveURL(/login/);
  await field.bringToFront();
  await expect(field.locator("#unlock")).toBeVisible();
  expect(await field.evaluate(() => localStorage.getItem("GhaylGeo.dashboard.field.v1"))).toBeNull();
});

for (const ar of [true, false]) {
  test("Geo checks all point rows locally and rechecks on correction " + ar, async ({ page }) => {
    await page.setViewportSize({ width: ar ? 360 : 1280, height: 900 });
    await seedAuthedSession(page, TEST_USER);
    await page.addInitScript(dark => localStorage.setItem("GhaylGeo.theme", dark ? "dark" : "light"), ar);
    await installShellMocks(page);
    await page.route("**/api/v1/identity/permissions", route => route.fulfill({
      json: ["Permissions.Geo.Workspace.Manage", "Permissions.Geo.Workspace.View"],
    }));
    const assets = [{ id: "old", code: "A01", label: "مسقط", category: "Park", latitude: 23, longitude: 58 }];
    await page.route("**/api/v1/geo/units", route => route.fulfill({ json: [] }));
    await page.route("**/api/v1/geo/workspace", route => route.fulfill({
      json: { revision: 5, data: { assets, inspections: [] } },
    }));
    const uploads: unknown[] = [];
    await page.route("**/api/v1/geo/import", route => {
      uploads.push(route.request().postDataJSON());
      return route.fulfill({ json: { revision: 6, data: { assets, inspections: [] } } });
    });
    await page.goto("/geo?culture=" + (ar ? "ar-OM" : "en-US"));
    await page.locator("main summary").filter({ hasText: ar ? "تسجيل أصل" : "Register asset" }).press("Enter");
    const point = (code: unknown, label = "حديقة") => ({
      type: "Feature", geometry: { type: "Point", coordinates: [58, 23] }, properties: { code, label, category: "Park" },
    });
    const upload = (features: unknown[]) => page.locator("main input[accept*='geojson']:not(#geo-layer-file)").setInputFiles({
      name: "review.geojson", mimeType: "application/geo+json",
      buffer: Buffer.from(JSON.stringify({ type: "FeatureCollection", features })),
    });
    const submit = page.getByRole("button", { name: ar ? /استيراد كل النقاط/ : /Import all points/ });
    await upload([point(" a01 "), point("B02"), point(" b02 "), point(7), point("C", " ")]);
    const issues = page.locator("main [role=alert] li");
    await expect(issues).toHaveCount(4);
    await expect(issues.first()).toContainText(ar ? "الرمز موجود" : "already in this register");
    await expect(issues.nth(1)).toContainText(ar ? "العنصر رقم 2" : "row 2");
    await expect(issues.nth(2)).toContainText("40");
    await expect(issues.last()).toContainText("140");
    await expect(submit).toHaveCount(0);
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
    await upload(Array.from({ length: 1000 }, (_, index) => point("G-" + index)));
    await expect(page.locator("main [role=alert]")).toContainText("999");
    await expect(submit).toHaveCount(0);
    const features = [point("007"), point("ß"), point("SS")];
    await upload(features);
    await expect(page.locator("main tbody tr")).toHaveCount(3);
    await expect(page.locator("main tbody tr").first()).toContainText("007");
    expect(uploads).toHaveLength(0);
    await submit.press("Enter");
    await expect(submit).toHaveCount(0);
    expect(uploads).toEqual([{ revision: 5, collection: { type: "FeatureCollection", features } }]);
  });
}
