import { expect, test } from "@playwright/test";
import { installShellMocks } from "../helpers/shell-mocks";

for (const locale of ["en-US", "ar-OM"]) {
  test(`Local imagery stays aligned and private offline in ${locale}`, async ({ page, context, baseURL }) => {
    test.setTimeout(60000);
    await page.setViewportSize({ width: locale === "ar-OM" ? 360 : 1280, height: 850 });
    const permissions = ["View", "Inspect", "Export"].map(x => "Permissions.Geo.Workspace." + x);
    const points = [
      { id: "west", code: "A-01", label: "مرفق", category: "Park", longitude: 57.75, latitude: 23.6875 },
      { id: "east", code: "A-02", label: "Site", category: "Park", longitude: 59.25, latitude: 22.5625 },
    ];
    const external: string[] = [];
    const uploads: string[] = [];
    context.on("request", request => {
      const url = new URL(request.url());
      if (url.protocol.startsWith("http") && url.origin !== new URL(baseURL!).origin) external.push(url.origin);
      const body = request.postData() ?? "";
      if (body.includes("image/jpeg") || body.includes("Local QA") || body.includes("NASA EOSDIS")) uploads.push(url.pathname);
    });
    await installShellMocks(page);
    // Exercise the shipped same-origin configuration. The Vite development
    // override points to a separate API origin and would invalidate this check.
    await page.route("**/config.json*", route => route.fulfill({ path: "public/config.json" }));
    await page.route("**/api/v1/identity/permissions", route => route.fulfill({ json: permissions }));
    await page.route("**/api/v1/geo/units", route => route.fulfill({ json: [] }));
    await page.route("**/api/v1/geo/workspace", route => route.fulfill({
      json: { revision: 1, data: { assets: points, inspections: [] } },
    }));
    let allowed = true;
    await page.route("**/api/v1/geo/field-access", route => route.fulfill({
      status: allowed ? 200 : 401, json: { tenant: "acme", actor: "owner", unit: "" },
    }));
    await page.route("**/api/v1/geo/export**", route => route.fulfill({ json: {
      type: "FeatureCollection", features: points.map(({ longitude, latitude, id, ...properties }) => ({
        type: "Feature", id, geometry: { type: "Point", coordinates: [longitude, latitude] }, properties,
      })),
    } }));
    await page.goto("/config.json");
    await page.evaluate(({ permissions, locale }) => {
      const token = btoa(JSON.stringify({ sub: "owner", tenant: "acme", exp: Math.floor(Date.now() / 1000) + 3600 }));
      const prefix = "GhaylGeo.dashboard.";
      localStorage.setItem(prefix + "accessToken", "e30." + token + ".mock");
      localStorage.setItem(prefix + "tenant", "acme");
      localStorage.setItem(prefix + "permissions", JSON.stringify(permissions));
      localStorage.setItem(prefix + "lng", locale);
    }, { permissions, locale });
    await page.goto("/geo");
    const form = page.locator("#geo-aerial");
    await page.locator("details:has(#geo-aerial) summary").click();
    const fixture = process.env.GEO_OMAN_TEST_IMAGE;
    const source = fixture ? "NASA EOSDIS GIBS MODIS Terra Corrected Reflectance True Color, 2024-01-15" : "Local QA";
    const license = fixture ? "NASA Earthdata open use with attribution" : "Synthetic fixture";
    const image = fixture ?? {
      name: "checker.png", mimeType: "image/png", buffer: Buffer.from(await page.evaluate(() => {
        const canvas = document.createElement("canvas");
        canvas.width = 128;
        canvas.height = 96;
        canvas.getContext("2d")!.fillRect(0, 0, 64, 48);
        return canvas.toDataURL().split(",")[1];
      }), "base64"),
    };
    await form.locator("[name=image]").setInputFiles(image);
    for (const [name, value] of Object.entries({ source, license, west: "60", east: "57", south: "22", north: "24.25" }))
      await form.locator(`[name=${name}]`).fill(value);
    await form.locator("[name=rights]").check();
    await form.locator("[type=submit]").click();
    await expect(page.locator("main [role=alert]")).toBeVisible();
    await form.locator("[name=west]").fill("57");
    await form.locator("[name=east]").fill("60");
    await form.locator("[type=submit]").click();
    const raster = page.locator("main img[src^='data:image/jpeg']");
    await expect(raster).toBeVisible();
    await raster.evaluate(el => (el as HTMLImageElement).decode());
    const frame = (await raster.boundingBox())!;
    for (const [idx, fraction] of [0.25, 0.75].entries()) {
      const dot = (await page.locator("main button[title]").nth(idx).boundingBox())!;
      expect(Math.abs(dot.x + dot.width / 2 - frame.x - frame.width * fraction)).toBeLessThan(1);
      expect(Math.abs(dot.y + dot.height / 2 - frame.y - frame.height * fraction)).toBeLessThan(1);
    }
    await expect(page.locator("html")).toHaveAttribute("dir", locale === "ar-OM" ? "rtl" : "ltr");
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBeTruthy();
    await page.locator("details:has(#geo-aerial) summary").click();
    await page.locator("details:has(input[name=pass]) summary").click();
    const pass = crypto.randomUUID();
    await page.locator("input[name=pass]").fill(pass);
    await page.locator("input[name=pass]").press("Enter");
    await page.locator("a[href='/geo-field/index.html']").click();
    await page.locator("#open").waitFor();
    await context.setOffline(true);
    await page.reload();
    await page.locator("#unlock input").fill(pass);
    await page.locator("#open").click();
    await expect(page.locator("#source")).toContainText(source);
    await expect(page.locator("#source")).toContainText(license);
    await expect(page.locator("#grid image")).toHaveCount(1);
    const placement = await page.evaluate(() => {
      const image = document.querySelector("#grid image")!;
      const dot = document.querySelector("#grid .current")!;
      return (Number(dot.getAttribute("cx")) - Number(image.getAttribute("x"))) / Number(image.getAttribute("width"));
    });
    expect(placement).toBeCloseTo(0.25);
    await page.locator("#grid image").evaluate(async element => {
      const image = new Image();
      image.src = element.getAttribute("href")!;
      await image.decode();
    });
    await page.locator("#grid").screenshot({ path: test.info().outputPath("offline-grid.png") });
    await page.locator("#imagery").click();
    await expect(page.locator("#grid image")).toHaveCount(0);
    await page.locator("#imagery").click();
    await expect(page.locator("#grid image")).toHaveCount(1);
    await page.locator("textarea").fill("Private observation");
    await page.locator("#queue").click();
    await expect(page.locator("#pending li")).toHaveCount(1);
    const packet = await page.evaluate(() => localStorage.getItem("GhaylGeo.dashboard.field.v1"));
    expect(packet).toBeTruthy();
    for (const value of [source, license, "Private observation", "data:image"]) expect(packet).not.toContain(value);
    const paths = await page.evaluate(async () => (await (await caches.open("ghayl-geo-field-v5")).keys())
      .map(r => new URL(r.url).pathname));
    expect(paths.sort()).toEqual(["/geo-field/index.html", "/geo-field/field.js", "/geo-field/vault.js",
      "/geo-field/field.css", "/fonts/tajawal-arabic-400.woff2", "/fonts/tajawal-latin-400.woff2"].sort());
    await context.setOffline(false);
    await page.locator("#area").waitFor();
    allowed = false;
    await page.locator("textarea").fill("Rejected");
    await page.locator("#queue").click();
    await expect(page.locator("#unlock")).toBeVisible();
    expect(await page.evaluate(() => localStorage.getItem("GhaylGeo.dashboard.field.v1"))).toBe(packet);
    expect(external).toEqual([]);
    expect(uploads).toEqual([]);
  });
}
