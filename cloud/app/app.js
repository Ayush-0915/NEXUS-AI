import { open } from "./box.js";
const $ = id => document.getElementById(id), store = localStorage, get = (k, d) => JSON.parse(store.getItem(k) ?? "null") ?? d, put = (k, v) => store.setItem(k, JSON.stringify(v));

// The pairing link carries the key after "#", which browsers never send to a server. It is then removed from the address.
const given = location.hash.match(/^#k=([A-Za-z0-9_-]{43})$/); if (given) { store.setItem("key", given[1]); history.replaceState(null, "", location.pathname); }
const key = store.getItem("key"), box = key ? await open(key) : null;
const call = (path, o = {}) => fetch(path, { ...o, headers: { authorization: "Bearer " + box.token, "content-type": "application/json" } });
const el = (tag, text, cls) => { const e = document.createElement(tag); if (text) e.textContent = text; if (cls) e.className = cls; return e; };
const ago = t => { const m = Math.round((Date.now() - t) / 60000); return m < 1 ? "just now" : m < 60 ? `${m} min ago` : m < 1440 ? `${Math.round(m / 60)} h ago` : `${Math.round(m / 1440)} days ago`; };
let online = true;

function draw() {
  const s = get("snap", null), queue = get("queue", []);
  updateGlobe();
  if (!box) { $("lead").textContent = "Not paired yet"; $("why").textContent = "On your PC, open Nexus AI settings, choose Connections, then Phone, and scan the code."; $("say").hidden = true; return; }
  $("state").textContent = !online ? `Offline.${s ? ` From your PC ${ago(s.at)}.` : ""}` : s ? `From your PC ${ago(s.at)}` : "Waiting for your PC to send the first update.";
  const done = new Set(queue.concat(get("sent", [])).filter(q => q.kind === "done").map(q => q.task));
  const finished = (id, title) => { const b = el("button", "Mark done"); b.onclick = () => add({ kind: "done", task: id, title }); return b; };
  const first = s?.leadId && !done.has(s.leadId); $("lead").textContent = !s ? "" : first || !s.leadId ? s.lead : "Done. Your PC will choose what's next."; $("why").textContent = first ? s.why : ""; $("act").replaceChildren(...(first ? [finished(s.leadId, s.lead)] : []));
  $("next").replaceChildren(...(s?.next ?? []).filter(t => !done.has(t.id)).map(t => { const li = el("li", null, t.late ? "late" : ""); li.append(el("span", t.title), el("small", t.when)); li.append(finished(t.id, t.title)); return li; }));
  $("issues").replaceChildren(...(s?.issues?.length ? [el("h2", "Needs attention"), ...s.issues.map(i => { const p = el("p", i.what + " "); p.append(el("span", i.do ?? "", "warn")); return p; })] : []));
  const wait = queue.concat(get("sent", []).filter(x => x.at > (s?.at ?? 0)));
  $("waiting").replaceChildren(...(wait.length ? [el("h2", "Waiting for your PC"), ...wait.map(q => el("p", q.kind === "done" ? `Done: ${q.title}` : q.text))] : []));
}

async function add(item) { put("queue", [...get("queue", []), { ...item, id: crypto.randomUUID(), at: Date.now() }]); draw(); await sync(); }

let busy = false;
async function sync() {
  if (!box || busy) return; busy = true;
  try {
    for (const q of get("queue", [])) { // kept until the server has it; the id makes a repeat harmless
      const r = await call("/v1/inbox", { method: "POST", body: JSON.stringify({ id: q.id, box: await box.seal("inbox:" + q.id, q) }) }); if (!r.ok) throw new Error((await r.json()).error);
      put("queue", get("queue", []).filter(x => x.id !== q.id)); put("sent", [...get("sent", []), q].slice(-50));
    }
    const r = await call("/v1/snapshot"); online = true;
    if (r.ok) { const d = await r.json(); if (d.seq > (get("snap", null)?.seq ?? 0)) { const s = await box.unseal("snapshot:" + d.seq, d.box); put("snap", { ...s, seq: d.seq }); put("sent", get("sent", []).filter(x => x.at > s.at)); } }
    else if (r.status === 401) { draw(); $("state").textContent = "This phone's access was withdrawn. Pair it again from the PC."; busy = false; return; }
  } catch { online = false; }
  busy = false; draw();
}

$("say").onsubmit = e => { e.preventDefault(); const t = $("text").value.trim(); if (!t) return; $("text").value = ""; add({ kind: document.querySelector("[name=kind]:checked").value, text: t }); };
addEventListener("online", sync); document.addEventListener("visibilitychange", () => { if (!document.hidden) sync(); }); setInterval(() => { if (!document.hidden) sync(); }, 60000);
const globe = $("nxGlobe"), pop = $("nxPop"), popState = $("nxPopState"), popTitle = $("nxPopTitle");
function updateGlobe() {
  if (!globe) return;
  const s = get("snap", null);
  const live = Boolean(box) && online;
  globe.classList.toggle("offline", !live);
  pop.classList.toggle("offline", !live);
  popTitle.textContent = live ? "Nexus AI · Online" : box ? "Nexus AI · Offline" : "Nexus AI · Not paired";
  popState.textContent = !box
    ? "Pair your phone from PC Settings → Connections → Phone."
    : live
      ? s ? `Synced with PC ${ago(s.at)}.` : "Connected — waiting for first PC update."
      : `Offline${s ? ` (last sync ${ago(s.at)})` : ""}. Queued tasks send once back online.`;
}
draw(); sync(); navigator.serviceWorker?.register("sw.js");

const snapKey = "nx_globe_corner";
function placeCorner(corner) {
  globe.style.left = globe.style.right = globe.style.top = globe.style.bottom = "";
  if (corner.includes("l")) globe.style.left = "max(18px, env(safe-area-inset-left))";
  else globe.style.right = "max(18px, env(safe-area-inset-right))";
  if (corner.includes("t")) globe.style.top = "max(18px, env(safe-area-inset-top))";
  else globe.style.bottom = "max(112px, calc(108px + env(safe-area-inset-bottom)))";
  put(snapKey, corner);
}
placeCorner(get(snapKey, "br"));

let drag = null;
globe.addEventListener("pointerdown", e => {
  const r = globe.getBoundingClientRect();
  drag = { id: e.pointerId, x0: e.clientX, y0: e.clientY, dx: e.clientX - r.left, dy: e.clientY - r.top, moved: false };
  globe.setPointerCapture(e.pointerId);
});
globe.addEventListener("pointermove", e => {
  if (!drag || e.pointerId !== drag.id) return;
  if (!drag.moved && Math.hypot(e.clientX - drag.x0, e.clientY - drag.y0) < 6) return;
  drag.moved = true;
  globe.classList.add("dragging");
  pop.hidden = true;
  globe.setAttribute("aria-expanded", "false");
  const x = Math.max(8, Math.min(innerWidth - 62, e.clientX - drag.dx));
  const y = Math.max(8, Math.min(innerHeight - 62, e.clientY - drag.dy));
  globe.style.left = `${x}px`; globe.style.top = `${y}px`; globe.style.right = ""; globe.style.bottom = "";
});
function endDrag(e) {
  if (!drag || e.pointerId !== drag.id) return;
  const moved = drag.moved;
  drag = null;
  globe.classList.remove("dragging");
  if (!moved) {
    const show = pop.hidden;
    pop.hidden = !show;
    globe.setAttribute("aria-expanded", String(show));
    updateGlobe();
    return;
  }
  const r = globe.getBoundingClientRect();
  const c = (r.top + r.height / 2 < innerHeight / 2 ? "t" : "b") + (r.left + r.width / 2 < innerWidth / 2 ? "l" : "r");
  placeCorner(c);
}
globe.addEventListener("pointerup", endDrag);
globe.addEventListener("pointercancel", endDrag);
