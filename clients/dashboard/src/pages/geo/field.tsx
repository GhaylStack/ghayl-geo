import { UnsupportedShape, type Layer } from "./geometry";
import type { AerialLayer } from "./aerial";
import { useEffect, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { ApiRequestError } from "@/lib/api-client";
import { decodeJwt } from "@/auth/jwt";
import { tokenStore } from "@/auth/token-store";
import { fetchExport, readFieldAccess, readWorkspace, saveWorkspace, type Asset, type Edit, type ResponseData } from "@/api/geo";

type Point = Asset & { id: string };
type Visit = Extract<Edit, { route: "update" }>;
type Pack = {
  scope: string; created: number; expires: number; revision: number;
  assets: Point[]; pending: Visit[]; aerial?: AerialLayer; layers?: Layer[];
};
type Conflict = { edit: Visit; original: Point; live?: Point };
type Feature = { id: string; geometry: { type: string; coordinates: number[] }; properties: Asset };
type Vault = { erase: () => Promise<void>; check: () => void; data: Pack; save: (next: Pack) => Promise<void> };
type Props = {
  layers: Layer[]; restoreLayers?: (saved: Layer[]) => void;
  aerial?: AerialLayer; subject: string[]; assets: Point[]; revision: number; filters: Parameters<typeof fetchExport>[0];
  refresh: (result: ResponseData) => void;
};

const slot = "GhaylGeo.dashboard.field.v1";
// Use the same static URL as the field page. A relative dynamic import makes
// Vite request the public file as a transformed module during development.
const modulePath = new URL("/geo-field/vault.js", window.location.origin).href;
const project = ({ id, code, label, category, longitude, latitude }: Point) =>
  ({ id, code, label, category, longitude, latitude });

export function FieldPack({ aerial, layers, restoreLayers, subject, assets, revision, filters, refresh }: Props) {
  const { t, i18n } = useTranslation("geo");
  const [busy, setBusy] = useState(false);
  const [status, setStatus] = useState("");
  const [exists, setExists] = useState(() => !!localStorage.getItem(slot));
  const [conflicts, setConflicts] = useState<Conflict[]>([]);
  const [review, setReview] = useState<number>();
  useEffect(() => {
    function changed(event: StorageEvent) {
      if (event.key && event.key !== slot) return;
      setReview(undefined);
      setConflicts([]);
      setStatus("");
      setExists(!!localStorage.getItem(slot));
    }
    window.addEventListener("storage", changed);
    return () => window.removeEventListener("storage", changed);
  }, []);
  const scope = JSON.stringify([...subject, filters.unit]);
  const points = assets.map(project);
  const [include, setInclude] = useState(false);
  const savedLayers = include && layers.length ? layers : undefined;
  const size = new Blob([JSON.stringify({ assets: points, aerial, layers: savedLayers })]).size;

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    // Capture choices before disabled controls disappear from the form submission.
    const submission = new FormData(form);
    const restoring = (event.nativeEvent as SubmitEvent).submitter?.getAttribute("name") === "restore";
    const pass = String(submission.get("pass"));
    const approved = new Set(submission.getAll("approve"));
    const session = tokenStore.getAccessToken();
    let opened: Vault | undefined;
    const checkSession = () => {
      const claims = decodeJwt(session);
      if (!claims?.sub || claims.act_sub || claims.sub !== subject[1] || claims.tenant !== subject[0] ||
          tokenStore.getTenant() !== subject[0]) throw new Error();
      if (!session || session !== tokenStore.getAccessToken()) throw new Error();
    };
    setBusy(true);
    setStatus("");
    try {
      const { openVault }: { openVault: (key: string, pack?: Pack) => Promise<Vault> } =
        await import(/* @vite-ignore */ modulePath);
      checkSession();
      if (exists) {
        const candidate = await openVault(pass);
        if (candidate.data.scope !== scope || candidate.data.pending.length > 100) throw new Error();
        opened = candidate;
      }
      const access = await readFieldAccess(filters.unit);
      checkSession();
      if (JSON.stringify([access.tenant, access.actor, access.unit]) !== scope) throw new Error();
      if (restoring) {
        if (!opened || !restoreLayers) throw new Error();
        opened.check();
        if (!opened.data.layers?.length) {
          setStatus(t("noStoredLayers"));
          return;
        }
        restoreLayers(opened.data.layers);
        form.reset();
        setStatus(t("layersRestored"));
        return;
      }
      if (!opened) {
        const exported = await (await fetchExport(filters)).text();
        const features: Feature[] = JSON.parse(exported).features;
        const byId = new Map(features.map(f => [f.id, f]));
        if (!points.length || points.length > 250 || features.length !== points.length || points.some(point => {
          const f = byId.get(point.id);
          return !f || f.geometry.type !== "Point" || f.geometry.coordinates.length !== 2 ||
            f.geometry.coordinates[0] !== point.longitude || f.geometry.coordinates[1] !== point.latitude ||
            f.properties.code !== point.code || f.properties.category !== point.category || f.properties.label !== point.label;
        })) {
          checkSession();
          const fresh = await readWorkspace(filters.unit);
          checkSession();
          refresh(fresh);
          setStatus(t("areaChanged"));
          return;
        }
        const registration = await navigator.serviceWorker.register("/geo-field/sw.js");
        const worker = registration.installing ?? registration.waiting ?? registration.active;
        if (!worker) throw new Error();
        if (worker.state !== "activated") await new Promise<void>((resolve, reject) => {
          worker.addEventListener("statechange", () => {
            if (worker.state === "activated") resolve();
            if (worker.state === "redundant") reject(new Error());
          });
        });
        checkSession();
        const created = new Date().getTime();
        await openVault(pass, { scope, created, expires: created + 86400000, revision, assets: points, pending: [], aerial, layers: savedLayers });
        setStatus(t("ready"));
        setExists(true);
        form.reset();
        return;
      }

      const vault = opened;
      const pack = vault.data;
      vault.check();
      const current = await readWorkspace(filters.unit);
      checkSession();
      vault.check();
      refresh(current);
      // Reconcile an acknowledged visit even if its point subsequently moved.
      const uncommitted = pack.pending.filter(edit => !current.data.inspections.some(item =>
        item.requestId === edit.requestId && item.assetId === edit.id && item.author === subject[1] &&
        item.note === edit.note && item.condition === edit.condition && !item.attachment && !edit.attachment));
      if (uncommitted.length !== pack.pending.length) {
        pack.pending = uncommitted;
        await vault.save(pack);
      }
      const pendingReview = pack.pending.flatMap(edit => {
        const original = pack.assets.find(a => a.id === edit.id);
        const live = current.data.assets.find(a => a.id === edit.id);
        if (!original) throw new Error();
        if (live && live.longitude === original.longitude && live.latitude === original.latitude) return [];
        return [{ edit, original, live }];
      });
      if (current.revision !== review && pack.pending.length &&
          (current.revision !== pack.revision || pendingReview.length)) {
        setReview(current.revision);
        setConflicts(pendingReview);
        setStatus(pendingReview.length ? t("moved") : t("review"));
        return;
      }
      setReview(undefined);
      setConflicts([]);
      let version = current.revision;
      for (const edit of [...pack.pending]) {
        checkSession();
        vault.check();
        if (edit.route !== "update" || !edit.requestId || edit.attachment) throw new Error();
        const conflict = pendingReview.find(item => item.edit === edit);
        if (conflict && (!conflict.live || !approved.has(edit.requestId))) continue;
        const result = await saveWorkspace({ unit: filters.unit, revision: version, edit });
        checkSession();
        vault.check();
        refresh(result);
        // Idempotent replay can return newer, unrelated changes. Review before sending another visit.
        pack.pending.splice(pack.pending.indexOf(edit), 1);
        if (result.revision !== version + 1 && pack.pending.length) {
          await vault.save(pack);
          setStatus(t("review"));
          return;
        }
        version = result.revision;
        pack.revision = version;
        await vault.save(pack);
      }
      if (pack.pending.length) {
        setStatus(t("moved"));
        setReview(version);
        setConflicts(pendingReview.filter(item => pack.pending.includes(item.edit)));
        return;
      }
      setStatus(t("synced"));
      form.reset();
    } catch (error) {
      if (opened && error instanceof ApiRequestError && error.status === 403) {
        await opened.erase().catch(() => undefined);
      }
      setReview(undefined);
      setConflicts([]);
      setExists(!!localStorage.getItem(slot));
      setStatus(error instanceof UnsupportedShape ? t(error.message) : t("syncFailed"));
    } finally { setBusy(false); }
  }

  return <details className="space-y-2 rounded-xl border border-[var(--color-border)] p-4">
    <summary className="cursor-pointer font-semibold">{t("field")}</summary>
    <p>{t("retention")}</p>
    {aerial && <p>{t(exists ? "aerialExisting" : "aerialOffline")}</p>}
    {!exists && layers.length > 0 && <label className="block">
      <input type="checkbox" name="include-layers" checked={include} disabled={busy}
        onChange={event => setInclude(event.target.checked)} /> {t("includeLayers")} · {layers.length}
    </label>}
    {!exists && <p>{t("assets")} · {points.length}/250 · {size.toLocaleString(i18n.language)} {t("bytes")}</p>}
    <form onSubmit={submit} className="flex flex-wrap items-end gap-2">
      {conflicts.map(({ edit, original, live }) => <label className="w-full break-words" key={review + ":" + edit.requestId}>
        <bdi>{original.code}</bdi> · <bdi>{edit.note}</bdi> · <bdi dir="ltr">{original.longitude}, {original.latitude}</bdi>
        {live && <> → <bdi dir="ltr">{live.longitude}, {live.latitude}</bdi>
          <input className="mx-2" type="checkbox" name="approve" value={edit.requestId} disabled={busy} />
          {t("approveMove")}</>}
      </label>)}
      <label>{t("pass")}<Input type="password" required minLength={12} name="pass" autoComplete="off" /></label>
      <Button disabled={busy || (!exists && (!points.length || points.length > 250))}>
        {exists ? review === undefined ? t("sync") : t("confirmSync") : t("prepare")}
      </Button>
      {exists && restoreLayers && <Button type="submit" name="restore" disabled={busy} variant="outline">
        {t("restoreLayers")}
      </Button>}
    </form>
    <p role="status">{busy ? t("loading") : status}</p>
    {exists && <div className="flex flex-wrap items-center gap-4">
      <a className="underline" href="/geo-field/index.html">{t("openField")}</a>
      <Button variant="outline" disabled={busy} onClick={() => {
        const previous = localStorage.getItem(slot);
        if (!window.confirm(t("eraseConfirm"))) return;
        if (previous !== localStorage.getItem(slot)) return;
        localStorage.removeItem(slot);
        setConflicts([]);
        setReview(undefined);
        setStatus("");
        setExists(false);
      }}>{t("erase")}</Button>
    </div>}
  </details>;
}
