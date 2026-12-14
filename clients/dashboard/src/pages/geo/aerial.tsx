import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";

export type AerialLayer = {
  west: number; south: number; east: number; north: number;
  source: string; license: string; image: string;
};

async function readImage(file: File) {
  if (file.size > 1048576 || !["image/jpeg", "image/png"].includes(file.type)) throw new Error();
  const header = new Uint8Array(await file.slice(0, 8).arrayBuffer());
  const magic = file.type === "image/png" ? [137, 80, 78, 71, 13, 10, 26, 10] : [255, 216, 255];
  if (!magic.every((n, index) => header[index] === n)) throw new Error();
  const bitmap = await createImageBitmap(file);
  try {
    if (bitmap.width > 4096 || bitmap.height > 4096) throw new Error();
    // Snapshot pixels only. No EXIF location, source filename or embedded resource survives.
    const canvas = document.createElement("canvas");
    const scale = Math.min(1, 2048 / Math.max(bitmap.width, bitmap.height));
    canvas.width = Math.max(1, Math.round(bitmap.width * scale));
    canvas.height = Math.max(1, Math.round(bitmap.height * scale));
    const ctx = canvas.getContext("2d");
    if (!ctx) throw new Error();
    ctx.fillStyle = "#fff";
    ctx.fillRect(0, 0, canvas.width, canvas.height);
    ctx.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
    for (const quality of [0.9, 0.75, 0.55]) {
      const image = canvas.toDataURL("image/jpeg", quality);
      if (image.startsWith("data:image/jpeg;base64,") && image.length <= 1398104) return image;
    }
    throw new Error();
  } finally { bitmap.close(); }
}

export function AerialControls({ onChange }: { onChange: (value?: AerialLayer) => void }) {
  const { t } = useTranslation("geo");
  const [layer, setLayer] = useState<AerialLayer>();
  const [hidden, setHidden] = useState(false);
  const [error, setError] = useState(false);
  const [busy, setBusy] = useState(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const fields = new FormData(form);
    const value = (name: string) => String(fields.get(name) ?? "").trim();
    const [west, south, east, north] = ["west", "south", "east", "north"].map(k => Number.parseFloat(value(k)));
    const source = value("source"), license = value("license"), file = fields.get("image");
    setError(false);
    setBusy(true);
    try {
      if (!(file instanceof File) || !source || !license || !fields.has("rights") ||
        !(-180 <= west && west < east && east <= 180 && -90 <= south && south < north && north <= 90))
        throw new Error();
      const next = { west, south, east, north, source, license, image: await readImage(file) };
      if (!form.isConnected) return;
      setLayer(next);
      setHidden(false);
      onChange(next);
      form.reset();
    } catch { setError(true); }
    finally { setBusy(false); }
  }

  return <div className="min-w-0 space-y-2 rounded-xl border border-[var(--color-border)] p-4">
    <details>
      <summary className="cursor-pointer font-semibold">{t("aerial")}</summary>
      <p className="my-2">{t("aerialHelp")}</p>
      <form id="geo-aerial" onSubmit={submit} className="grid min-w-0 items-end gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <label className="min-w-0 sm:col-span-2">{t("aerialFile")}
          <Input name="image" type="file" required accept="image/jpeg,image/png" />
        </label>
        {(["source", "license"] as const).map(k => <label key={k}>{t(k)}
          <Input name={k} required dir="auto" maxLength={220} />
        </label>)}
        {(["west", "south", "east", "north"] as const).map(k => {
          const max = k === "west" || k === "east" ? 180 : 90;
          return <label key={k}>{t(k)}
            <Input name={k} type="number" step="any" min={-max} max={max} required dir="ltr" />
          </label>;
        })}
        <label className="lg:col-span-3"><input type="checkbox" required name="rights" /> {t("rights")}</label>
        <Button type="submit" disabled={busy}>{busy ? t("loading") : t("aerialApply")}</Button>
      </form>
      {error && <p role="alert">{t("aerialError")}</p>}
    </details>
    {layer && <div className="flex flex-wrap items-center gap-2">
      <span className="break-words">{t("aerial")} · <bdi>{layer.source}</bdi> · <bdi>{layer.license}</bdi></span>
      <Button variant="outline" disabled={busy} onClick={() => {
        onChange(hidden ? layer : undefined);
        setHidden(!hidden);
      }}>{t(hidden ? "aerialShow" : "aerialHide")}</Button>
      <Button variant="outline" disabled={busy} onClick={() => {
        setLayer(undefined);
        onChange(undefined);
      }}>{t("aerialRemove")}</Button>
    </div>}
  </div>;
}
