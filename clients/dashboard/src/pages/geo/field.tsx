import { useEffect, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { ApiRequestError } from "@/lib/api-client";
import { tokenStore } from "@/auth/token-store";
import { fetchExport, readWorkspace, saveWorkspace, type Asset, type Edit, type ResponseData } from "@/api/geo";

type Point = Asset & { id: string };
type Visit = Extract<Edit, { route: "update" }>;
type Pack = {
  scope: string; created: number; expires: number; revision: number;
  assets: Point[]; pending: Visit[];
};
type Vault = { check: () => void; data: Pack; save: (next: Pack) => Promise<void> };
type Props = {
  subject: string[]; assets: Point[]; revision: number; filters: Parameters<typeof fetchExport>[0];
  refresh: (result: ResponseData) => void;
};

const slot = "GhaylGeo.dashboard.field.v1";
const modulePath = "/geo-field/vault.js";
const project = ({ id, code, label, category, longitude, latitude }: Point) =>
  ({ id, code, label, category, longitude, latitude });

export function FieldPack({ subject, assets, revision, filters, refresh }: Props) {
  const { t, i18n } = useTranslation("geo");
  const [busy, setBusy] = useState(false);
  const [status, setStatus] = useState("");
  const [exists, setExists] = useState(() => !!localStorage.getItem(slot));
  const [review, setReview] = useState<number>();
  useEffect(() => {
    function changed(event: StorageEvent) {
      if (event.key && event.key !== slot) return;
      setReview(undefined);
      setStatus("");
      setExists(!!localStorage.getItem(slot));
    }
    window.addEventListener("storage", changed);
    return () => window.removeEventListener("storage", changed);
  }, []);
  const scope = JSON.stringify([...subject, filters.unit]);
  const points = assets.map(project);
  const size = new Blob([JSON.stringify(points)]).size;

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const pass = String(new FormData(form).get("pass"));
    const session = tokenStore.getAccessToken();
    const checkSession = () => {
      if (!session || session !== tokenStore.getAccessToken()) throw new Error();
    };
    setBusy(true);
    setStatus("");
    try {
      const { openVault }: { openVault: (key: string, pack?: Pack) => Promise<Vault> } =
        await import(/* @vite-ignore */ modulePath);
      if (!exists) {
        const exported = await (await fetchExport(filters)).text();
        const ids = new Set(JSON.parse(exported).features.map((f: Point) => f.id));
        if (!points.length || points.length > 250 || ids.size !== points.length || points.some(p => !ids.has(p.id)))
          throw new Error();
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
        await openVault(pass, { scope, created, expires: created + 86400000, revision, assets: points, pending: [] });
        setStatus(t("ready"));
        setExists(true);
        form.reset();
        return;
      }

      const vault = await openVault(pass);
      const pack = vault.data;
      if (pack.scope !== scope || pack.pending.length > 100) throw new Error();
      const current = await readWorkspace(filters.unit);
      checkSession();
      vault.check();
      refresh(current);
      // A retry after a lost response may already be committed. The server verifies its full payload.
      const changed = pack.pending.some(edit => {
        const original = pack.assets.find(a => a.id === edit.id);
        const live = current.data.assets.find(a => a.id === edit.id);
        return !live || !original || live.longitude !== original.longitude || live.latitude !== original.latitude;
      });
      if (changed || (current.revision !== pack.revision && review !== current.revision && pack.pending.length)) {
        setReview(changed ? undefined : current.revision);
        setStatus(changed ? t("moved") : t("review"));
        return;
      }
      setReview(undefined);
      let version = current.revision;
      while (pack.pending.length) {
        checkSession();
        vault.check();
        const edit = pack.pending[0];
        if (edit.route !== "update" || !edit.requestId || edit.attachment) throw new Error();
        const result = await saveWorkspace({ unit: filters.unit, revision: version, edit });
        checkSession();
        refresh(result);
        version = result.revision;
        pack.revision = version;
        pack.pending.shift();
        await vault.save(pack);
      }
      setStatus(t("synced"));
      form.reset();
    } catch (error) {
      if (session === tokenStore.getAccessToken() && error instanceof ApiRequestError && [401, 403].includes(error.status)) {
        localStorage.removeItem(slot);
        setExists(false);
      }
      setExists(!!localStorage.getItem(slot));
      setStatus(t("syncFailed"));
    } finally { setBusy(false); }
  }

  return <details className="space-y-2 rounded-xl border border-[var(--color-border)] p-4">
    <summary className="cursor-pointer font-semibold">{t("field")}</summary>
    <p>{t("retention")}</p>
    {!exists && <p>{t("assets")} · {points.length}/250 · {size.toLocaleString(i18n.language)} {t("bytes")}</p>}
    <form onSubmit={submit} className="flex flex-wrap items-end gap-2">
      <label>{t("pass")}<Input type="password" required minLength={12} name="pass" autoComplete="off" /></label>
      <Button disabled={busy || (!exists && (!points.length || points.length > 250))}>
        {exists ? review === undefined ? t("sync") : t("confirmSync") : t("prepare")}
      </Button>
    </form>
    <p role="status">{busy ? t("loading") : status}</p>
    {exists && <div className="flex flex-wrap items-center gap-4">
      <a className="underline" href="/geo-field/index.html">{t("openField")}</a>
      <Button variant="outline" disabled={busy} onClick={() => {
        if (!window.confirm(t("eraseConfirm"))) return;
        localStorage.removeItem(slot);
        setReview(undefined);
        setStatus("");
        setExists(false);
      }}>{t("erase")}</Button>
    </div>}
  </details>;
}
