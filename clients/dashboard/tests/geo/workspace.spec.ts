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
    const west = page.getByRole("button", { name: "W01 · West", exact: true });
    const east = page.getByRole("button", { name: "E02 · East", exact: true });
    await expect(east).toBeVisible();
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
    await expect(east).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBeTruthy();
    await page.screenshot({ path: test.info().outputPath("geo.png"), fullPage: true });
    await expect(page.getByRole("button", { name: /GeoJSON/ })).toHaveCount(0);
    await expect(page.locator("input[name=note]")).toHaveCount(0);
  });
}
