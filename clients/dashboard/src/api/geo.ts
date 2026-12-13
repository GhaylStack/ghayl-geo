import { apiFetch } from "@/lib/api-client";

type Asset = { code: string; label: string; category: string; longitude: number; latitude: number };
export type Condition = "good" | "repair" | "unknown";
type Data = {
  assets: (Asset & { id: string })[];
  inspections: { assetId: string; condition: Condition; note: string; author: string; recorded: string }[];
};
export type Edit =
  | ({ route: "manage" } & Asset)
  | { route: "update"; id: string; condition: string; note: string };

type ResponseData = { revision: number; data: Data };
const base = "/api/v1/geo";
export const readWorkspace = () => apiFetch<ResponseData>(base + "/workspace");

export function saveWorkspace({ revision, edit }: { revision: number; edit: Edit }) {
  const { route, ...payload } = edit;
  return apiFetch<ResponseData>(base + "/" + route, {
    method: "POST",
    body: JSON.stringify({ revision, ...payload }),
  });
}

export async function exportAssets(condition: Condition | "all") {
  const filter = condition === "all" ? "" : "?condition=" + encodeURIComponent(condition);
  const blob = await apiFetch<Blob>(base + "/export" + filter, { responseType: "blob" });
  const link = document.createElement("a");
  link.href = URL.createObjectURL(blob);
  link.download = "assets.geojson";
  link.click();
  window.setTimeout(() => URL.revokeObjectURL(link.href), 1000);
}
