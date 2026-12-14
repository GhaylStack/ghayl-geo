import { expect, test, type Download } from "@playwright/test";
import { installShellMocks } from "../helpers/shell-mocks";
import { matches, parseLayer } from "../../src/pages/geo/geometry";

test("WGS84 proximity across the antimeridian and unsupported paths", () => {
  const geometry = { type: "Point" as const, coordinates: [179.999, 0] as [number, number] };
  expect(matches({ geometry, metres: 223 }, [-179.999, 0])).toBe(true);
  expect(matches({ geometry, metres: 222 }, [-179.999, 0])).toBe(false);
  expect(matches({ geometry: { type: "Point", coordinates: [-180, 15] }, metres: 0 }, [180, 15])).toBe(true);
  for (const sign of [1, -1]) {
    const edge = 180 * sign, adjacent = 179 * sign;
    const query = { geometry: { type: "Polygon" as const, coordinates: [
      [[adjacent, 0], [edge, 0], [edge, 1], [adjacent, 1], [adjacent, 0]] as [number, number][],
    ] }, metres: 0 };
    expect(matches(query, [-edge, 0.5])).toBe(true);
    expect(matches(query, [-edge, 1.01])).toBe(false);
    expect(matches(query, [-adjacent, 0.5])).toBe(false);
  }
  expect(matches({ geometry: { type: "LineString", coordinates: [[-179.999, -1], [-179.999, 1]] },
    metres: 223 }, [179.999, 0])).toBe(true);
  expect(matches({ geometry: { type: "LineString", coordinates: [[-1, 0], [1, 0]] },
    metres: 223 }, [180, 0])).toBe(false);
  const collection = (geometry: unknown) => parseLayer({ type: "FeatureCollection",
    features: [{ type: "Feature", properties: null, geometry }] }, "Layer");
  expect(() => collection({ type: "Polygon", coordinates: [[[179, 1], [-179, 1], [179, 2], [179, 1]]] })).toThrow("splitShape");
  expect(() => collection({ type: "MultiPoint", coordinates: [[1, 1], [2, 2]] })).toThrow("unsupportedShape");
});

async function readDownload(file: Download) {
  const stream = await file.createReadStream();
  const chunks: Buffer[] = [];
  for await (const chunk of stream) chunks.push(chunk);
  return JSON.parse(Buffer.concat(chunks).toString("utf8"));
}

for (const locale of ["ar-OM", "en-US"]) {
  test(`GeoJSON layer round trip, spatial filter, field pack and restore in ${locale}`, async ({ page, context, baseURL }) => {
    test.setTimeout(90000);
    await page.setViewportSize({ width: locale === "ar-OM" ? 360 : 1280, height: 850 });
    const permissions = ["View", "Inspect", "Export"].map(name => "Permissions.Geo.Workspace." + name);
    const points = [58.40, 58.41, 58.42].map((longitude, i) => ({
      id: "id-" + i, code: "M-" + i, label: "مرفق", category: "Park", longitude, latitude: 23.58,
    }));
    const sent: string[] = [];
    context.on("request", request => {
      const url = new URL(request.url());
      if (url.protocol.startsWith("http") && (url.origin !== new URL(baseURL!).origin ||
          (request.url() + request.postData()).includes("LOCAL-ONLY"))) sent.push(url.pathname);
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
    await page.route("**/api/v1/geo/field-access", route => route.fulfill({
      json: { tenant: "acme", actor: "owner", unit: "" },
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
    const controls = page.locator("details:has(#geo-draw)");
    await controls.locator("summary").click();
    const file = page.locator("#geo-layer-file");
    const load = (data: unknown) => file.setInputFiles({
      name: "test.geojson", mimeType: "application/geo+json", buffer: Buffer.from(JSON.stringify(data)),
    });
    const features = [
      { type: "Feature", properties: { name: "LOCAL-ONLY route" }, id: "L", geometry: {
        type: "LineString", coordinates: [[58.41, 23.57], [58.41, 23.59]],
      } },
      { type: "Feature", properties: { name: "مضلع" }, id: "P", geometry: { type: "Polygon", coordinates: [
        [[58.39, 23.56], [58.43, 23.56], [58.43, 23.6], [58.39, 23.6], [58.39, 23.56]],
        [[58.405, 23.57], [58.405, 23.59], [58.415, 23.59], [58.415, 23.57], [58.405, 23.57]],
      ] } },
    ];
    const layer = { type: "FeatureCollection", name: "LOCAL-ONLY map", features };
    await load({ ...layer, features: [features[0], { ...features[1], geometry: { type: "Polygon", coordinates: [] } }] });
    await expect(controls.getByRole("alert")).toContainText("2");
    await expect(page.locator("#geo-spatial")).toHaveCount(0);
    await load(layer);
    const selector = page.locator("#geo-spatial");
    await selector.selectOption("0-0");
    await load({ ...layer, features: [features[0], { ...features[0], geometry: {
      type: "LineString", coordinates: [[179, 0], [-179, 0]],
    } }] });
    await expect(controls.getByRole("alert")).toContainText("180°");
    await expect(controls.getByRole("alert")).toContainText("2");
    await expect(selector).toHaveValue("0-0");
    const markers = page.locator("main button[title]");
    await expect(markers).toHaveCount(1);
    await expect(markers).toHaveAttribute("title", "M-1");
    await selector.selectOption("0-1");
    await expect(markers).toHaveCount(2);
    await expect(page.locator("main section button.block[aria-pressed]")).toHaveCount(2);
    const download = page.waitForEvent("download");
    await page.getByRole("button", { name: /GeoJSON/ }).first().click();
    const subset = await readDownload(await download);
    expect(subset.features.map((item: { id: string }) => item.id)).toEqual(["id-0", "id-2"]);
    const original = page.waitForEvent("download");
    await controls.getByRole("button", { name: /Download layer|تنزيل الطبقة/ }).click();
    expect(await readDownload(await original)).toEqual(layer);
    await controls.locator("input[type=checkbox]").uncheck();
    await expect(markers).toHaveCount(3);
    await controls.locator("input[type=checkbox]").check();
    const draw = page.locator("#geo-draw");
    await draw.locator("input[name=name]").fill("Garden");
    await draw.locator("select").selectOption("Polygon");
    await draw.locator("textarea").fill("58.39,23.57\n58.41,23.57\n58.40,23.59");
    await draw.getByRole("button", { name: /Add shape|إضافة الشكل/ }).click();
    await expect(controls.getByText("Garden", { exact: true })).toBeVisible();
    await expect(page.locator("main path[fill-rule=evenodd]")).toHaveCount(3);
    await expect(page.locator("html")).toHaveAttribute("dir", locale === "ar-OM" ? "rtl" : "ltr");
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBeTruthy();
    await selector.selectOption("0-1");
    const area = page.locator("details:has(input[name=pass])");
    await area.locator("summary").click();
    await area.locator("input[name=include-layers]").check();
    const pass = crypto.randomUUID();
    await area.locator("input[name=pass]").fill(pass);
    await area.locator("input[name=pass]").press("Enter");
    await page.locator("a[href='/geo-field/index.html']").click();
    await page.locator("#open").waitFor();
    await context.setOffline(true);
    await page.reload();
    await page.locator("#unlock input").fill(pass);
    await page.locator("#open").click();
    await expect(page.locator("#source")).toContainText("LOCAL-ONLY map");
    await expect(page.locator("#grid path")).toHaveCount(3);
    await expect(page.locator("#asset option")).toHaveCount(2);
    expect(await page.evaluate(() => localStorage.getItem("GhaylGeo.dashboard.field.v1"))).not.toContain("LOCAL-ONLY");
    await context.setOffline(false);
    await page.goto("/geo");
    await area.locator("summary").click();
    await area.locator("input[name=pass]").fill(pass);
    await area.locator("button[name=restore]").click();
    await controls.locator("summary").click();
    await expect(selector.locator("option")).toHaveCount(4);
    await draw.locator("input[name=name]").fill("Picked route");
    await draw.getByRole("button", { name: /Draw on grid|الرسم على الشبكة/ }).click();
    const picker = page.locator("main button.cursor-crosshair");
    await picker.click({ position: { x: 40, y: 45 } });
    await picker.click({ position: { x: 130, y: 135 } });
    await expect(draw.locator("textarea")).toHaveValue(/[0-9]+,[0-9.]+\n[0-9.]+,[0-9.]+/);
    await draw.getByRole("button", { name: /Add shape|إضافة الشكل/ }).click();
    await expect(selector.locator("option")).toHaveCount(5);
    await expect(picker).toHaveCount(0);
    expect(sent).toEqual([]);
  });
}
