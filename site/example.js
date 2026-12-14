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
  const layer = (name, content, delay = 0) =>
    `<g class="${name}" style="--wait:${delay}ms">${content}</g>`;
  const number = n => n.toLocaleString(ar ? "ar-OM" : "en", {useGrouping:false});
  const reduce = matchMedia("(prefers-reduced-motion: reduce)");

  const scenarios=[t("100 m","١٠٠ م"),t("250 m","٢٥٠ م"),t("400 m","٤٠٠ م")];
  const control={name:t("Move the search centre east","نقل مركز البحث شرقًا"), steps:[0,180,10], initial:0,
    describe:n=>number(n)+t(" m"," م")};
  function illustrate(i, east) {
    const radius=[100,250,400][i], cx=270+east*.39;
    const relief=repeat(22,n=>{
      const k=n*18;
      return path(`M-25 ${k-120} C90 ${k-185} 133 ${k+32} 241 ${k-40} S429 ${k-185} 568 ${k-72}`,sub,1.2,"none","",.26);
    });
    const road="M-12 215Q101 124 171 145T326 152Q442 127 563 20";
    const points=[[64,2.45],[165,4.15],[228,.75],[342,3.43],[388,5.8]];
    const nearby=[];
    const pins=points.map(([distance,angle],n)=>{
      const x=270+Math.cos(angle)*distance*.39, y=144+Math.sin(angle)*distance*.39;
      const on=Math.hypot(x-cx,y-144)<=radius*.39, code=String.fromCharCode(65+n);
      if (on) nearby.push(code);
      return layer(on?"seal":"",dot(x,y,10,on?tone:panel,on?bg:sub)+dot(x,y,3,on?bg:sub)+
        label(x,y-17,code,on?"bright":"muted"),Math.round(Math.hypot(x-cx,y-144)*3));
    }).join("");
    const key=path("M43 57L51 28 59 57 51 50Z",ink,1,ink)+label(51,79,"N","number")+
      path("M432 248v5h78v-5",ink,2)+label(471,241,"200 m","number");
    const circle=dot(cx,144,radius*.39,tone,"none",.14)+dot(cx,144,radius*.39,"none",tone);
    return [relief+path(road,panel,14)+path(road,sub,3)+layer("range-ring",circle)+
      path(`M${cx-15} 144h30M${cx} 129v30`,ink)+dot(cx,144,5,bg,ink)+pins+key,
      t(nearby.length+" of 5 nearby.",number(nearby.length)+" من أصل ٥ داخل النطاق."),
      (nearby.length?"\u2066"+nearby.join(", ")+"\u2069 · ":"")+
        t("Only the centre moves. These sample points stay fixed.","يبقى كل موقع افتراضي ثابتًا ويتحرك مركز البحث فقط.")];
  }

  const choices = lab.querySelector(".switch");
  const view = lab.querySelector(".lab-view");
  const result = lab.querySelector(".readout");
  const controls = document.createElement("div");
  controls.className = "lab-controls";
  const caption = document.createElement("label");
  const input = document.createElement("input");
  const measure = document.createElement("bdi");
  measure.className = "setting";
  input.type = control.steps ? "range" : "checkbox";
  input.id = "lab-input";
  if (control.steps) {
    [input.min, input.max, input.step] = control.steps;
    input.value = control.initial;
  }
  caption.textContent = control.name;
  caption.htmlFor = input.id;
  const reset = document.createElement("button");
  reset.type = "button";
  reset.className = "restart";
  reset.title = t("Reset example", "إعادة ضبط المثال");
  reset.setAttribute("aria-label", reset.title);
  reset.innerHTML = '<svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-width="2"><path d="M4 11a8 8 0 1 1 2 7M4 4v7h7"/></svg>';
  if (control.steps) controls.append(caption, input, measure, reset);
  else controls.append(input, caption, reset);
  choices.after(controls);

  const buttons = scenarios.map((name, index) => {
    const b = document.createElement("button");
    b.type = "button";
    b.textContent = name;
    b.addEventListener("click", () => select(index));
    b.addEventListener("keydown", event => {
      const forward = ar ? "ArrowLeft" : "ArrowRight";
      const backward = ar ? "ArrowRight" : "ArrowLeft";
      const key = event.key;
      if (![forward, backward, "Home", "End"].includes(key)) return;
      event.preventDefault();
      const next = key === "Home" ? 0 : key === "End" ? scenarios.length - 1 :
        (index + (key === forward ? 1 : -1) + scenarios.length) % scenarios.length;
      buttons[next].focus();
      select(next);
    });
    choices.append(b);
    return b;
  });

  let current = 1;
  function select(index, scrubbing = false) {
    current = index;
    const value = control.steps ? input.valueAsNumber : input.checked;
    if (control.steps) {
      const amount = control.describe(value);
      measure.textContent = amount;
      input.setAttribute("aria-valuetext", amount);
      input.style.setProperty("--fill", (value-input.min)/(input.max-input.min)*100+"%");
    }
    const [drawing, title, detail] = illustrate(index, value);
    const motion = !reduce.matches && !scrubbing;
    view.innerHTML = `<svg class="${motion ? "story" : ""}" aria-hidden="true" viewBox="0 0 540 286">${drawing}</svg>`;
    if (motion) {
      for (const stroke of view.querySelectorAll(".draw path")) stroke.setAttribute("pathLength", "1");
    }
    const lead = document.createElement("strong");
    lead.textContent = scenarios[index] + " · " + title + " ";
    result.replaceChildren(lead, detail);
    buttons.forEach((button, i) => button.setAttribute("aria-pressed", String(index === i)));
  }
  reset.addEventListener("click", () => {
    if (control.steps) input.value = control.initial;
    else input.checked = false;
    select(1);
  });
  input.addEventListener("input", () => select(current, !!control.steps));
  select(1);
  lab.hidden = false;
  const demo = document.querySelector("[data-demo]");
  demo.href = "#example";
  demo.addEventListener("click", event => {
    if (event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
    requestAnimationFrame(() => buttons[current].focus({preventScroll:true}));
  });
})();
