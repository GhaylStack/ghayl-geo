import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { parseLayer, parts, UnsupportedShape, type Layer, type Overlay, type Position, type SpatialQuery } from "./geometry";

const control = "block w-full min-w-0 rounded-md border border-[var(--color-border)] bg-[var(--color-card)] p-2";
const colors = ["#0369a1", "#be123c", "#047857", "#7e22ce"];

function download(layer: Layer) {
  const link = document.createElement("a");
  link.download = "layer.geojson";
  link.href = URL.createObjectURL(new Blob([JSON.stringify(layer)], { type: "application/geo+json" }));
  link.click();
  window.setTimeout(() => URL.revokeObjectURL(link.href), 1000);
}

export function useVectorLayers() {
  const { t } = useTranslation("geo");
  const [entries, setEntries] = useState<Overlay[]>([]);
  const [error, setError] = useState("");
  const [active, setActive] = useState("");
  const [metres, setMetres] = useState(100);
  const [busy, setBusy] = useState(false);
  const [drawing, setDrawing] = useState(false);
  const [text, setText] = useState("");
  const layers = entries.filter(e => !e.hidden).map(e => e.layer);
  const options = layers.flatMap((layer, i) => layer.features.map((feature, j) => {
    const label = feature.properties?.name ?? feature.properties?.label ?? feature.id;
    const name = typeof label === "string" || typeof label === "number" ? String(label).slice(0, 100) : "";
    return { value: i + "-" + j, geometry: feature.geometry,
      title: [layer.name, j + 1, t(feature.geometry.type), name].filter(Boolean).join(" · ") };
  }));
  const selected = options.find(o => o.value === active);
  const spatial: SpatialQuery | undefined = selected && { geometry: selected.geometry, metres };
  const vertices = options.flatMap(o => parts(o.geometry).flat());

  function add(layer: Layer) {
    if (entries.length >= 4 || new Blob([JSON.stringify(layer)]).size > 256000) throw new Error();
    setEntries([...entries, { layer, hidden: false }]);
    setError("");
  }

  async function load(file?: File) {
    if (!file) return;
    setBusy(true);
    try {
      if (file.size > 256000) throw new Error();
      const data = JSON.parse(new TextDecoder("utf-8", { fatal: true }).decode(await file.arrayBuffer()));
      add(parseLayer(data, file.name.replace(/\.geojson$|\.json$/i, "")));
    } catch (reason) {
      const row = reason instanceof UnsupportedShape ? reason.row :
        reason instanceof Error && /^\d+$/.test(reason.message) ? reason.message : "";
      const message = reason instanceof UnsupportedShape ? t(reason.message) : t("shapeError");
      setError(message + (row ? " · " + t("row") + " " + row : ""));
    } finally { setBusy(false); }
  }

  function draw(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const values = new FormData(form);
    const name = String(values.get("name")).trim();
    const type = String(values.get("shape"));
    try {
      const coords = text.trim().split(/\r?\n/).map(line =>
        line.split(",").map(value => value.trim() ? Number(value) : NaN));
      const end = coords.at(-1)!;
      if (type === "Polygon" && (end[0] !== coords[0][0] || end[1] !== coords[0][1])) coords.push(coords[0]);
      const feature = { type: "Feature", properties: { name },
        geometry: { type, coordinates: type === "Polygon" ? [coords] : coords } };
      add(parseLayer({ type: "FeatureCollection", name, features: [feature] }, name));
      setText("");
      setDrawing(false);
      form.reset();
    } catch (reason) { setError(reason instanceof UnsupportedShape ? t(reason.message) : t("shapeError")); }
  }

  function restore(saved: Layer[]) {
    if (!saved.length || saved.length > 4 || entries.length) throw new Error();
    setEntries(saved.map(layer => ({ layer: parseLayer(layer, layer.name), hidden: false })));
    setActive("");
    setError("");
  }

  const controls = <details className="min-w-0 space-y-3 rounded-xl border border-[var(--color-border)] p-4">
    <summary className="cursor-pointer font-semibold">{t("vectors")} · {entries.length}/4</summary>
    <p>{t("vectorHelp")}</p>
    <label className="block min-w-0">{t("vectorFile")}
      <Input id="geo-layer-file" type="file" accept=".geojson,.json" disabled={busy || entries.length >= 4}
        onChange={event => { void load(event.target.files?.[0]); event.target.value = ""; }} />
    </label>
    {error && <p role="alert">{error}</p>}
    {entries.map(({ layer, hidden }, i) => <div key={i} className="flex flex-wrap items-center gap-2">
      <label className="min-w-0 break-words"><input type="checkbox" checked={!hidden} disabled={busy} onChange={() => {
        setEntries(entries.map((e, j) => j === i ? { ...e, hidden: !hidden } : e));
        setActive("");
      }} /> <bdi>{layer.name}</bdi> · {layer.features.length}</label>
      <Button variant="outline" onClick={() => download(layer)}>{t("downloadLayer")}</Button>
      <Button variant="outline" disabled={busy} onClick={() => {
        if (!window.confirm(t("removeLayerConfirm"))) return;
        setActive("");
        setEntries(entries.filter((_, j) => j !== i));
      }}>{t("removeLayer")}</Button>
    </div>)}
    {options.length > 0 && <div className="grid min-w-0 gap-3 sm:grid-cols-2">
      <label className="min-w-0">{t("spatial")}
        <select id="geo-spatial" className={control} value={active} onChange={e => setActive(e.target.value)}>
          <option value="">{t("all")}</option>
          {options.map(o => <option value={o.value} key={o.value}>{o.title}</option>)}
        </select>
      </label>
      {selected && selected.geometry.type !== "Polygon" && <label>{t("distance")}
        <select className={control} value={metres} onChange={e => setMetres(Number(e.target.value))}>
          {[10, 50, 100, 250, 500, 1000, 5000, 10000, 50000].map(n => <option key={n}>{n}</option>)}
        </select>
      </label>}
    </div>}
    <form id="geo-draw" className="grid min-w-0 items-end gap-3 sm:grid-cols-2" onSubmit={draw}>
      <label>{t("shapeName")}<Input name="name" maxLength={100} required dir="auto" /></label>
      <label>{t("shapeType")}<select name="shape" className={control}>
        <option value="LineString">{t("LineString")}</option><option value="Polygon">{t("Polygon")}</option>
      </select></label>
      <label className="sm:col-span-2">{t("shapeVertices")}
        <textarea dir="ltr" className={control} rows={3} value={text} maxLength={18000} required
          placeholder={"58.40,23.58\n58.42,23.59"} onChange={e => setText(e.target.value)} />
      </label>
      <div className="flex flex-wrap gap-2 sm:col-span-2">
        <Button disabled={busy || entries.length >= 4}>{t("addShape")}</Button>
        <Button type="button" variant="outline" disabled={!drawing && entries.length >= 4}
          aria-pressed={drawing} onClick={() => setDrawing(!drawing)}>{t(drawing ? "finishDraw" : "startDraw")}</Button>
        <Button type="button" variant="outline" disabled={!text} onClick={() =>
          setText(text.trim().split("\n").slice(0, -1).join("\n"))}>{t("undoVertex")}</Button>
      </div>
    </form>
  </details>;

  const preview = text.trim().split("\n").map(line => line.split(",").map(Number))
    .filter((p): p is Position => p.length === 2 && p.every(Number.isFinite) && Math.abs(p[0]) <= 180 && Math.abs(p[1]) <= 90);
  function render(midX: number, midY: number, span: number) {
    const xy = ([x, y]: Position) => [50 + 80 * (x - midX) / span, 50 - 80 * (y - midY) / span];
    return <>
      <svg aria-hidden="true" className="pointer-events-none absolute inset-0 size-full" viewBox="0 0 100 100">
        {options.map(({ value, geometry }) => {
          const color = colors[Number(value.split("-")[0])];
          const current = active === value;
          if (geometry.type === "Point") {
            const [cx, cy] = xy(geometry.coordinates);
            return <circle key={value} cx={cx} cy={cy} r={current ? 2 : 1.3} fill={color} stroke="white" strokeWidth=".35" />;
          }
          const path = parts(geometry).map(ring => "M" + ring.map(p => xy(p).join(",")).join("L") +
            (geometry.type === "Polygon" ? "Z" : "")).join(" ");
          return <g key={value}>
            <path d={path} fill="none" stroke="white" strokeWidth={current ? 1.6 : 1} />
            <path d={path} fill={geometry.type === "Polygon" ? color : "none"} fillRule="evenodd"
              fillOpacity={current ? 0.4 : 0.2} stroke={color} strokeWidth={current ? 1 : 0.55} />
          </g>;
        })}
        {drawing && <polyline points={preview.map(p => xy(p).join(",")).join(" ")}
          stroke="#e87905" strokeWidth=".8" strokeDasharray="1 1" fill="none" />}
        {drawing && preview.map((p, i) => <circle key={i} cx={xy(p)[0]} cy={xy(p)[1]} r="1" fill="#e87905" />)}
      </svg>
      {drawing && <button type="button" aria-label={t("pickVertex")} className="absolute inset-0 z-20 cursor-crosshair"
        onClick={event => {
          if (!event.detail) { document.querySelector<HTMLTextAreaElement>("#geo-draw textarea")?.focus(); return; }
          const rect = event.currentTarget.getBoundingClientRect();
          const x = midX + ((event.clientX - rect.left) / rect.width - 0.5) * span / 0.8;
          const y = midY - ((event.clientY - rect.top) / rect.height - 0.5) * span / 0.8;
          if (Math.abs(x) <= 180 && Math.abs(y) <= 90 && preview.length < 500)
            setText([text.trim(), x.toFixed(8) + "," + y.toFixed(8)].filter(Boolean).join("\n"));
        }} />}
    </>;
  }
  return { layers, vertices, controls, render, spatial, restore, drawing, canRestore: !entries.length && !busy,
    notice: selected && <p role="status" className="break-words">{t("spatial")} · <bdi>{selected.title}</bdi>
      {selected.geometry.type !== "Polygon" && <> · {metres} {t("meters")}</>}
      <Button variant="outline" onClick={() => setActive("")}>{t("clearSpatial")}</Button></p> };
}
