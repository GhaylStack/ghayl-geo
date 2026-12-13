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
const lock = () => location.reload();
el("lock").onclick = lock;
window.addEventListener("storage", e => { if (!e.key || e.key.endsWith("field.v1") || !e.newValue) lock(); });
window.addEventListener("pageshow", e => { if (e.persisted) lock(); });
el("unlock").onsubmit = async event => {
  event.preventDefault();
  try {
    const input = document.querySelector("input");
    const { data, save } = await openVault(input.value);
    input.value = "";
    el("unlock").hidden = true;
    el("area").hidden = false;
    setTimeout(lock, Math.min(900000, data.expires - Date.now()));
    const select = el("asset");
    for (const asset of data.assets) select.add(new Option(asset.code + " · " + asset.label, asset.id));
    select.onchange = () => {
      const asset = data.assets[select.selectedIndex];
      const xs = data.assets.map(a => a.longitude);
      const ys = data.assets.map(a => a.latitude);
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
      el("grid").replaceChildren(...dots, dots[select.selectedIndex]);
      el("coordinates").textContent = asset.longitude + ", " + asset.latitude;
    };
    select.onchange();
    el("source").textContent = t("Local WGS84 points · no basemap","نقاط WGS84 محلية · دون خريطة أساس") +
      " · " + new Date(data.created).toLocaleString(document.documentElement.lang);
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
      try {
        await save({ ...data, pending });
        data.pending = pending;
        document.querySelector("textarea").value = "";
        render();
      } catch { fail(); }
      finally { el("queue").disabled = false; }
    };
  } catch { fail(); }
};
