// All illustrations use fixed examples. Never read workspace records or store choices.
(() => {
  const lab = document.querySelector(".lab");
  const ar = document.documentElement.lang === "ar";
  const t = (en, arabic) => ar ? arabic : en;
  const tone = "var(--tone)", bg = "var(--paper)", panel = "var(--panel)";
  const line = "var(--line)", ink = "var(--ink)", sub = "var(--sub)";
  const rect = (x, y, w, h, fill, r = 6, stroke = "none", opacity = 1) =>
    `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${fill}" stroke="${stroke}" opacity="${opacity}"/>`;
  const path = (d, stroke = tone, width = 2, fill = "none", dash = "", opacity = 1) =>
    `<path d="${d}" stroke="${stroke}" stroke-width="${width}" fill="${fill}" stroke-dasharray="${dash}" opacity="${opacity}" stroke-linecap="round" stroke-linejoin="round"/>`;
  const dot = (x, y, r, fill = tone, stroke = "none", opacity = 1) =>
    `<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" stroke="${stroke}" opacity="${opacity}"/>`;
  const label = (x, y, value, cls = "") =>
    `<text x="${x}" y="${y}" class="${cls}" text-anchor="middle" direction="${/[\u0600-\u06ff]/.test(value) ? "rtl" : "ltr"}">${value}</text>`;
  const repeat = (n, draw) => Array.from({ length: n }, (_, i) => draw(i)).join("");
  const scenarios = [t("100 m","١٠٠ م"),t("250 m","٢٥٠ م"),t("400 m","٤٠٠ م")];
  function illustrate(i) {
    const radius = [100,250,400][i];
    const relief = repeat(22,n => {
      const k = n*18;
      return path(`M-25 ${k-120} C90 ${k-185} 133 ${k+32} 241 ${k-40} S429 ${k-185} 568 ${k-72}`,sub,1.2,"none","",.26);
    });
    const road = "M-12 215Q101 124 171 145T326 152Q442 127 563 20";
    const points = [[64,2.45],[165,4.15],[228,.75],[342,3.43],[388,5.8]];
    const pins = points.map(([distance,angle],n) => {
      const x=270+Math.cos(angle)*distance*.39, y=144+Math.sin(angle)*distance*.39;
      const on=distance<=radius;
      return dot(x,y,10,on?tone:panel,on?bg:sub) + dot(x,y,3,on?bg:sub) +
        label(x,y-17,String.fromCharCode(65+n),on?"bright":"muted");
    }).join("");
    const key = path("M43 57L51 28 59 57 51 50Z",ink,1,ink)+label(51,79,"N","number")+
      path("M432 248v5h78v-5",ink,2)+label(471,241,"200 m","number");
    return [relief+path(road,panel,14)+path(road,sub,3)+
      dot(270,144,radius*.39,tone,"none",.14)+dot(270,144,radius*.39,"none",tone)+
      path("M255 144h30M270 129v30",ink)+dot(270,144,5,bg,ink)+pins+key,
      [t("1 of 5 nearby.","أصل واحد من خمسة."),t("3 of 5 nearby.","ثلاثة أصول من خمسة."),t("5 of 5 nearby.","خمسة أصول من خمسة.")][i],
      t("Only the filled points are within range. This sketch uses invented locations.",
        "النقاط الملوّنة وحدها ضمن النطاق. المواقع في الرسم افتراضية.")];
  }

  const choices = lab.querySelector(".switch");
  const view = lab.querySelector(".lab-view");
  const result = lab.querySelector(".readout");
  const buttons = scenarios.map((name, index) => {
    const b = document.createElement("button");
    b.type = "button";
    b.textContent = name;
    b.addEventListener("click", () => select(index));
    choices.append(b);
    return b;
  });
  function select(index) {
    const [drawing, title, detail] = illustrate(index);
    view.innerHTML = `<svg class="play" aria-hidden="true" viewBox="0 0 540 286">${drawing}</svg>`;
    const lead = document.createElement("strong");
    lead.textContent = scenarios[index] + " · " + title + " ";
    result.replaceChildren(lead, detail);
    buttons.forEach((button, i) => button.setAttribute("aria-pressed", String(index === i)));
  }
  select(1);
  lab.hidden = false;
})();
