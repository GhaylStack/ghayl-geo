import { useVectorLayers } from "./layers";
import { matches } from "./geometry";
import { parsePoints, checkPoints } from "./point-import";
import { AerialControls, type AerialLayer } from "./aerial";
import { FieldPack } from "./field";
import { useMemo, useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { useAuth } from "@/auth/use-auth";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { ApiRequestError } from "@/lib/api-client";
import { useFileUpload } from "@/hooks/use-file-upload";
import { downloadEvidence, readUnits, readWorkspace, saveWorkspace, type Edit, exportAssets, type Condition } from "@/api/geo";

const panel = "min-w-0 space-y-3 rounded-xl border border-[var(--color-border)] bg-[var(--color-card)] p-4";
const choice = "block min-h-9 w-full rounded-md border border-[var(--color-border)] bg-[var(--color-card)] px-2";
const layout = "grid items-end gap-3 sm:grid-cols-2 lg:grid-cols-3";
const field = (data: FormData, key: string) => String(data.get(key) ?? "").trim();

export function GeoPage() {
  const { user, permissionsHydrated } = useAuth();
  const { t } = useTranslation("geo");
  if (!permissionsHydrated || !user) return <p role="status">{t("loading")}</p>;
  if (!user.permissions.includes("Permissions.Geo.Workspace.View")) return <p role="alert">{t("denied")}</p>;
  return <Registers key={JSON.stringify([user.tenant, user.id])} subject={[user.tenant ?? "", user.id]} permissions={user.permissions} />;
}

type Access = { subject: string[]; permissions: string[] };

function Registers(props: Access) {
  const { t, i18n } = useTranslation("geo");
  const [unit, setUnit] = useState("");
  const units = useQuery({ queryKey: ["geo-units", ...props.subject], queryFn: readUnits, retry: false });
  return <div className="space-y-4">
    <label className="block max-w-sm">{t("unit")}
      <select className={choice} value={unit} onChange={event => setUnit(event.target.value)}>
        <option value="">{t("shared")}</option>
        {units.data?.map(item => <option key={item.id} value={item.id}>
          {i18n.dir() === "rtl" && item.arabicName || item.name}
        </option>)}
      </select>
    </label>
    {units.isError && <p role="alert">{t("loadFailed")}</p>}
    <Workspace {...props} unit={unit} key={unit} />
  </div>;
}

function Workspace({ subject, permissions, unit }: Access & { unit: string }) {
  const { t, i18n } = useTranslation("geo");
  const canManage = permissions.includes("Permissions.Geo.Workspace.Manage");
  const cache = useQueryClient();
  const queryKey = ["geo", ...subject, unit];
  const query = useQuery({ queryKey, queryFn: () => readWorkspace(unit), gcTime: 0, retry: false, refetchOnWindowFocus: false });
  const save = useMutation({
    mutationFn: saveWorkspace, networkMode: "always",
    onSuccess: result => cache.setQueryData(queryKey, result),
  });
  const [category, setCategory] = useState("");
  const [q, setQuery] = useState("");
  const [locating, setLocating] = useState(false);
  const vectors = useVectorLayers();
  const [aerial, setAerial] = useState<AerialLayer>();
  const [location, setLocation] = useState("");
  const [fileError, setFileError] = useState(false);
  const [reading, setReading] = useState(false);
  const [selection, select] = useState("");
  const [filter, setFilter] = useState<Condition | "all">("all");
  const download = useMutation({ mutationFn: exportAssets });
  const canInspect = permissions.includes("Permissions.Geo.Workspace.Inspect");
  const canExport = permissions.includes("Permissions.Geo.Workspace.Export");
  const latest = new Map(query.data?.data.inspections.map(item => [item.assetId, item.condition]));
  const term = q.trim().toUpperCase();
  const visible = (query.data?.data.assets ?? []).filter(asset =>
    (!vectors.spatial || matches(vectors.spatial, [asset.longitude, asset.latitude])) &&
    (!category || asset.category === category) &&
    (asset.code.toUpperCase().includes(term) || asset.label.toUpperCase().includes(term)) &&
    (filter === "all" || (latest.get(asset.id) ?? "unknown") === filter));
  const selected = visible.find(asset => asset.id === selection) ?? visible[0];
  const photo = useFileUpload({ ownerType: "GeoAsset", ownerId: selected?.id, category: "Image",
    allowedExtensions: [".jpg", ".jpeg", ".png"], maxBytes: 5_242_880 });
  const [batch, setBatch] = useState<ReturnType<typeof parsePoints>>();
  const assets = query.data?.data.assets;
  const preview = useMemo(() => batch && assets && checkPoints(batch.features, assets), [batch, assets]);
  const [retry, setRetry] = useState<{ edit: Edit; revision: number }>();
  if (query.isError) return <div role="alert">{t("loadFailed")} <Button onClick={() => void query.refetch()}>{t("retry")}</Button></div>;
  if (!query.data) return <p role="status">{t("loading")}</p>;
  const { data, revision } = query.data;
  const blocked = reading || save.isPending || query.isFetching;
  const submit = (build: (form: FormData) => Edit) => (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = event.currentTarget;
    const values = new FormData(form);
    const edit = build(values);
    setFileError(false);
    const send = () => {
      setRetry(edit.route === "update" ? { edit, revision } : undefined);
      save.mutate({ unit, revision, edit }, { onSuccess: () => { setRetry(undefined); form.reset(); } });
    };
    const file = values.get("file");
    if (!(file instanceof File) || !file.name) return send();
    if (edit.route === "update") {
      setReading(true);
      void photo.upload(new File([file], file.type === "image/png" ? "evidence.png" : "evidence.jpg", { type: file.type })).then(asset => {
        edit.attachment = asset.id;
        send();
      }).catch(() => setFileError(true)).finally(() => setReading(false));
    }
  };
  async function previewFile(file?: File) {
    setBatch(undefined);
    setFileError(false);
    if (!file) return;
    setReading(true);
    try {
      if (file.size > 2_000_000) throw new Error();
      setBatch(parsePoints(await file.arrayBuffer()));
    } catch { setFileError(true); }
    finally { setReading(false); }
  }
  const feedback = save.isError ? (
    <div className={panel} role="alert">
      {save.error instanceof ApiRequestError && save.error.status === 409 ? t("conflict") : t("unsaved")}
      {save.error instanceof ApiRequestError && typeof save.error.problem?.invalidRow === "number" &&
        save.error.problem.invalidRow > 0 && <p>{t("row")} {save.error.problem.invalidRow}</p>}
      {retry && <Button disabled={blocked} onClick={() => save.mutate({ unit, ...retry },
        { onSuccess: () => setRetry(undefined) })}>{t("retry")}</Button>}
      <Button variant="outline" onClick={() => { setRetry(undefined); save.reset(); void query.refetch(); }}>{t("reload")}</Button>
    </div>
  ) : <p role="status">{save.isPending ? t("saving") : save.isSuccess ? t("saved") : ""}</p>;

  const history = data.inspections.filter(item => item.assetId === selected?.id).reverse();
  const xs = visible.map(a => a.longitude);
  const ys = visible.map(a => a.latitude);
  if (aerial) {
    xs.push(aerial.west, aerial.east);
    ys.push(aerial.south, aerial.north);
  }
  for (const [x, y] of vectors.vertices) {
    xs.push(x);
    ys.push(y);
  }
  const west = Math.min(...xs);
  const east = Math.max(...xs);
  const north = Math.max(...ys);
  const south = Math.min(...ys);
  // A square equirectangular grid. Screen x increases eastward even in Arabic.
  const span = Math.max(east - west, north - south, 0.0001);
  const midX = (west + east) / 2;
  const midY = (north + south) / 2;

  const map = (
    <div className={panel}>
      <h2 className="font-semibold">{t("grid")}</h2>
      <p>{t(aerial ? "aerialOrientation" : "orientation")}</p>
      {vectors.drawing && <p role="status">{t("pickVertex")}</p>}
      <div dir="ltr" className="relative mx-auto aspect-square w-full max-w-md overflow-hidden rounded-lg border border-[var(--color-border)] bg-[var(--color-muted)]">
        {aerial && <img src={aerial.image} alt={t("aerial")} draggable={false}
          className="absolute max-w-none" style={{
            left: (50 + 80 * (aerial.west - midX) / span) + "%",
            top: (50 - 80 * (aerial.north - midY) / span) + "%",
            width: 80 * (aerial.east - aerial.west) / span + "%",
            height: 80 * (aerial.north - aerial.south) / span + "%",
          }} />}
        <svg aria-hidden="true" className="absolute inset-0 size-full opacity-20" viewBox="0 0 100 100">
          {Array.from({ length: 9 }, (_, idx) => (idx + 1) * 10).map(pos => <path key={pos}
            d={`M${pos} 0V100 M0 ${pos}H100`} fill="none" stroke="currentColor" strokeWidth="0.2" />)}
        </svg>
        {vectors.render(midX, midY, span)}
        {visible.map((asset, index) => <button key={asset.id} type="button"
          title={asset.code} aria-label={`${index + 1} · ${asset.code} · ${asset.label}`}
          aria-pressed={selected?.id === asset.id}
          className="absolute grid size-7 place-items-center rounded-full border border-[var(--color-foreground)] bg-[var(--color-card)] text-xs font-semibold text-[var(--color-card-foreground)] focus-visible:z-20 focus-visible:ring-2 focus-visible:ring-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-black aria-pressed:z-10 aria-pressed:bg-[var(--brand-700)] aria-pressed:text-[var(--color-primary-foreground)]"
          style={{ left: (50 + 80 * (asset.longitude - midX) / span) + "%",
            top: (50 - 80 * (asset.latitude - midY) / span) + "%", transform: "translate(-50%, -50%)" }}
          onClick={() => select(asset.id)}>{index + 1}</button>)}
      </div>
      {selected && <p dir="ltr" className="text-center tabular-nums">{selected.longitude}, {selected.latitude}</p>}
      {aerial && <p className="break-words">{t("source")} · <bdi>{aerial.source}</bdi> · <bdi>{aerial.license}</bdi></p>}
    </div>
  );

  return <main className="space-y-4 text-sm">
    <h1 className="text-2xl font-semibold">{t("heading")}</h1>
    {feedback}
    {fileError && <p role="alert">{t("fileError")}</p>}
    {canManage && <details className={panel} open={!data.assets.length}>
      <summary className="cursor-pointer font-semibold">{t("register")}</summary>
      <form className={layout} onSubmit={submit(f => ({
        route: "manage", code: field(f, "code"), label: field(f, "label"), category: field(f, "category"),
        longitude: Number(field(f, "longitude")), latitude: Number(field(f, "latitude")),
      }))}>
        <label>{t("code")}<Input name="code" required maxLength={40} dir="ltr" /></label>
        <label>{t("label")}<Input name="label" required maxLength={140} dir="auto" /></label>
        <label>{t("category")}<Input name="category" required maxLength={80} dir="auto" /></label>
        <label>{t("longitude")}<Input name="longitude" type="number" dir="ltr" required min={-180} max={180} step="any" placeholder="58.4059" /></label>
        <label>{t("latitude")}<Input name="latitude" type="number" dir="ltr" required min={-90} max={90} step="any" placeholder="23.5880" /></label>
        <Button disabled={blocked}>{t("register")}</Button>
      </form>
      <label className="block">{t("importHelp")}<Input type="file" accept=".geojson,.json" disabled={blocked}
        onChange={event => {
          void previewFile(event.target.files?.[0]);
          event.target.value = "";
        }} /></label>
      {batch && preview && (preview.issues.length || preview.available < 0 ? (
        <div role="alert" className="space-y-2 rounded-lg border border-[var(--color-destructive)] p-3">
          <strong>{t("importCheck")}</strong>
          {preview.available < 0 && <p>{t("importCapacity")} · {preview.remaining}</p>}
          <ul className="list-disc space-y-1 ps-5">
            {preview.issues.slice(0, 10).map(issue => <li key={issue.row}>
              {t("row")} {issue.row} · {issue.key === "importProperty" && <>{t(issue.field)} · </>}
              {t(issue.key)}
              {issue.key === "importProperty" && <> · {issue.limit}</>}
              {issue.key === "importRepeated" && <> {issue.first}</>}
            </li>)}
          </ul>
          {preview.issues.length > 10 && <p>{t("importMore")} · {preview.issues.length - 10}</p>}
        </div>
      ) : <>
        <p role="status">{t("importCount")} · {preview.rows.length} · {t("importRemaining")} · {preview.available}</p>
        <div className="max-h-48 overflow-auto"><table className="w-full text-start">
          <thead><tr><th>#</th><th>{t("code")}</th><th>{t("longitude")}</th><th>{t("latitude")}</th></tr></thead>
          <tbody>{preview.rows.map((row, i) => <tr key={i}><td>{i+1}</td>
            {row.map((v, j) => <td dir="ltr" key={j}>{v}</td>)}</tr>)}</tbody>
        </table></div>
        <Button disabled={blocked} onClick={() => save.mutate({ unit, revision, edit: { route: "import", collection: batch.collection } },
          { onSuccess: () => setBatch(undefined) })}>{t("import")} · {preview.rows.length}</Button>
      </>)}
    </details>}
    <div className={layout}>
      <label>{t("search")}<Input dir="auto" type="search" maxLength={140} value={q} onChange={e => setQuery(e.target.value)} /></label>
      <label>{t("layer")}<select className={choice} value={category} onChange={e => setCategory(e.target.value)}>
        <option value="">{t("all")}</option>
        {Array.from(new Set(data.assets.map(item => item.category))).sort().map(name => <option key={name}>{name}</option>)}
      </select></label>
      <Button variant="outline" disabled={locating} onClick={() => {
        if (!navigator.geolocation) return setLocation(t("gpsError"));
        setLocating(true);
        setLocation(t("loading"));
        const unavailable = () => {
          setLocating(false);
          setLocation(t("gpsError"));
        };
        navigator.geolocation.getCurrentPosition(({ coords, timestamp }) => {
          setLocating(false);
          const age = Date.now() - timestamp;
          if (!Number.isFinite(age) || age < 0 || age > 60000) return setLocation(t("gpsStale"));
          setLocation([coords.longitude.toFixed(6), coords.latitude.toFixed(6), "±" + Math.ceil(coords.accuracy) + " m",
            new Date(timestamp).toLocaleString(i18n.language)].join(" · "));
        }, unavailable, { timeout: 10000, maximumAge: 0 });
      }}>{t("gps")}</Button>
    </div>
    <p role="status"><bdi>{location}</bdi></p>
    <div className="flex flex-wrap gap-2">
      {(["all", "good", "repair", "unknown"] as const).map(key => <Button key={key}
        aria-pressed={filter === key} variant={filter === key ? "default" : "outline"} onClick={() => setFilter(key)}>
        {t(key)}
      </Button>)}
      {canExport && <Button disabled={download.isPending || !visible.length} onClick={() => download.mutate({ unit, condition: filter, category, q, spatial: vectors.spatial })}>{t("export")}</Button>}
    </div>
    <AerialControls onChange={setAerial} />
    {vectors.controls}
    {vectors.notice}
    {canInspect && canExport && <FieldPack aerial={aerial} subject={subject} assets={visible}
      layers={vectors.layers} restoreLayers={vectors.canRestore ? vectors.restore : undefined} revision={revision}
      filters={{ unit, category, q, condition: filter, spatial: vectors.spatial }} refresh={result => cache.setQueryData(queryKey, result)} />}
    {download.isError && <p role="alert">{t("exportFailed")}</p>}
    {!selected && (aerial || vectors.vertices.length > 0) && map}
    {!selected ? <p>{data.assets.length ? t("noMatch") : t("empty")}</p> : <>
      <section className="grid gap-4 md:grid-cols-2">
        {map}
        <div className={panel}>
          <h2 className="font-semibold">{t("assets")} · {visible.length}</h2>
          <div className="max-h-96 space-y-2 overflow-auto">
            {visible.map((asset, index) => <button key={asset.id} type="button" onClick={() => select(asset.id)}
              aria-pressed={selected.id === asset.id}
              className="block w-full break-words rounded-lg border border-[var(--color-border)] p-3 text-start aria-pressed:border-[var(--color-primary)] aria-pressed:bg-[var(--color-muted)]">
              <bdi>{index + 1} · {asset.code}</bdi> — <bdi>{asset.label}</bdi>
              <span className="block"><bdi>{asset.category}</bdi> · {t(latest.get(asset.id) ?? "unknown")}</span>
            </button>)}
          </div>
        </div>
      </section>
      <section className={panel}>
        <h2 className="font-semibold">{t("history")} · <bdi>{selected.code} — {selected.label}</bdi></h2>
        {canManage && <details key={selected.id + revision}>
          <summary className="cursor-pointer font-semibold">{t("move")}</summary>
          <form className={layout} onSubmit={submit(f => ({
            route: "relocate", id: selected.id, reason: field(f, "reason"),
            longitude: Number(field(f, "longitude")), latitude: Number(field(f, "latitude")),
          }))}>
            <label>{t("longitude")}<Input dir="ltr" type="number" name="longitude" required step="any" min={-180} max={180} defaultValue={selected.longitude} /></label>
            <label>{t("latitude")}<Input dir="ltr" type="number" name="latitude" required step="any" min={-90} max={90} defaultValue={selected.latitude} /></label>
            <label>{t("reason")}<Input dir="auto" required name="reason" maxLength={300} /></label>
            <label><input type="checkbox" required /> {t("confirmMove")}</label>
            <Button disabled={blocked}>{t("move")}</Button>
          </form>
        </details>}
        {data.changes?.filter(change => change.assetId === selected.id).reverse().map((change, index) =>
          <p className="break-words" key={index}>
            <bdi dir="ltr">{change.previousLongitude}, {change.previousLatitude} → {change.longitude}, {change.latitude}</bdi>
            {" · "}<bdi>{change.reason}</bdi> · <bdi>{change.author}</bdi> · {new Date(change.recorded).toLocaleString(i18n.language)}
          </p>)}
        {canInspect && <form key={selected.id} className={layout} onSubmit={submit(f => ({
          route: "update", requestId: crypto.randomUUID(), id: selected.id, condition: field(f, "condition"), note: field(f, "note"),
        }))}>
          <label>{t("condition")}<select name="condition" className={choice} required defaultValue="">
            <option value="" disabled>{t("choose")}</option>
            <option value="good">{t("good")}</option><option value="repair">{t("repair")}</option>
          </select></label>
          <label>{t("note")}<Input name="note" required maxLength={300} dir="auto" /></label>
          {permissions.includes("Permissions.Files.Upload") && <label>{t("attach")}
            <Input name="file" type="file" accept="image/jpeg,image/png" /></label>}
          <Button disabled={blocked}>{t("record")}</Button>
        </form>}
        {!history.length && <p>{t("unknown")}</p>}
        {history.map((entry, index) => <p className="break-words" key={history.length - index}>
          {t(entry.condition)} · <bdi>{entry.note}</bdi> · <bdi>{entry.author}</bdi> · {new Date(entry.recorded).toLocaleString(i18n.language)}
          {entry.attachment && <Button variant="outline" onClick={() => {
            void downloadEvidence(entry.attachment!).catch(() => setFileError(true));
          }}>{t("download")}</Button>}
        </p>)}
      </section>
    </>}
  </main>;
}
