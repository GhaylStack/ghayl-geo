import assert from "node:assert/strict";
import { test } from "node:test";
import { parseLayer, matches, UnsupportedShape } from "../clients/dashboard/src/pages/geo/geometry.ts";

const feature = (type, coordinates) => ({
  type: "Feature", id: "A-01", properties: { name: "مرفق", owner: { source: "Test" } },
  geometry: { type, coordinates },
});
const collection = (...features) => ({ type: "FeatureCollection", name: "Test", features });
const ring = (min, max) => [[min, min], [max, min], [max, max], [min, max], [min, min]];
const shape = (...rings) => parseLayer(collection(feature("Polygon", rings)), "area").features[0].geometry;

test("WGS84 feature IDs and properties survive a round trip, with normalized winding", () => {
  const input = collection(feature("Point", [58.4, 23.58]), feature("LineString", [[0, 1], [1, 2]]),
    feature("Polygon", [ring(0, 10).reverse(), ring(2, 4)]));
  const result = parseLayer(input, "unused");
  assert.deepEqual(result.features[2].geometry.coordinates, [ring(0, 10), ring(2, 4).reverse()]);
  assert.deepEqual(result.features[2].properties, input.features[2].properties);
  assert.deepEqual(parseLayer(JSON.parse(JSON.stringify(result)), "unused"), result);
});

test("invalid second feature aborts the entire layer and identifies its row", () => {
  for (const bad of [
    feature("Point", [181, 23]), feature("Point", [0, -91]), feature("Point", [null, 2]),
    feature("Point", [1, 2, 3]), feature("Point", ["0", 3]), feature("Point", [Infinity, 0]),
    feature("LineString", [[0, 0]]), feature("LineString", [[1, 2], [1, 2]]),
  ]) assert.throws(() => parseLayer(collection(feature("Point", [0, 0]), bad), "x"), /^Error: 2$/);
  assert.throws(() => parseLayer({ ...collection(feature("Point", [0, 0])), crs: {} }, "x"));
});

test("unsupported features keep the specific recovery instruction and the failing row", () => {
  for (const [bad, issue] of [
    [feature("LineString", [[179, 1], [-179, 1]]), "splitShape"],
    [feature("MultiPoint", [[1, 0]]), "unsupportedShape"],
  ]) {
    const input = collection(feature("Point", [0, 0]), bad);
    assert.throws(() => parseLayer(input, "x"), error =>
      error instanceof UnsupportedShape && error.issue === issue && error.row === 2 && error.message === issue);
  }
});

test("reject unclosed, collinear, self-crossing, touching or backtracking polygon rings", () => {
  for (const bad of [
    [[0, 0], [1, 0], [0, 1]], [[0, 0], [1, 0], [2, 0], [0, 0]],
    [[0, 0], [4, 3], [0, 3], [2, 0], [0, 0]],
    [[0, 0], [4, 0], [4, 4], [2, 0], [0, 4], [0, 0]],
    [[0, 0], [4, 0], [2, 0], [2, 2], [0, 0]],
  ]) assert.throws(() => shape(bad));
});

test("holes cannot touch, overlap, nest or escape", () => {
  for (const holes of [[ring(0, 2)], [ring(8, 12)], [ring(11, 12)], [ring(1, 4), ring(2, 3)],
    [ring(1, 4), ring(3, 6)]]) assert.throws(() => shape(ring(0, 10), ...holes));
});

test("polygon boundaries count, interiors of holes do not", () => {
  const filter = { geometry: shape(ring(0, 10), ring(2, 4)), metres: 0 };
  for (const p of [[0, 0], [0, 3], [1, 1], [2, 3], [10, 5]]) assert.ok(matches(filter, p));
  for (const p of [[-1, 0], [3, 3], [10.01, 5]]) assert.ok(!matches(filter, p));
});

test("distance to a finite route uses endpoints and closest segment", () => {
  const filter = { geometry: feature("LineString", [[0, 0], [1, 0], [1, 1]]).geometry, metres: 100 };
  assert.ok(matches(filter, [0.5, 0.0008]));
  assert.ok(!matches(filter, [0.5, 0.001]));
  assert.ok(!matches(filter, [-0.01, 0]));
  assert.ok(matches(filter, [1, 1.0005]));
  assert.ok(matches({ geometry: feature("Point", [0, 60]).geometry, metres: 60 }, [0.001, 60]));
});

test("feature and coordinate limits apply before a layer can be selected", () => {
  const points = Array.from({ length: 501 }, (_, i) => [i / 100, 0]);
  assert.throws(() => parseLayer(collection(feature("LineString", points)), "route"));
  assert.throws(() => parseLayer(collection(...Array(101).fill(feature("Point", [0, 0]))), "sites"));
  assert.throws(() => parseLayer(collection(...Array(5).fill(feature("LineString", points.slice(0, 500)))), "route"));
});
