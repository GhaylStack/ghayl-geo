export type Position = [number, number];
export type Geometry =
  | { type: "Point"; coordinates: Position }
  | { type: "LineString"; coordinates: Position[] }
  | { type: "Polygon"; coordinates: Position[][] };
export type LocalFeature = {
  type: "Feature"; geometry: Geometry; id?: number | string;
  properties: Record<string, unknown> | null;
};
export type Layer = {
  type: "FeatureCollection"; name: string; features: LocalFeature[];
};
export type Overlay = { layer: Layer; hidden: boolean };
export type SpatialQuery = { geometry: Geometry; metres: number };

const same = (a: Position, b: Position) => a[0] === b[0] && a[1] === b[1];
const cross = (a: Position, b: Position, c: Position) =>
  (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]);
function onEdge(a: Position, b: Position, p: Position) {
  return Math.abs(cross(a, b, p)) <= 1e-12 * Math.hypot(b[0] - a[0], b[1] - a[1]) &&
    p[0] >= Math.min(a[0], b[0]) && p[0] <= Math.max(a[0], b[0]) &&
    p[1] >= Math.min(a[1], b[1]) && p[1] <= Math.max(a[1], b[1]);
}
function intersects(a: Position, b: Position, c: Position, d: Position) {
  return onEdge(a, b, c) || onEdge(a, b, d) || onEdge(c, d, a) || onEdge(c, d, b) ||
    (cross(a, b, c) * cross(a, b, d) < 0 && cross(c, d, a) * cross(c, d, b) < 0);
}

// Boundary is distinct so a point on a courtyard edge remains selectable.
function classify(ring: Position[], p: Position) {
  let inside = false;
  for (let i = 1; i < ring.length; i++) {
    const a = ring[i - 1], b = ring[i];
    if (onEdge(a, b, p)) return "edge";
    if ((a[1] > p[1]) !== (b[1] > p[1]) &&
        p[0] < a[0] + (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1])) inside = !inside;
  }
  return inside ? "inside" : "outside";
}

export class UnsupportedShape extends Error {
  readonly issue: "splitShape" | "unsupportedShape";

  constructor(issue: "splitShape" | "unsupportedShape") {
    super(issue);
    this.issue = issue;
  }
  row?: number;
}

export function position(value: unknown): Position {
  if (!Array.isArray(value) || value.length !== 2 || !value.every(Number.isFinite) ||
      Math.abs(value[0]) > 180 || Math.abs(value[1]) > 90) throw new Error();
  return [value[0], value[1]];
}

function path(value: unknown): Position[] {
  if (!Array.isArray(value) || value.length < 2 || value.length > 500) throw new Error();
  const vertices = value.map(position);
  for (let i = 1; i < vertices.length; i++) {
    const a = vertices[i - 1], b = vertices[i];
    if (Math.abs(a[0] - b[0]) > 180) throw new UnsupportedShape("splitShape");
    if (same(a, b)) throw new Error();
  }
  return vertices;
}

function polygon(value: unknown): Position[][] {
  if (!Array.isArray(value) || !value.length || value.length > 12) throw new Error();
  const rings = value.map(path);
  if (rings.flat().length > 500) throw new Error();
  for (const [n, ring] of rings.entries()) {
    const last = ring.length - 1;
    if (last < 3 || !same(ring[0], ring[last])) throw new Error();
    let area = 0;
    for (let i = 0; i < last; i++) {
      const a = ring[i], b = ring[i + 1], c = ring[(i + 2) % last];
      area += cross(ring[0], a, b);
      if (onEdge(a, b, c) || onEdge(b, c, a)) throw new Error();
      for (let j = i + 2; j < last; j++) {
        if (i === 0 && j === last - 1) continue;
        if (intersects(a, b, ring[j], ring[j + 1])) throw new Error();
      }
      for (const other of rings.slice(0, n))
        for (let j = 1; j < other.length; j++)
          if (intersects(a, b, other[j - 1], other[j])) throw new Error();
    }
    if (!Number.isFinite(area) || area === 0) throw new Error();
    if (n && classify(rings[0], ring[0]) !== "inside") throw new Error();
    for (const hole of rings.slice(1, n))
      if (classify(hole, ring[0]) !== "outside" || classify(ring, hole[0]) !== "outside") throw new Error();
    // RFC 7946 exterior counterclockwise and interior clockwise, including legacy imports.
    if ((area > 0) !== (n === 0)) ring.reverse();
  }
  return rings;
}

export function parts(g: Geometry): Position[][] {
  if (g.type === "Polygon") return g.coordinates;
  return [g.type === "Point" ? [g.coordinates] : g.coordinates];
}

function geometry(value: unknown): Geometry {
  if (!value || typeof value !== "object" || !("type" in value) || "crs" in value)
    throw new Error();
  if (!("coordinates" in value)) throw new UnsupportedShape("unsupportedShape");
  const { type, coordinates } = value;
  if (type === "Point") return { type, coordinates: position(coordinates) };
  if (type === "LineString") return { type, coordinates: path(coordinates) };
  if (type === "Polygon") return { type, coordinates: polygon(coordinates) };
  throw new UnsupportedShape("unsupportedShape");
}

export function parseLayer(input: unknown, fallback: string): Layer {
  if (!input || typeof input !== "object" || "crs" in input || !("type" in input) ||
      input.type !== "FeatureCollection" || !("features" in input) || !Array.isArray(input.features) ||
      !input.features.length || input.features.length > 100) throw new Error();
  const name = ("name" in input && typeof input.name === "string" && input.name.trim() || fallback).trim().slice(0, 100);
  if (!name) throw new Error();
  let count = 0;
  const features = input.features.map((f, index): LocalFeature => {
    try {
      if (!f || f.type !== "Feature" || "crs" in f || !(f.properties === null ||
          (typeof f.properties === "object" && !Array.isArray(f.properties))) ||
          (f.id !== undefined && typeof f.id !== "string" && !Number.isFinite(f.id))) throw new Error();
      const shape = geometry(f.geometry);
      count += parts(shape).flat().length;
      if (count > 2000) throw new Error();
      return { type: "Feature", id: f.id, geometry: shape, properties: f.properties };
    } catch (error) {
      if (error instanceof UnsupportedShape) {
        error.row = index + 1;
        throw error;
      }
      throw new Error(String(index + 1));
    }
  });
  return { type: "FeatureCollection", name, features };
}

export function matches({ geometry: g, metres }: SpatialQuery, p: Position): boolean {
  if (g.type === "Polygon") {
    const [outer, ...holes] = g.coordinates;
    const inside = (point: Position) =>
      classify(outer, point) !== "outside" && !holes.some(h => classify(h, point) === "inside");
    return inside(p) || (Math.abs(p[0]) === 180 && inside([-p[0], p[1]]));
  }
  const rad = Math.PI / 180, radius = 6371008.8;
  const delta = (degrees: number) => degrees > 180 ? degrees - 360 : degrees < -180 ? degrees + 360 : degrees;
  if (g.type === "Point") {
    const [lon, lat] = g.coordinates;
    const h = Math.sin((lat - p[1]) * rad / 2) ** 2 +
      Math.cos(lat * rad) * Math.cos(p[1] * rad) * Math.sin(delta(lon - p[0]) * rad / 2) ** 2;
    return 2 * radius * Math.asin(Math.min(1, Math.sqrt(h))) <= metres;
  }
  // Local tangent plane. Move the entire segment to its nearest world copy,
  // never its endpoints independently (that could create a false crossing).
  const scale = radius * rad;
  const xScale = Math.cos(p[1] * rad) * scale;
  for (let i = 1; i < g.coordinates.length; i++) {
    const a = g.coordinates[i - 1], b = g.coordinates[i];
    const centre = (a[0] + b[0]) / 2;
    const x = (delta(centre - p[0]) + a[0] - centre) * xScale, y = (a[1] - p[1]) * scale;
    const dx = (b[0] - a[0]) * xScale, dy = (b[1] - a[1]) * scale, length2 = dx * dx + dy * dy;
    const t = length2 ? Math.max(0, Math.min(1, -(x * dx + y * dy) / length2)) : 0;
    if (Math.hypot(x + t * dx, y + t * dy) <= metres) return true;
  }
  return false;
}
