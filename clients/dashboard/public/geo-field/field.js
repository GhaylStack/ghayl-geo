import { openVault } from "./vault.js";
const ar = localStorage.getItem("GhaylGeo.dashboard.lng")?.startsWith("ar");
const t = (en, arabic) => ar ? arabic : en;
document.documentElement.lang = t("en","ar");
document.documentElement.dir = t("ltr","rtl");
const el = id => document.getElementById(id);
const captions = {
  prompt: ["Area passphrase","عبارة مرور المنطقة"], open: ["Unlock","فتح"],
  point: ["Asset","الأصل"], condition: ["Condition","الحالة"], note: ["Finding","الملاحظة"],
  repair: ["Needs repair","يحتاج إلى إصلاح"], good: ["Good","بحالة جيدة"],
  queue: ["Queue on device","حفظ في طابور الجهاز"], lock: ["Lock","قفل"],
  sync: ["Return online to sync in Geo","عد إلى غيل جيو للمزامنة عند الاتصال"]
};
for (const [id, words] of Object.entries(captions)) el(id).textContent = t(...words);
const fail = () => el("status").textContent = t("Unavailable or expired. Check your passphrase and storage.",
  "تعذر الفتح أو انتهت الصلاحية. تحقق من عبارة المرور والتخزين.");
const lock = () => {
  el("area").hidden = true;
  location.reload();
};
async function verify(vault) {
  vault.check();
  if (!navigator.onLine) return;
  const [tenant, actor, unit] = JSON.parse(vault.data.scope);
  const response = await fetch("/api/v1/geo/field-access" + (unit ? "?unit=" + encodeURIComponent(unit) : ""), {
    cache: "no-store", redirect: "error", signal: AbortSignal.timeout(10000),
    headers: { tenant, Authorization: "Bearer " + localStorage.getItem("GhaylGeo.dashboard.accessToken") }
  });
  if (response.status === 403) await vault.erase();
  if (!response.ok) throw new Error();
  const current = await response.json();
  vault.check();
  if (tenant !== current.tenant || actor !== current.actor || unit !== current.unit) throw new Error();
}
el("lock").onclick = lock;
window.addEventListener("storage", e => { if (!e.key || e.key.endsWith("field.v1") || e.key.endsWith(".accessToken") || e.key.endsWith(".tenant") || !e.newValue) lock(); });
window.addEventListener("pageshow", e => { if (e.persisted) lock(); });
el("unlock").onsubmit = async event => {
  event.preventDefault();
  el("open").disabled = true;
  try {
    const input = document.querySelector("input");
    const vault = await openVault(input.value);
    const { data, save } = vault;
    await verify(vault);
    if (navigator.onLine) void navigator.serviceWorker.getRegistration().then(reg => reg?.update()).catch(() => {});
    let validating = false;
    async function recheck() {
      if (validating) return;
      validating = true;
      el("area").hidden = true;
      el("status").textContent = "";
      try {
        await verify(vault);
        el("area").hidden = false;
        render();
      } catch { lock(); }
      finally { validating = false; }
    }
    window.addEventListener("online", recheck);
    document.addEventListener("visibilitychange", () => {
      if (document.hidden) {
        el("area").hidden = true;
        el("status").textContent = "";
      } else void recheck();
    });
    input.value = "";
    el("unlock").hidden = true;
    el("area").hidden = false;
    setTimeout(lock, Math.min(900000, data.expires - Date.now()));
    const select = el("asset");
    for (const asset of data.assets) select.add(new Option(asset.code + " · " + asset.label, asset.id));
    const layer = data.aerial;
    if (layer && (!layer.image.startsWith("data:image/jpeg;base64,") ||
        !(-180 <= layer.west && layer.west < layer.east && layer.east <= 180 &&
          -90 <= layer.south && layer.south < layer.north && layer.north <= 90))) return lock();
    const overlays = data.layers ?? [];
    const shapes = overlays.flatMap((collection, index) => collection.features.map(feature => {
      const { type, coordinates } = feature.geometry;
      const paths = type === "Polygon" ? coordinates : [type === "Point" ? [coordinates] : coordinates];
      return { type, paths, color: ["#0369a1", "#be123c", "#047857", "#7e22ce"][index] };
    }));
    let visible = Boolean(layer);
    const toggle = el("imagery");
    toggle.hidden = !layer;
    toggle.onclick = () => {
      visible = !visible;
      select.onchange();
    };
    select.onchange = () => {
      const asset = data.assets[select.selectedIndex];
      const xs = data.assets.map(a => a.longitude);
      const ys = data.assets.map(a => a.latitude);
      if (visible) {
        xs.push(layer.west, layer.east);
        ys.push(layer.south, layer.north);
      }
      for (const shape of shapes) for (const path of shape.paths) for (const [x, y] of path) {
        xs.push(x);
        ys.push(y);
      }
      const mx = (Math.max(...xs) + Math.min(...xs)) / 2;
      const my = (Math.max(...ys) + Math.min(...ys)) / 2;
      const scale = Math.min(270 / Math.max(0.0001, Math.max(...xs) - Math.min(...xs)),
        170 / Math.max(0.0001, Math.max(...ys) - Math.min(...ys)));
      const dots = data.assets.map(a => {
        const dot = document.createElementNS("http://www.w3.org/2000/svg","circle");
        dot.setAttribute("cx", 150 + (a.longitude - mx) * scale);
        dot.setAttribute("cy", 100 - (a.latitude - my) * scale);
        dot.setAttribute("r", a === asset ? 8 : 3);
        if (a === asset) dot.classList.add("current");
        return dot;
      });
      const vectors = shapes.map(({ type, paths, color }) => {
        const xy = ([x, y]) => [150 + (x - mx) * scale, 100 - (y - my) * scale];
        const node = document.createElementNS("http://www.w3.org/2000/svg", type === "Point" ? "rect" : "path");
        if (type === "Point") {
          const [x, y] = xy(paths[0][0]);
          node.setAttribute("x", x - 3);
          node.setAttribute("y", y - 3);
          node.setAttribute("width", 6);
          node.setAttribute("height", 6);
        } else {
          node.setAttribute("d", paths.map(path => "M" + path.map(v => xy(v).join(",")).join("L") +
            (type === "Polygon" ? "Z" : "")).join(" "));
        }
        node.setAttribute("fill", type === "LineString" ? "none" : color);
        node.setAttribute("fill-rule", "evenodd");
        node.setAttribute("fill-opacity", type === "Point" ? 1 : 0.25);
        node.setAttribute("stroke", color);
        node.setAttribute("stroke-width", 2);
        return node;
      });
      el("grid").replaceChildren(...vectors, ...dots, dots[select.selectedIndex]);
      if (visible) {
        const image = document.createElementNS("http://www.w3.org/2000/svg", "image");
        image.setAttribute("href", layer.image);
        image.setAttribute("preserveAspectRatio", "none");
        image.setAttribute("x", 150 + (layer.west - mx) * scale);
        image.setAttribute("y", 100 - (layer.north - my) * scale);
        image.setAttribute("width", (layer.east - layer.west) * scale);
        image.setAttribute("height", (layer.north - layer.south) * scale);
        el("grid").prepend(image);
      }
      toggle.textContent = visible ? t("Hide image", "إخفاء الصورة") : t("Show image", "عرض الصورة");
      el("coordinates").textContent = asset.longitude + ", " + asset.latitude;
    };
    select.onchange();
    el("source").textContent = (layer
      ? t("Local WGS84 image", "صورة WGS84 محلية") + " · " + layer.source + " · " + layer.license
      : t("Local WGS84 points · no basemap","نقاط WGS84 محلية · دون خريطة أساس")) +
      " · " + new Date(data.created).toLocaleString(document.documentElement.lang);
    if (overlays.length) el("source").textContent += t(" · Local layers · ", " · الطبقات المحلية · ") +
      overlays.map(item => item.name).join(" · ");
    function render() {
      el("status").textContent = t("Pending on device · ","بانتظار المزامنة · ") + data.pending.length;
      el("pending").replaceChildren(...data.pending.map(edit => {
        const li = document.createElement("li");
        li.textContent = data.assets.find(a => a.id === edit.id).code + " · " + el(edit.condition).textContent + " · " + edit.note;
        return li;
      }));
    }
    render();
    el("visit").onsubmit = async e => {
      e.preventDefault();
      const note = document.querySelector("textarea").value.trim();
      if (!note || data.pending.length >= 100) return fail();
      el("queue").disabled = true;
      const pending = [...data.pending, { route: "update", id: select.value, requestId: crypto.randomUUID(),
        condition: el("choice").value, note }];
      // Do not leave protected points visible after an online session check fails.
      try { await verify(vault); }
      catch { lock(); return; }
      try {
        await save({ ...data, pending });
        data.pending = pending;
        document.querySelector("textarea").value = "";
        render();
      } catch { if (!localStorage.getItem("GhaylGeo.dashboard.field.v1")) lock(); else fail(); }
      finally { el("queue").disabled = false; }
    };
  } catch { fail(); }
  finally { el("open").disabled = false; }
};
