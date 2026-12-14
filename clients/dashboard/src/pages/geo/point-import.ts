import { position } from "./geometry";

const capacity = 1000;
const limits = { code: 40, label: 140, category: 80 } as const;
type Field = keyof typeof limits;
type Issue = { row: number } & (
  | { key: "pointsOnly" | "importExisting" }
  | { key: "importRepeated"; first: number }
  | { key: "importProperty"; field: Field; limit: number }
);

function object(value: unknown): value is Record<string, unknown> {
  return !!value && typeof value === "object" && !Array.isArray(value);
}

// Match .NET whitespace. Fold ASCII only so e.g. ß and SS remain distinct.
// The API is authoritative for all Unicode case comparisons.
const trim = (value: string) => value.replace(/^\p{White_Space}+|\p{White_Space}+$/gu, "");
const key = (code: string) => trim(code).replace(/[a-z]/g, c => c.toUpperCase());

export function parsePoints(bytes: ArrayBuffer) {
  const collection: unknown = JSON.parse(new TextDecoder("utf-8", { fatal: true }).decode(bytes));
  if (!object(collection) || collection.type !== "FeatureCollection" || "crs" in collection ||
      !Array.isArray(collection.features) || !collection.features.length || collection.features.length > capacity)
    throw new Error("Invalid collection");
  return { collection, features: collection.features as unknown[] };
}

export function checkPoints(features: unknown[], assets: { code: string }[]) {
  const remaining = capacity - assets.length;
  const registered = new Set(assets.map(asset => key(asset.code)));
  const codes = new Map<string, number>();
  const issues: Issue[] = [];
  const rows: string[][] = [];
  for (const [index, feature] of features.entries()) {
    const row = index + 1;
    const geometry = object(feature) && feature.geometry;
    if (!object(feature) || feature.type !== "Feature" || "crs" in feature ||
        !object(geometry) || geometry.type !== "Point" || "crs" in geometry) {
      issues.push({ row, key: "pointsOnly" });
      continue;
    }
    let coordinates;
    try {
      coordinates = position(geometry.coordinates);
    } catch {
      issues.push({ row, key: "pointsOnly" });
      continue;
    }
    const props = object(feature.properties) ? feature.properties : {};
    const invalid = (Object.keys(limits) as Field[]).find(field => {
      const value = props[field];
      return typeof value !== "string" || value.length > limits[field] || !trim(value) || value.includes("\0");
    });
    if (invalid) {
      issues.push({ row, key: "importProperty", field: invalid, limit: limits[invalid] });
      continue;
    }
    const code = trim(String(props.code));
    const normalized = key(code);
    const first = codes.get(normalized);
    if (registered.has(normalized)) issues.push({ row, key: "importExisting" });
    else if (first) issues.push({ row, key: "importRepeated", first });
    else codes.set(normalized, row);
    rows.push([code, ...coordinates.map(String)]);
  }
  return { issues, remaining, rows, available: remaining - features.length };
}
