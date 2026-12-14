import { matches, type Position, type SpatialQuery } from "@/pages/geo/geometry";
import { apiFetch } from "@/lib/api-client";

export type Asset = { code: string; label: string; category: string; longitude: number; latitude: number };
export type Condition = "good" | "repair" | "unknown";
type Data = {
  assets: (Asset & { id: string })[];
  changes?: { assetId: string; previousLongitude: number; previousLatitude: number; longitude: number;
    latitude: number; reason: string; author: string; recorded: string }[];
  inspections: { assetId: string; condition: Condition; note: string; author: string; recorded: string; attachment?: string; requestId?: string }[];
};
export type Edit =
  | ({ route: "manage" } & Asset)
  | { route: "relocate"; id: string; longitude: number; latitude: number; reason: string }
  | { route: "import"; collection: unknown }
  | { route: "update"; id: string; condition: string; note: string; requestId: string; attachment?: string };

export type ResponseData = { revision: number; data: Data };
const base = "/api/v1/geo";
const scope = (unit: string) => unit ? "?unit=" + encodeURIComponent(unit) : "";
export const readUnits = () => apiFetch<{ id: string; name: string; arabicName?: string }[]>(base + "/units");
export const readFieldAccess = (unit: string) => apiFetch<{ tenant: string; actor: string; unit: string }>(
  base + "/field-access" + scope(unit), { cache: "no-store" });
export const readWorkspace = (unit: string) => apiFetch<ResponseData>(base + "/workspace" + scope(unit));

export function saveWorkspace({ unit, revision, edit }: { unit: string; revision: number; edit: Edit }) {
  const { route, ...payload } = edit;
  return apiFetch<ResponseData>(base + "/" + route + scope(unit), {
    method: "POST",
    body: JSON.stringify({ revision, ...payload }),
  });
}

type Filters = { spatial?: SpatialQuery; condition: Condition | "all"; unit: string; category: string; q: string };
export async function fetchExport({ condition, unit, category, q, spatial }: Filters) {
  const params = new URLSearchParams(scope(unit));
  if (condition !== "all") params.set("condition", condition);
  if (category) params.set("category", category);
  if (q.trim()) params.set("q", q.trim());
  const filter = "?" + params.toString();
  // Always reauthorize the server export. The selected geometry stays on this device.
  const blob = await apiFetch<Blob>(base + "/export" + filter, { responseType: "blob", cache: "no-store" });
  if (!spatial) return blob;
  const collection = JSON.parse(await blob.text());
  collection.features = collection.features.filter((feature: { geometry: { coordinates: Position } }) =>
    matches(spatial, feature.geometry.coordinates));
  return new Blob([JSON.stringify(collection)], { type: "application/geo+json" });
}

export async function exportAssets(filters: Filters) {
  const blob = await fetchExport(filters);
  const link = document.createElement("a");
  link.href = URL.createObjectURL(blob);
  link.download = "assets.geojson";
  link.click();
  window.setTimeout(() => URL.revokeObjectURL(link.href), 1000);
}

export async function downloadEvidence(id: string) {
  const blob = await apiFetch<Blob>("/api/v1/files/" + encodeURIComponent(id) + "/evidence", {
    responseType: "blob", cache: "no-store",
  });
  const link = document.createElement("a");
  link.href = URL.createObjectURL(blob);
  link.download = blob.type === "image/png" ? "evidence.png" : "evidence.jpg";
  link.click();
  window.setTimeout(() => URL.revokeObjectURL(link.href), 1000);
}
