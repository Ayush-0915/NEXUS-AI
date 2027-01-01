// Free, zero-signup email backend (one-time Gmail activation link on the first submission).
// Swap with a Formspree or Web3Forms URL anytime if you prefer a dashboard.
const PRE_REG_ENDPOINT = "https://formsubmit.co/ajax/ayushofficaluse@gmail.com";
const OWNER_EMAIL = "ayushofficaluse@gmail.com";

// Mode-switch audio (same built-in sounds as Nexus AI: advanced.wav & relax.wav)
// Uses Web Audio API on HTTP(S) for instant zero-lag playback on desktop & iOS/Android,
// with HTML5 Audio fallback (including local file:// preview).
const MODE_AUDIO_URLS = {
  sharingan: "assets/sounds/sharingan.wav?v=20270101",
  blue: "assets/sounds/normal.wav?v=20270101",
};
const MODE_AUDIO_GAIN = { sharingan: 0.9, blue: 1.25 };
const fallbackAudio = {
  sharingan: new Audio(MODE_AUDIO_URLS.sharingan),
  blue: new Audio(MODE_AUDIO_URLS.blue),
};
Object.values(fallbackAudio).forEach((a) => { a.preload = "auto"; a.volume = 0.9; });

let audioCtx = null;
const decodedBuffers = {};
let activeSource = null;
let playSeq = 0;

function ensureAudioCtx() {
  const Ctx = window.AudioContext || window.webkitAudioContext;
  if (!Ctx || location.protocol === "file:") return null;
  if (!audioCtx) audioCtx = new Ctx();
  if (audioCtx.state === "suspended") audioCtx.resume().catch(() => {});
  return audioCtx;
}

async function loadModeBuffer(mode) {
  if (decodedBuffers[mode]) return decodedBuffers[mode];
  const ctx = ensureAudioCtx();
  if (!ctx) return null;
  try {
    const resp = await fetch(MODE_AUDIO_URLS[mode]);
    if (!resp.ok) throw new Error(`HTTP ${resp.status}`);
    const arr = await resp.arrayBuffer();
    decodedBuffers[mode] = await ctx.decodeAudioData(arr);
    return decodedBuffers[mode];
  } catch (err) {
    console.warn("Mode audio preload failed:", mode, err);
    return null;
  }
}

function stopAllModeAudio() {
  if (activeSource) {
    try { activeSource.stop(); } catch {}
    activeSource = null;
  }
  Object.values(fallbackAudio).forEach((a) => {
    try { a.pause(); a.currentTime = 0; } catch {}
  });
}

function playFallbackAudio(mode) {
  const clip = fallbackAudio[mode];
  if (!clip) return;
  try {
    clip.currentTime = 0;
    const p = clip.play();
    if (p && typeof p.catch === "function") p.catch((err) => console.warn("Audio play blocked:", err));
  } catch (err) {
    console.warn("Audio play failed:", err);
  }
}

function playModeSound(mode) {
  const seq = ++playSeq;
  stopAllModeAudio();
  const ctx = ensureAudioCtx();
  if (!ctx) {
    playFallbackAudio(mode);
    return;
  }
  const startBuffer = (buf) => {
    if (seq !== playSeq) return;
    const src = ctx.createBufferSource();
    src.buffer = buf;
    const gain = ctx.createGain();
    gain.gain.value = MODE_AUDIO_GAIN[mode] ?? 0.9;
    src.connect(gain).connect(ctx.destination);
    activeSource = src;
    src.onended = () => { if (activeSource === src) activeSource = null; };
    src.start(0);
  };
  if (decodedBuffers[mode]) {
    startBuffer(decodedBuffers[mode]);
  } else {
    loadModeBuffer(mode).then((buf) => {
      if (seq !== playSeq) return;
      if (buf) startBuffer(buf);
      else playFallbackAudio(mode);
    });
  }
}

// Mode-switch live capture preview (real Nexus AI recordings with synced built-in audio)
const MODE_VIDEO_URLS = {
  sharingan: "assets/videos/to-sharingan.mp4?v=20270101c",
  blue: "assets/videos/to-normal.mp4?v=20270101c",
};
const modePreview = document.getElementById("modePreview");
const modePreviewTag = document.getElementById("modePreviewTag");
const modePreviewVideo = document.getElementById("modePreviewVideo");
const modePreviewSkip = document.getElementById("modePreviewSkip");
let previewHideTimer = null;

function closeModePreview() {
  if (!modePreview || modePreview.hidden) return;
  clearTimeout(previewHideTimer);
  modePreview.classList.remove("show");
  stopAllModeAudio();
  if (modePreviewVideo) {
    try { modePreviewVideo.pause(); } catch {}
  }
  previewHideTimer = setTimeout(() => {
    modePreview.hidden = true;
  }, 220);
}

function playModePreview(mode) {
  if (!modePreview || !modePreviewVideo) {
    playModeSound(mode);
    return;
  }
  clearTimeout(previewHideTimer);
  stopAllModeAudio();
  const url = MODE_VIDEO_URLS[mode];
  if (modePreviewTag) {
    modePreviewTag.textContent = mode === "sharingan"
      ? "MANGEKYŌ SHARINGAN // LIVE CAPTURE"
      : "NEXUS BLUE // LIVE CAPTURE";
  }
  modePreview.hidden = false;
  requestAnimationFrame(() => modePreview.classList.add("show"));

  modePreviewVideo.muted = false;
  modePreviewVideo.volume = 0.95;
  if (modePreviewVideo.getAttribute("src") !== url) {
    modePreviewVideo.setAttribute("src", url);
    modePreviewVideo.load();
  } else {
    try { modePreviewVideo.currentTime = 0; } catch {}
  }
  const p = modePreviewVideo.play();
  if (p && typeof p.catch === "function") {
    p.catch((err) => {
      // Fallback: play muted video + Web Audio SFX if unmuted video play was blocked.
      console.warn("Unmuted mode preview blocked, using audio fallback:", err);
      modePreviewVideo.muted = true;
      modePreviewVideo.play()?.catch(() => {});
      playModeSound(mode);
    });
  }
}

modePreviewVideo?.addEventListener("ended", closeModePreview);
modePreviewVideo?.addEventListener("error", () => {
  console.warn("Mode preview video failed to load; falling back to audio only.");
  closeModePreview();
});
modePreviewSkip?.addEventListener("click", closeModePreview);
modePreview?.addEventListener("click", (e) => {
  if (e.target === modePreview) closeModePreview();
});
document.addEventListener("keydown", (e) => {
  if (e.key === "Escape" && modePreview && !modePreview.hidden) closeModePreview();
});

// Live Nexus Blue / Mangekyō Sharingan theme toggle
const themeBtn = document.getElementById("themeToggle");
const themeLabel = document.getElementById("themeLabel");
const sfSculpt = document.getElementById("sfSculpt");
const themeColorMeta = document.querySelector('meta[name="theme-color"]');
const SCULPT_URLS = {
  blue: "assets/nexus-sculpture.jpg?v=20270101k",
  sharingan: "assets/nexus-sculpture-sharingan.jpg?v=20270101k",
};
function applyTheme(mode, syncShot = false) {
  const isRed = mode === "sharingan";
  if (isRed) document.documentElement.setAttribute("data-theme", "sharingan");
  else document.documentElement.removeAttribute("data-theme");
  if (themeLabel) themeLabel.textContent = isRed ? "Nexus Blue" : "Sharingan";
  if (themeColorMeta) themeColorMeta.setAttribute("content", isRed ? "#f8f5f5" : "#f3f5f4");
  if (sfSculpt) {
    sfSculpt.src = isRed ? SCULPT_URLS.sharingan : SCULPT_URLS.blue;
    sfSculpt.alt = isRed
      ? "Nexus AI sculptural 3D chrome and ruby-crimson glass sphere"
      : "Nexus AI sculptural 3D chrome and electric-blue glass sphere";
  }
  try { localStorage.setItem("nexus_site_theme", mode); } catch {}
  if (syncShot) {
    const targetImg = isRed ? "assets/sharingan.jpg" : "assets/cockpit.jpg";
    const tab = [...document.querySelectorAll(".stage-tab")].find((t) => t.dataset.img === targetImg);
    tab?.click();
  }
}
const savedTheme = (() => { try { return localStorage.getItem("nexus_site_theme"); } catch { return null; } })();
if (savedTheme === "sharingan") applyTheme("sharingan", false);
themeBtn?.addEventListener("click", () => {
  const next = document.documentElement.getAttribute("data-theme") === "sharingan" ? "blue" : "sharingan";
  applyTheme(next, true);
  playModePreview(next);
  showToast(next === "sharingan" ? "MANGEKYŌ SHARINGAN" : "NEXUS BLUE MODE");
});

// Live IST clock
function updateClock() {
  const el = document.getElementById("istClock");
  if (!el) return;
  try {
    const t = new Intl.DateTimeFormat("en-IN", {
      timeZone: "Asia/Kolkata",
      hour: "2-digit",
      minute: "2-digit",
      hour12: true,
    }).format(new Date());
    el.textContent = `${t.toUpperCase()} IST`;
  } catch {
    el.textContent = "IST";
  }
}
updateClock();
setInterval(updateClock, 15000);

// Mobile nav toggle
const menuBtn = document.getElementById("menuBtn");
const navLinks = document.getElementById("navLinks");
menuBtn?.addEventListener("click", () => {
  const open = navLinks.classList.toggle("open");
  menuBtn.setAttribute("aria-expanded", String(open));
});
navLinks?.querySelectorAll("a").forEach((a) =>
  a.addEventListener("click", () => {
    navLinks.classList.remove("open");
    menuBtn?.setAttribute("aria-expanded", "false");
  })
);

// Toast helper
let toastTimer;
function showToast(msg) {
  const t = document.getElementById("toast");
  if (!t) return;
  t.textContent = msg;
  t.classList.add("show");
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => t.classList.remove("show"), 2200);
}

// Screenshot switcher + lightbox
const stageImg = document.getElementById("stageImg");
const stageLabel = document.getElementById("stageLabel");
const stageCaption = document.getElementById("stageCaption");
const stageTabs = document.querySelectorAll(".stage-tab");
stageTabs.forEach((btn) => {
  btn.addEventListener("click", () => {
    stageTabs.forEach((b) => {
      b.classList.remove("active");
      b.setAttribute("aria-selected", "false");
    });
    btn.classList.add("active");
    btn.setAttribute("aria-selected", "true");
    stageImg.src = btn.dataset.img;
    stageLabel.textContent = btn.dataset.label;
    stageCaption.textContent = btn.dataset.cap;
  });
});

const lightbox = document.getElementById("lightbox");
const lightboxImg = document.getElementById("lightboxImg");
const lightboxCap = document.getElementById("lightboxCap");
document.getElementById("stageZoom")?.addEventListener("click", () => {
  lightboxImg.src = stageImg.src;
  lightboxCap.textContent = `${stageLabel.textContent} — ${stageCaption.textContent}`;
  lightbox.hidden = false;
});
document.querySelectorAll("[data-zoom]").forEach((btn) => {
  btn.addEventListener("click", () => {
    lightboxImg.src = btn.dataset.zoom;
    lightboxCap.textContent = `${btn.dataset.label} — ${btn.dataset.cap}`;
    lightbox.hidden = false;
  });
});
document.getElementById("lightboxClose")?.addEventListener("click", () => (lightbox.hidden = true));
lightbox?.addEventListener("click", (e) => {
  if (e.target === lightbox) lightbox.hidden = true;
});
document.addEventListener("keydown", (e) => {
  if (e.key === "Escape" && !lightbox.hidden) lightbox.hidden = true;
});

// Interactive command simulator
const DEMOS = {
  wake: {
    input: "Hey Nexus",
    meta: "[route: local-kws (@NEXUS) | cloud-audio: 0 bytes before wake | 14 ms]",
    out: "Wake word matched. Quiet mode cleared, mic switched to Listening. What are we building, Ayushh?",
  },
  wait: {
    input: "wait",
    meta: "[intent: mic.mute | gemini-live: closed | local-wake: waiting | 19 ms]",
    out: "Paused. Say “listen”, “Hey Nexus”, or press Ctrl+Alt+V to wake me.",
  },
  code: {
    input: "Check calc.py and find the bug",
    meta: "[tools: code_read -> code_check (python ast.parse) | zero execution | 1.9 s]",
    out: "BUG FOUND — line 12: SyntaxError: expected ':' after def calculate(a, b).\nFix: add ':' at the end of line 12. Want me to save the fixed file to Documents\\Nexus Code\\calc.py?",
  },
  write: {
    input: "Write a Python palindrome checker and save it",
    meta: "[tools: code_write -> code_check (PASS) | saved: Documents\\Nexus Code\\palindrome.py]",
    out: "Saved palindrome.py (8 lines) to Documents\\Nexus Code\\palindrome.py. Python syntax OK (0 syntax errors).",
  },
  pdf: {
    input: "Read unit-3 notes.pdf and quiz me",
    meta: "[tools: pdf_read (Windows OCR, pages 1-4) | mode: personal-teacher]",
    out: "Read all 4 pages. Key topic: Normalization (1NF -> 3NF).\nQ1: What makes a table satisfy 2NF? Reply with your answer and I'll check it step by step.",
  },
  sys: {
    input: "How much RAM and storage is left?",
    meta: "[tools: system_info + storage | local Win32 API | 8 ms]",
    out: "RAM usage is 48%: 15.3 GB used of 31.7 GB. Drive C: 656.0 GB free. Battery is plugged in and charging.",
  },
  bright: {
    input: "Set brightness to 60",
    meta: "[intent: display.set (reversible) | WMI WmiSetBrightness | 26 ms]",
    out: "Screen brightness set to 60% (was 40%). Say “undo” anytime to switch it back.",
  },
  recycle: {
    input: "Empty my recycle bin",
    meta: "[intent: recycle.empty (consequential) | Shell32 direct owner command | 38 ms]",
    out: "Emptied the Recycle Bin: removed 14 items (482.6 MB freed).",
  },
  clip: {
    input: "Read my clipboard",
    meta: "[intent: clipboard.read | STA Win32 + secret guard | 9 ms]",
    out: "Secret guard active: if you copy an API key, password, or card number, Nexus refuses to read it aloud. Otherwise it reads text, saves it as a note, or clears it on request.",
  },
  streak: {
    input: "Check my GitHub streak",
    meta: "[intent: github.streak | GitHub GraphQL (private + public) | 1.1 s]",
    out: "Current streak: 17 days (1 contribution today). Longest: 18 days. Past year: 522 contributions.",
  },
  focus: {
    input: "Study mode",
    meta: "[intent: focus.mode | brightness 55% · volume 20% · DND · 45m timer]",
    out: "Study mode on: brightness 55%, volume 20%, Do Not Disturb on, 45-min timer. Say “normal mode” anytime to restore.",
  },
  fx: {
    input: "50 USD in INR",
    meta: "[intent: currency | open.er-api.com cached 6h | 14 ms]",
    out: "50 USD = 4,677 INR. (Works offline using your 6-hour local rate cache.)",
  },
  err: {
    input: "What's the error on my screen?",
    meta: "[intent: screen.error | offline Windows OCR + tainted guard]",
    out: "Scanned active terminal window. Found NullReferenceException on line 42 — object wasn't initialized before reading .Name. Fix: check for null or initialize first.",
  },
  yt: {
    input: "Open YouTube and search lofi beats",
    meta: "[tool: page_open | url: youtube.com/results?search_query=lofi+beats | 42 ms]",
    out: "Opened YouTube search for “lofi beats” in your browser.",
  },
  dev: {
    input: "Who developed you?",
    meta: "[intent: identity | 1 ms]",
    out: "I was developed by Ayushh.",
  },
};

const demoInput = document.getElementById("demoInput");
const demoMeta = document.getElementById("demoMeta");
const demoOutput = document.getElementById("demoOutput");
document.querySelectorAll("#demoChips .chip").forEach((chip) => {
  chip.addEventListener("click", () => {
    document.querySelectorAll("#demoChips .chip").forEach((c) => c.classList.remove("active"));
    chip.classList.add("active");
    const d = DEMOS[chip.dataset.cmd];
    if (!d) return;
    demoInput.textContent = d.input;
    demoMeta.textContent = d.meta;
    demoOutput.textContent = d.out;
  });
});

// Setup tabs
document.querySelectorAll(".tab-btn").forEach((btn) => {
  btn.addEventListener("click", () => {
    document.querySelectorAll(".tab-btn").forEach((b) => {
      b.classList.remove("active");
      b.setAttribute("aria-selected", "false");
    });
    document.querySelectorAll(".tab-panel").forEach((p) => p.classList.remove("active"));
    btn.classList.add("active");
    btn.setAttribute("aria-selected", "true");
    document.getElementById(`tab-${btn.dataset.tab}`)?.classList.add("active");
  });
});

// Copy buttons (code boxes & email)
document.querySelectorAll("[data-copy]").forEach((btn) => {
  btn.addEventListener("click", async () => {
    const val = btn.dataset.copy;
    try {
      await navigator.clipboard.writeText(val);
      showToast("COPIED TO CLIPBOARD!");
    } catch {
      const ta = document.createElement("textarea");
      ta.value = val;
      document.body.appendChild(ta);
      ta.select();
      document.execCommand("copy");
      ta.remove();
      showToast("COPIED!");
    }
  });
});

// Interest chip toggles
document.querySelectorAll("#interestGrid .interest").forEach((chip) => {
  chip.addEventListener("click", () => chip.classList.toggle("active"));
});

// Waitlist counter from localStorage
const STORE_KEY = "nexus_ai_prereg_list";
function getList() {
  try {
    return JSON.parse(localStorage.getItem(STORE_KEY) || "[]");
  } catch {
    return [];
  }
}
function updateSpotCount() {
  const el = document.getElementById("spotCount");
  if (!el) return;
  const n = getList().length;
  el.textContent = n > 0 ? `${n} SAVED ON THIS DEVICE` : "WAITLIST OPEN";
}
updateSpotCount();

// Pre-registration form
const form = document.getElementById("preRegForm");
const formError = document.getElementById("formError");
const ticket = document.getElementById("ticket");
const submitBtn = document.getElementById("submitBtn");
let lastEntry = null;

form?.addEventListener("submit", async (e) => {
  e.preventDefault();
  formError.textContent = "";

  const name = document.getElementById("fullName").value.trim();
  const email = document.getElementById("email").value.trim();
  const os = document.getElementById("os").value;
  const handle = document.getElementById("handle").value.trim();
  const note = document.getElementById("note").value.trim();
  const interests = [...document.querySelectorAll("#interestGrid .interest.active")].map((b) => b.dataset.val);

  if (name.length < 2) {
    formError.textContent = "Drop your name first (at least 2 letters).";
    return;
  }
  if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
    formError.textContent = "Enter a valid email address so we can send early builds.";
    return;
  }

  const list = getList();
  const passNum = String(list.length + 1).padStart(3, "0");
  const entry = {
    ticket: `#NX-${passNum}`,
    name,
    email,
    os,
    handle: handle || "—",
    interests: interests.length ? interests : ["General Early Access"],
    note: note || "—",
    createdAt: new Date().toISOString(),
  };

  submitBtn.disabled = true;
  submitBtn.textContent = "SAVING PASS...";

  // Live backend submission (FormSubmit / Formspree / Web3Forms) with 8s timeout so UI never hangs
  let sentRemote = false;
  let remoteNote = "";
  if (PRE_REG_ENDPOINT) {
    const ctrl = new AbortController();
    const timer = setTimeout(() => ctrl.abort(), 8000);
    try {
      const payload = PRE_REG_ENDPOINT.includes("formsubmit.co")
        ? {
            _subject: `Nexus AI Early Access (${entry.ticket}) — ${name}`,
            _template: "table",
            _captcha: "false",
            _replyto: email,
            "Pass ID": entry.ticket,
            Name: name,
            Email: email,
            "Windows Version": os,
            Handle: entry.handle,
            "Using Nexus For": entry.interests.join(", "),
            Note: entry.note,
            "Submitted At": entry.createdAt,
          }
        : entry;
      const res = await fetch(PRE_REG_ENDPOINT, {
        method: "POST",
        headers: { "Content-Type": "application/json", Accept: "application/json" },
        body: JSON.stringify(payload),
        signal: ctrl.signal,
      });
      const data = await res.json().catch(() => ({}));
      const msg = String(data.message || "");
      if (res.ok && (data.success === true || data.success === "true" || !PRE_REG_ENDPOINT.includes("formsubmit.co"))) {
        sentRemote = true;
      } else if (msg.toLowerCase().includes("activation")) {
        sentRemote = true;
        remoteNote = "Activation email sent to Ayushh — once activated, all signups arrive automatically.";
      } else if (msg) {
        remoteNote = `Email service note: ${msg} — click “Send via Email” below to deliver it right now.`;
      }
    } catch {
      sentRemote = false;
      remoteNote = "Couldn't reach the auto-mail service right now — click “Send via Email” below to send straight to Ayushh.";
    } finally {
      clearTimeout(timer);
    }
  }

  list.push(entry);
  localStorage.setItem(STORE_KEY, JSON.stringify(list));
  lastEntry = entry;
  updateSpotCount();

  // Build mailto link so user can send directly to Ayushh even without a backend
  const subject = encodeURIComponent(`Nexus AI Early Access Pre-Registration (${entry.ticket}) — ${name}`);
  const body = encodeURIComponent(
    `Hi Ayushh,\n\nI'd love early access to Nexus AI!\n\n` +
      `Pass ID: ${entry.ticket}\n` +
      `Name: ${name}\n` +
      `Email: ${email}\n` +
      `OS: ${os}\n` +
      `Handle: ${entry.handle}\n` +
      `Using it for: ${entry.interests.join(", ")}\n` +
      `Feature wish / note: ${entry.note}\n`
  );
  document.getElementById("mailtoBtn").href = `mailto:${OWNER_EMAIL}?subject=${subject}&body=${body}`;
  document.getElementById("ticketId").textContent = entry.ticket;
  document.getElementById("ticketName").textContent = `You're locked in, ${name.split(" ")[0]}.`;
  document.getElementById("ticketMeta").textContent =
    `${email} · ${os}\nFocus: ${entry.interests.join(", ")}\n` +
    (remoteNote || (sentRemote ? "Sent straight to Ayushh's inbox — check your email for the next drop." : "Saved locally! Hit “Send via Email” to send this straight to Ayushh."));

  form.hidden = true;
  ticket.hidden = false;
  submitBtn.disabled = false;
  submitBtn.textContent = "LOCK IN EARLY ACCESS ↗";
  showToast(sentRemote ? "PRE-REGISTERED!" : "PASS GENERATED!");
});

document.getElementById("downloadReceipt")?.addEventListener("click", () => {
  if (!lastEntry) return;
  const txt =
    `NEXUS AI — EARLY ACCESS PASS\n` +
    `=============================\n` +
    `Pass ID:   ${lastEntry.ticket}\n` +
    `Name:      ${lastEntry.name}\n` +
    `Email:     ${lastEntry.email}\n` +
    `OS:        ${lastEntry.os}\n` +
    `Handle:    ${lastEntry.handle}\n` +
    `Interests: ${lastEntry.interests.join(", ")}\n` +
    `Note:      ${lastEntry.note}\n` +
    `Date:      ${lastEntry.createdAt}\n` +
    `Contact:   ${OWNER_EMAIL}\n`;
  const blob = new Blob([txt], { type: "text/plain;charset=utf-8" });
  const a = document.createElement("a");
  a.href = URL.createObjectURL(blob);
  a.download = `NexusAI-EarlyAccess-${lastEntry.ticket.replace("#", "")}.txt`;
  a.click();
  URL.revokeObjectURL(a.href);
});

document.getElementById("newRegBtn")?.addEventListener("click", () => {
  form.reset();
  form.hidden = false;
  ticket.hidden = true;
});

// Subtle scroll reveal (never leaves jumped sections hidden)
const reveals = [...document.querySelectorAll(".reveal")];
const io = new IntersectionObserver(
  (entries) => {
    entries.forEach((e) => {
      if (e.isIntersecting) {
        e.target.classList.add("in");
        io.unobserve(e.target);
      }
    });
  },
  { threshold: 0.02, rootMargin: "0px 0px 100px 0px" }
);
reveals.forEach((el) => {
  if (el.getBoundingClientRect().top < window.innerHeight + 120) el.classList.add("in");
  else io.observe(el);
});
window.addEventListener("hashchange", () => {
  document.querySelectorAll(".reveal").forEach((el) => {
    if (el.getBoundingClientRect().top < window.innerHeight + 200) el.classList.add("in");
  });
});
document.querySelectorAll('a[href^="#"]').forEach((a) =>
  a.addEventListener("click", () => setTimeout(() => {
    document.querySelectorAll(".reveal").forEach((el) => {
      if (el.getBoundingClientRect().top < window.innerHeight + 240) el.classList.add("in");
    });
  }, 180))
);

// =====================================================================
// Light Editorial 3D Spatial Background (Canvas 3D Glass Orbs, Orbital Rings,
// Geometric Prisms & Undulating Dot-Wave) — reacts live to Blue / Sharingan,
// mouse parallax & scroll depth. Zero external dependencies.
// =====================================================================
(function init3DScene() {
  const canvas = document.getElementById("bg3d");
  if (!canvas || window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
  const ctx = canvas.getContext("2d");
  if (!ctx) return;

  let W = 0, H = 0, dpr = 1;
  function resize() {
    dpr = Math.min(window.devicePixelRatio || 1, 2);
    W = window.innerWidth;
    H = window.innerHeight;
    canvas.width = Math.floor(W * dpr);
    canvas.height = Math.floor(H * dpr);
    canvas.style.width = W + "px";
    canvas.style.height = H + "px";
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  }
  resize();
  window.addEventListener("resize", resize);

  // Smooth RGB theme interpolation (Electric Sky-Blue <-> Ruby Crimson)
  let aR = 30, aG = 167, aB = 253;   // primary accent
  let bR = 2,  bG = 119, bB = 230;   // deep accent
  let sR = 128, sG = 148, sB = 168;  // brushed silver/chrome

  // Pointer & scroll inertia
  let targetMx = 0, targetMy = 0, mx = 0, my = 0;
  let scrollProg = 0, smoothScroll = 0;
  window.addEventListener("pointermove", (e) => {
    targetMx = (e.clientX / Math.max(W, 1)) * 2 - 1;
    targetMy = (e.clientY / Math.max(H, 1)) * 2 - 1;
  }, { passive: true });
  const scrollBeam = document.getElementById("scrollBeam");
  function updateScroll() {
    const max = Math.max(1, document.documentElement.scrollHeight - window.innerHeight);
    scrollProg = Math.min(1, Math.max(0, window.scrollY / max));
    if (scrollBeam) scrollBeam.style.width = (scrollProg * 100).toFixed(2) + "%";
  }
  window.addEventListener("scroll", updateScroll, { passive: true });
  updateScroll();

  const isSmall = () => W < 680;

  function rot3D(x, y, z, ax, ay, az) {
    let c = Math.cos(ax), s = Math.sin(ax);
    let y1 = y * c - z * s, z1 = y * s + z * c;
    c = Math.cos(ay); s = Math.sin(ay);
    let x2 = x * c + z1 * s, z2 = -x * s + z1 * c;
    c = Math.cos(az); s = Math.sin(az);
    return { x: x2 * c - y1 * s, y: x2 * s + y1 * c, z: z2 };
  }

  function project(x, y, z, cx, cy, fov) {
    const depth = fov + z;
    if (depth <= 40) return null;
    const k = fov / depth;
    return { x: cx + x * k, y: cy + y * k, k, depth };
  }

  // Draw a glossy translucent 3D liquid-glass sphere with Fresnel rim & soft shadow
  function drawGlassOrb(x, y, r, useAccent, alpha = 1) {
    const cr = useAccent ? aR : sR;
    const cg = useAccent ? aG : sG;
    const cb = useAccent ? aB : sB;
    const dr = useAccent ? bR : sR * 0.72;
    const dg = useAccent ? bG : sG * 0.72;
    const db = useAccent ? bB : sB * 0.72;

    // Soft diffuse floor/halo glow
    const halo = ctx.createRadialGradient(x, y + r * 0.14, r * 0.15, x, y + r * 0.14, r * 1.48);
    halo.addColorStop(0, `rgba(${cr|0},${cg|0},${cb|0},${(0.16 * alpha).toFixed(3)})`);
    halo.addColorStop(1, `rgba(${cr|0},${cg|0},${cb|0},0)`);
    ctx.fillStyle = halo;
    ctx.beginPath();
    ctx.arc(x, y + r * 0.14, r * 1.48, 0, Math.PI * 2);
    ctx.fill();

    // Sphere body gradient
    const g = ctx.createRadialGradient(x - r * 0.34, y - r * 0.36, r * 0.08, x, y, r);
    g.addColorStop(0, `rgba(255,255,255,${(0.92 * alpha).toFixed(3)})`);
    g.addColorStop(0.32, `rgba(${Math.min(255, cr + 75)|0},${Math.min(255, cg + 75)|0},${Math.min(255, cb + 75)|0},${(0.55 * alpha).toFixed(3)})`);
    g.addColorStop(0.76, `rgba(${cr|0},${cg|0},${cb|0},${(0.36 * alpha).toFixed(3)})`);
    g.addColorStop(1, `rgba(${dr|0},${dg|0},${db|0},${(0.52 * alpha).toFixed(3)})`);
    ctx.fillStyle = g;
    ctx.beginPath();
    ctx.arc(x, y, r, 0, Math.PI * 2);
    ctx.fill();

    // Crisp glass rim
    ctx.strokeStyle = `rgba(255,255,255,${(0.75 * alpha).toFixed(3)})`;
    ctx.lineWidth = Math.max(1, r * 0.025);
    ctx.stroke();

    // Specular highlight crescent
    ctx.fillStyle = `rgba(255,255,255,${(0.78 * alpha).toFixed(3)})`;
    ctx.beginPath();
    ctx.ellipse(x - r * 0.3, y - r * 0.34, r * 0.24, r * 0.12, -0.62, 0, Math.PI * 2);
    ctx.fill();
  }

  // Draw a smooth depth-shaded 3D orbital metallic/glass ring
  function drawOrbitRing(cx, cy, radius, ax, ay, az, fov, useAccent, lw, baseAlpha) {
    const segs = 72;
    const cr = useAccent ? aR : sR;
    const cg = useAccent ? aG : sG;
    const cb = useAccent ? aB : sB;
    let prev = null;
    for (let i = 0; i <= segs; i++) {
      const ang = (i / segs) * Math.PI * 2;
      const p = rot3D(Math.cos(ang) * radius, Math.sin(ang) * radius, 0, ax, ay, az);
      const pr = project(p.x, p.y, p.z + 240, cx, cy, fov);
      if (!pr) { prev = null; continue; }
      if (prev) {
        const depthFade = Math.max(0.28, Math.min(1.0, 0.7 - p.z / (radius * 2.1)));
        ctx.strokeStyle = `rgba(${cr|0},${cg|0},${cb|0},${(baseAlpha * depthFade).toFixed(3)})`;
        ctx.lineWidth = lw * pr.k;
        ctx.beginPath();
        ctx.moveTo(prev.x, prev.y);
        ctx.lineTo(pr.x, pr.y);
        ctx.stroke();
      }
      prev = pr;
    }
  }

  // Delicate 3D wireframe octahedron/diamond prism
  const prismVerts = [
    [0, 1.35, 0], [0, -1.35, 0],
    [1, 0, 0], [-1, 0, 0], [0, 0, 1], [0, 0, -1],
  ];
  const prismEdges = [
    [0,2],[0,3],[0,4],[0,5],
    [1,2],[1,3],[1,4],[1,5],
    [2,4],[4,3],[3,5],[5,2],
  ];
  function drawPrism(cx, cy, size, ax, ay, az, fov, useAccent, alpha) {
    const cr = useAccent ? aR : sR;
    const cg = useAccent ? aG : sG;
    const cb = useAccent ? aB : sB;
    const pts = prismVerts.map(([vx, vy, vz]) => {
      const r = rot3D(vx * size, vy * size, vz * size, ax, ay, az);
      return project(r.x, r.y, r.z + 260, cx, cy, fov);
    });
    ctx.strokeStyle = `rgba(${cr|0},${cg|0},${cb|0},${alpha.toFixed(3)})`;
    ctx.lineWidth = 1.25;
    ctx.beginPath();
    for (const [i, j] of prismEdges) {
      if (!pts[i] || !pts[j]) continue;
      ctx.moveTo(pts[i].x, pts[i].y);
      ctx.lineTo(pts[j].x, pts[j].y);
    }
    ctx.stroke();
  }

  // Soft 3D glass orb descriptors (positioned around margins for clean editorial framing)
  const orbs = [
    { nx: 0.08, ny: 0.22, r: 68, z: 0.9, accent: true,  ph: 0.0, sp: 0.72 },
    { nx: 0.93, ny: 0.30, r: 52, z: 1.1, accent: true,  ph: 1.7, sp: 0.65 },
    { nx: 0.90, ny: 0.78, r: 78, z: 0.75, accent: false, ph: 2.9, sp: 0.54 },
    { nx: 0.06, ny: 0.76, r: 44, z: 1.25, accent: true,  ph: 4.1, sp: 0.85 },
    { nx: 0.24, ny: 0.90, r: 26, z: 1.4, accent: false, ph: 5.2, sp: 0.92 },
    { nx: 0.77, ny: 0.14, r: 24, z: 1.35, accent: true,  ph: 0.9, sp: 0.88 },
  ];

  let t = 0;
  let rafId = 0;
  function frame() {
    const isRed = document.documentElement.getAttribute("data-theme") === "sharingan";
    aR += ((isRed ? 230 : 30)  - aR) * 0.06;
    aG += ((isRed ? 46  : 167) - aG) * 0.06;
    aB += ((isRed ? 53  : 253) - aB) * 0.06;
    bR += ((isRed ? 185 : 2)   - bR) * 0.06;
    bG += ((isRed ? 24  : 119) - bG) * 0.06;
    bB += ((isRed ? 32  : 230) - bB) * 0.06;
    sR += ((isRed ? 142 : 122) - sR) * 0.06;
    sG += ((isRed ? 116 : 140) - sG) * 0.06;
    sB += ((isRed ? 120 : 158) - sB) * 0.06;

    mx += (targetMx - mx) * 0.05;
    my += (targetMy - my) * 0.05;
    smoothScroll += (scrollProg - smoothScroll) * 0.06;
    t += isRed ? 0.011 : 0.0085;

    ctx.clearRect(0, 0, W, H);
    const small = isSmall();
    const fov = small ? 520 : 760;

    // 1. Subtle 3D undulating wave dot-lattice across the lower depth field
    const cols = small ? 14 : 24;
    const rows = small ? 6 : 9;
    const spanX = small ? 900 : 1850;
    const baseY = 230 - smoothScroll * 60;
    for (let r = 0; r < rows; r++) {
      const z = 120 + r * 115;
      for (let c = 0; c < cols; c++) {
        const x = ((c / (cols - 1)) - 0.5) * spanX - mx * 55;
        const wave = Math.sin(c * 0.42 + t * 1.45) * 28 + Math.cos(r * 0.58 + t * 1.1) * 22;
        const pr = project(x, baseY + wave - my * 22, z, W * 0.5, H * 0.56, fov);
        if (!pr || pr.x < -12 || pr.x > W + 12 || pr.y < -12 || pr.y > H + 12) continue;
        const fade = Math.max(0.05, Math.min(0.32, pr.k * 0.36 * (1 - r / (rows + 1.5))));
        const isPeak = (Math.sin(c * 0.42 + t * 1.45) + Math.cos(r * 0.58 + t * 1.1)) > 0.7;
        ctx.fillStyle = isPeak
          ? `rgba(${aR|0},${aG|0},${aB|0},${(fade * 1.35).toFixed(3)})`
          : `rgba(${sR|0},${sG|0},${sB|0},${fade.toFixed(3)})`;
        ctx.beginPath();
        ctx.arc(pr.x, pr.y, Math.max(1.0, (isPeak ? 2.5 : 1.7) * pr.k), 0, Math.PI * 2);
        ctx.fill();
      }
    }

    // 2. Two sweeping 3D orbital rings flanking left & right edges
    const ringScale = small ? 0.58 : 1.0;
    drawOrbitRing(
      W * 0.08 - mx * 24,
      H * (0.34 - smoothScroll * 0.14) - my * 18,
      205 * ringScale,
      1.05 + t * 0.32 + my * 0.25,
      0.42 + t * 0.26 + mx * 0.3,
      t * 0.16,
      fov, true, 2.2, 0.34
    );
    drawOrbitRing(
      W * 0.92 + mx * 26,
      H * (0.64 - smoothScroll * 0.18) - my * 20,
      235 * ringScale,
      -0.88 + t * 0.24 - my * 0.22,
      -0.55 - t * 0.3 + mx * 0.28,
      -t * 0.18,
      fov, false, 2.0, 0.30
    );
    drawOrbitRing(
      W * 0.92 + mx * 20,
      H * (0.64 - smoothScroll * 0.18) - my * 16,
      178 * ringScale,
      0.65 - t * 0.35,
      0.9 + t * 0.2,
      t * 0.22,
      fov, true, 1.5, 0.26
    );

    // 3. Delicate rotating 3D geometric diamond prisms
    drawPrism(
      W * (small ? 0.86 : 0.91) - mx * 30,
      H * (0.20 + smoothScroll * 0.12) - my * 18,
      small ? 26 : 42,
      t * 0.55 + my * 0.4, t * 0.72 + mx * 0.5, t * 0.22,
      fov, true, 0.28
    );
    drawPrism(
      W * (small ? 0.14 : 0.08) + mx * 26,
      H * (0.78 - smoothScroll * 0.10) + my * 16,
      small ? 22 : 36,
      -t * 0.42, t * 0.62 - mx * 0.4, -t * 0.28,
      fov, false, 0.26
    );

    // 4. Floating 3D liquid-glass orbs with smooth bobbing + scroll/mouse parallax
    const orbScale = small ? 0.56 : 1.0;
    for (const o of orbs) {
      const bobX = Math.cos(t * o.sp * 0.7 + o.ph) * 14;
      const bobY = Math.sin(t * o.sp + o.ph) * 18;
      const px = W * o.nx + bobX - mx * 32 * o.z;
      const py = H * o.ny + bobY - my * 24 * o.z + (0.5 - smoothScroll) * 70 * o.z;
      drawGlassOrb(px, py, o.r * orbScale, o.accent, small ? 0.68 : 0.85);
    }

    rafId = requestAnimationFrame(frame);
  }
  rafId = requestAnimationFrame(frame);
  document.addEventListener("visibilitychange", () => {
    if (document.hidden) {
      if (rafId) { cancelAnimationFrame(rafId); rafId = 0; }
    } else if (!rafId) {
      rafId = requestAnimationFrame(frame);
    }
  });
})();

// =====================================================================
// Interactive 3D Pointer Tilt + Specular Glare on Cards (desktop only)
// =====================================================================
(function initTilt3D() {
  if (!window.matchMedia("(pointer: fine)").matches || window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
  const targets = document.querySelectorAll(".card, .pipe-step, .contact-card, .form-card, .spot-media .spot-img-btn, .code-showcase");
  targets.forEach((el) => {
    el.classList.add("tilt-3d");
    const strength = el.classList.contains("card") || el.classList.contains("pipe-step") ? 6.5 : 4.0;
    el.addEventListener("pointermove", (e) => {
      const r = el.getBoundingClientRect();
      const px = (e.clientX - r.left) / r.width;
      const py = (e.clientY - r.top) / r.height;
      const rx = (0.5 - py) * strength * 2;
      const ry = (px - 0.5) * strength * 2;
      el.style.setProperty("--mx", `${(px * 100).toFixed(1)}%`);
      el.style.setProperty("--my", `${(py * 100).toFixed(1)}%`);
      el.style.setProperty("--glare", "1");
      el.style.transform = `perspective(920px) rotateX(${rx.toFixed(2)}deg) rotateY(${ry.toFixed(2)}deg) translateZ(6px)`;
    });
    el.addEventListener("pointerleave", () => {
      el.style.setProperty("--glare", "0");
      el.style.transform = "";
    });
  });
})();

// =====================================================================
// Subtle 3D Mouse Parallax Tilt on the Studio Sculpture (#sfSculpt)
// =====================================================================
(function initSculptTilt() {
  const img = document.getElementById("sfSculpt");
  if (!img || !window.matchMedia("(pointer: fine)").matches || window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
  const hero = img.closest(".sf-hero") || document;
  hero.addEventListener("pointermove", (e) => {
    const r = hero.getBoundingClientRect();
    const px = (e.clientX - r.left) / Math.max(r.width, 1) - 0.5;
    const py = (e.clientY - r.top) / Math.max(r.height, 1) - 0.5;
    img.style.transform = `perspective(1000px) translate3d(${(px * 18).toFixed(1)}px, ${(py * 12).toFixed(1)}px, 0) rotateY(${(px * 9).toFixed(2)}deg) rotateX(${(-py * 7).toFixed(2)}deg)`;
  }, { passive: true });
  hero.addEventListener("pointerleave", () => {
    img.style.transform = "";
  });
})();
