import { useState, type FormEvent } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { useAuth } from "@/auth/use-auth";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { ApiRequestError } from "@/lib/api-client";
import { readWorkspace, saveWorkspace, type Edit, exportAssets, type Condition } from "@/api/geo";

const panel = "min-w-0 space-y-3 rounded-xl border border-[var(--color-border)] bg-[var(--color-card)] p-4";
const choice = "block min-h-9 w-full rounded-md border border-[var(--color-border)] bg-[var(--color-card)] px-2";
const layout = "grid items-end gap-3 sm:grid-cols-2 lg:grid-cols-3";
const field = (data: FormData, key: string) => String(data.get(key) ?? "").trim();

export function GeoPage() {
  const { user, permissionsHydrated } = useAuth();
  const { t } = useTranslation("geo");
  if (!permissionsHydrated || !user) return <p role="status">{t("loading")}</p>;
  if (!user.permissions.includes("Permissions.Geo.Workspace.View")) return <p role="alert">{t("denied")}</p>;
  return <Workspace key={JSON.stringify([user.tenant, user.id])} subject={[user.tenant ?? "", user.id]} permissions={user.permissions} />;
}

function Workspace({ subject, permissions }: { subject: string[]; permissions: string[] }) {
  const { t, i18n } = useTranslation("geo");
  const canManage = permissions.includes("Permissions.Geo.Workspace.Manage");
  const cache = useQueryClient();
  const queryKey = ["geo", ...subject];
  const query = useQuery({ queryKey, queryFn: readWorkspace, retry: false, refetchOnWindowFocus: false });
  const save = useMutation({
    mutationFn: saveWorkspace,
    onSuccess: result => cache.setQueryData(queryKey, result),
  });
  const [selection, select] = useState("");
  const [filter, setFilter] = useState<Condition | "all">("all");
  const download = useMutation({ mutationFn: exportAssets });
  const canInspect = permissions.includes("Permissions.Geo.Workspace.Inspect");
  const canExport = permissions.includes("Permissions.Geo.Workspace.Export");
  if (query.isError) return <div role="alert">{t("loadFailed")} <Button onClick={() => void query.refetch()}>{t("retry")}</Button></div>;
  if (!query.data) return <p role="status">{t("loading")}</p>;
  const { data, revision } = query.data;
  const blocked = save.isPending || query.isFetching;
  const submit = (build: (form: FormData) => Edit) => (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const form = event.currentTarget;
    save.mutate({ revision, edit: build(new FormData(form)) }, { onSuccess: () => form.reset() });
  };
  const feedback = save.isError ? (
    <div className={panel} role="alert">
      {save.error instanceof ApiRequestError && save.error.status === 409 ? t("conflict") : t("unsaved")}
      <Button variant="outline" onClick={() => { save.reset(); void query.refetch(); }}>{t("reload")}</Button>
    </div>
  ) : <p role="status">{save.isPending ? t("saving") : save.isSuccess ? t("saved") : ""}</p>;

  const latest = new Map(data.inspections.map(item => [item.assetId, item.condition]));
  const visible = data.assets.filter(asset => filter === "all" || (latest.get(asset.id) ?? "unknown") === filter);
  const selected = visible.find(asset => asset.id === selection) ?? visible[0];
  const history = data.inspections.filter(item => item.assetId === selected?.id).reverse();
  const xs = visible.map(a => a.longitude);
  const ys = visible.map(a => a.latitude);
  const west = Math.min(...xs);
  const east = Math.max(...xs);
  const north = Math.max(...ys);
  const south = Math.min(...ys);
  // A square equirectangular grid. Screen x increases eastward even in Arabic.
  const span = Math.max(east - west, north - south, 0.0001);
  const midX = (west + east) / 2;
  const midY = (north + south) / 2;

  return <main className="space-y-4 text-sm">
    <h1 className="text-2xl font-semibold">{t("heading")}</h1>
    {feedback}
    {canManage && <details className={panel} open={!data.assets.length}>
      <summary className="cursor-pointer font-semibold">{t("register")}</summary>
      <form className={layout} onSubmit={submit(f => ({
        route: "manage", code: field(f, "code"), label: field(f, "label"), category: field(f, "category"),
        longitude: Number(field(f, "longitude")), latitude: Number(field(f, "latitude")),
      }))}>
        <label>{t("code")}<Input name="code" required maxLength={40} dir="ltr" /></label>
        <label>{t("label")}<Input name="label" required maxLength={140} dir="auto" /></label>
        <label>{t("category")}<Input name="category" required maxLength={80} dir="auto" /></label>
        <label>{t("longitude")}<Input name="longitude" type="number" required min={-180} max={180} step="any" placeholder="58.4059" /></label>
        <label>{t("latitude")}<Input name="latitude" type="number" required min={-90} max={90} step="any" placeholder="23.5880" /></label>
        <Button disabled={blocked}>{t("register")}</Button>
      </form>
    </details>}
    <div className="flex flex-wrap gap-2">
      {(["all", "good", "repair", "unknown"] as const).map(key => <Button key={key}
        aria-pressed={filter === key} variant={filter === key ? "default" : "outline"} onClick={() => setFilter(key)}>
        {t(key)}
      </Button>)}
      {canExport && <Button disabled={download.isPending || !visible.length} onClick={() => download.mutate(filter)}>{t("export")}</Button>}
    </div>
    {download.isError && <p role="alert">{t("exportFailed")}</p>}
    {!selected ? <p>{data.assets.length ? t("noMatch") : t("empty")}</p> : <>
      <section className="grid gap-4 md:grid-cols-2">
        <div className={panel}>
          <h2 className="font-semibold">{t("grid")}</h2>
          <p>{t("orientation")}</p>
          <div dir="ltr" className="relative mx-auto aspect-square w-full max-w-md overflow-hidden rounded-lg border border-[var(--color-border)] bg-[var(--color-muted)]">
            <svg aria-hidden="true" className="absolute inset-0 size-full opacity-20" viewBox="0 0 100 100">
              {Array.from({ length: 9 }, (_, idx) => (idx + 1) * 10).map(pos => <path key={pos}
                d={`M${pos} 0V100 M0 ${pos}H100`} fill="none" stroke="currentColor" strokeWidth="0.2" />)}
            </svg>
            {visible.map((asset, index) => <button key={asset.id} type="button"
              title={asset.code} aria-label={asset.code + " · " + asset.label}
              aria-pressed={selected.id === asset.id}
              className="absolute grid size-7 place-items-center rounded-full border bg-[var(--color-card)] text-xs font-semibold focus-visible:z-20 focus-visible:outline-2 aria-pressed:z-10 aria-pressed:bg-[var(--color-primary)] aria-pressed:text-[var(--color-primary-foreground)]"
              style={{ left: (50 + 80 * (asset.longitude - midX) / span) + "%",
                top: (50 - 80 * (asset.latitude - midY) / span) + "%", transform: "translate(-50%, -50%)" }}
              onClick={() => select(asset.id)}>{index + 1}</button>)}
          </div>
          <p dir="ltr" className="text-center tabular-nums">{selected.longitude}, {selected.latitude}</p>
        </div>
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
        {canInspect && <form key={selected.id} className={layout} onSubmit={submit(f => ({
          route: "update", id: selected.id, condition: field(f, "condition"), note: field(f, "note"),
        }))}>
          <label>{t("condition")}<select name="condition" className={choice} required defaultValue="">
            <option value="" disabled>{t("choose")}</option>
            <option value="good">{t("good")}</option><option value="repair">{t("repair")}</option>
          </select></label>
          <label>{t("note")}<Input name="note" required maxLength={300} dir="auto" /></label>
          <Button disabled={blocked}>{t("record")}</Button>
        </form>}
        {!history.length && <p>{t("unknown")}</p>}
        {history.map((entry, index) => <p className="break-words" key={history.length - index}>
          {t(entry.condition)} · <bdi>{entry.note}</bdi> · <bdi>{entry.author}</bdi> · {new Date(entry.recorded).toLocaleString(i18n.language)}
        </p>)}
      </section>
    </>}
  </main>;
}
