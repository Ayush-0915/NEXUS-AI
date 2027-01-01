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
function applyTheme(mode, syncShot = false) {
  const isRed = mode === "sharingan";
  if (isRed) document.documentElement.setAttribute("data-theme", "sharingan");
  else document.documentElement.removeAttribute("data-theme");
  if (themeLabel) themeLabel.textContent = isRed ? "Nexus Blue" : "Sharingan";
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
// 3D Interactive HUD Background (Canvas 3D Orbital Core, Neural Field & Floor Grid)
// Zero external dependencies, reacts live to Sharingan / Nexus Blue, mouse & scroll.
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

  // Smooth theme RGB interpolation (Ice Cyan <-> Sharingan Crimson)
  let colR = 128, colG = 219, colB = 237;
  let coreR = 70, coreG = 203, coreB = 255;

  // Pointer & scroll camera inertia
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

  // 3D particles drifting forward in Z-space
  const isSmall = W < 640;
  const PARTICLE_COUNT = isSmall ? 48 : 96;
  const particles = Array.from({ length: PARTICLE_COUNT }, () => ({
    x: (Math.random() - 0.5) * 1800,
    y: (Math.random() - 0.5) * 1100,
    z: Math.random() * 1400 + 180,
    s: Math.random() * 1.9 + 0.6,
  }));

  // 3D geodesic sphere vertices (Fibonacci sphere distribution)
  const SPHERE_NODES = isSmall ? 42 : 68;
  const golden = Math.PI * (3 - Math.sqrt(5));
  const spherePts = Array.from({ length: SPHERE_NODES }, (_, i) => {
    const y = 1 - (i / (SPHERE_NODES - 1)) * 2;
    const rad = Math.sqrt(Math.max(0, 1 - y * y));
    const theta = golden * i;
    return { x: Math.cos(theta) * rad, y, z: Math.sin(theta) * rad };
  });

  function rot3D(x, y, z, ax, ay, az) {
    // Rotate X
    let c = Math.cos(ax), s = Math.sin(ax);
    let y1 = y * c - z * s, z1 = y * s + z * c;
    // Rotate Y
    c = Math.cos(ay); s = Math.sin(ay);
    let x2 = x * c + z1 * s, z2 = -x * s + z1 * c;
    // Rotate Z
    c = Math.cos(az); s = Math.sin(az);
    return { x: x2 * c - y1 * s, y: x2 * s + y1 * c, z: z2 };
  }

  function project(x, y, z, cx, cy, fov) {
    const depth = fov + z;
    if (depth <= 20) return null;
    const k = fov / depth;
    return { x: cx + x * k, y: cy + y * k, k, depth };
  }

  function drawRing3D(radius, ax, ay, az, cx, cy, fov, alpha, lineWidth, segments = 64, dash = 0) {
    ctx.beginPath();
    let started = false;
    for (let i = 0; i <= segments; i++) {
      if (dash > 0 && Math.floor(i / dash) % 2 === 1) { started = false; continue; }
      const a = (i / segments) * Math.PI * 2;
      const p = rot3D(Math.cos(a) * radius, Math.sin(a) * radius, 0, ax, ay, az);
      const pr = project(p.x, p.y, p.z + 180, cx, cy, fov);
      if (!pr) continue;
      if (!started) { ctx.moveTo(pr.x, pr.y); started = true; }
      else ctx.lineTo(pr.x, pr.y);
    }
    ctx.strokeStyle = `rgba(${colR|0},${colG|0},${colB|0},${alpha})`;
    ctx.lineWidth = lineWidth;
    ctx.stroke();
  }

  let t = 0;
  let rafId = 0;
  function frame() {
    const isRed = document.documentElement.getAttribute("data-theme") === "sharingan";
    colR += ((isRed ? 255 : 128) - colR) * 0.06;
    colG += ((isRed ? 59 : 219) - colG) * 0.06;
    colB += ((isRed ? 63 : 237) - colB) * 0.06;
    coreR += ((isRed ? 255 : 70) - coreR) * 0.06;
    coreG += ((isRed ? 90 : 203) - coreG) * 0.06;
    coreB += ((isRed ? 96 : 255) - coreB) * 0.06;

    mx += (targetMx - mx) * 0.05;
    my += (targetMy - my) * 0.05;
    smoothScroll += (scrollProg - smoothScroll) * 0.06;
    t += isRed ? 0.0085 : 0.0055;

    ctx.clearRect(0, 0, W, H);

    const fov = isSmall ? 480 : 660;
    const coreCx = isSmall ? W * 0.5 : W * 0.52 - mx * 36;
    const coreCy = H * (0.44 - smoothScroll * 0.08) - my * 24;
    const sphereR = Math.min(W, H) * (isSmall ? 0.34 : 0.29);

    // 1. Perspective horizon floor grid gliding forward
    const floorY = H * 0.88 - my * 18;
    const gridSpeed = (t * 220 + smoothScroll * 400) % 90;
    ctx.lineWidth = 1;
    for (let iz = 1; iz <= 10; iz++) {
      const z = iz * 90 - gridSpeed;
      if (z < 20) continue;
      const pL = project(-1300, 290, z, W * 0.5 - mx * 24, floorY - 120, fov);
      const pR = project(1300, 290, z, W * 0.5 - mx * 24, floorY - 120, fov);
      if (!pL || !pR) continue;
      const a = Math.max(0, 0.11 * (1 - z / 920));
      ctx.strokeStyle = `rgba(${colR|0},${colG|0},${colB|0},${a.toFixed(3)})`;
      ctx.beginPath();
      ctx.moveTo(pL.x, pL.y);
      ctx.lineTo(pR.x, pR.y);
      ctx.stroke();
    }
    for (let ix = -7; ix <= 7; ix++) {
      const pN = project(ix * 170, 290, 20, W * 0.5 - mx * 24, floorY - 120, fov);
      const pF = project(ix * 170, 290, 900, W * 0.5 - mx * 24, floorY - 120, fov);
      if (!pN || !pF) continue;
      ctx.strokeStyle = `rgba(${colR|0},${colG|0},${colB|0},0.055)`;
      ctx.beginPath();
      ctx.moveTo(pN.x, pN.y);
      ctx.lineTo(pF.x, pF.y);
      ctx.stroke();
    }

    // 2. Central 3D geodesic Nexus Core + glowing gyroscopic rings
    const rx = my * 0.35 + t * 0.4 + smoothScroll * 1.4;
    const ry = mx * 0.55 + t * 0.65;
    const projNodes = spherePts.map((pt) => {
      const r3 = rot3D(pt.x * sphereR, pt.y * sphereR, pt.z * sphereR, rx, ry, t * 0.18);
      return project(r3.x, r3.y, r3.z + 240, coreCx, coreCy, fov);
    }).filter(Boolean);

    // Subtle node connections forming 3D holographic mesh
    ctx.lineWidth = 0.7;
    const maxDist = isSmall ? 58 : 74;
    for (let i = 0; i < projNodes.length; i++) {
      const a = projNodes[i];
      for (let j = i + 1; j < projNodes.length; j++) {
        const b = projNodes[j];
        const dx = a.x - b.x, dy = a.y - b.y;
        const d2 = dx * dx + dy * dy;
        if (d2 < maxDist * maxDist) {
          const al = (1 - Math.sqrt(d2) / maxDist) * 0.16 * Math.min(a.k, b.k);
          ctx.strokeStyle = `rgba(${colR|0},${colG|0},${colB|0},${al.toFixed(3)})`;
          ctx.beginPath();
          ctx.moveTo(a.x, a.y);
          ctx.lineTo(b.x, b.y);
          ctx.stroke();
        }
      }
      ctx.fillStyle = `rgba(${coreR|0},${coreG|0},${coreB|0},${(0.42 * a.k).toFixed(3)})`;
      ctx.beginPath();
      ctx.arc(a.x, a.y, Math.max(1, 2.2 * a.k), 0, Math.PI * 2);
      ctx.fill();
    }

    // 3 orbiting 3D gyroscope rings around the Nexus Core
    drawRing3D(sphereR * 1.24, 1.15 + my * 0.35 + t * 0.35, mx * 0.45 + t * 0.25, t * 0.4, coreCx, coreCy, fov, 0.22, 1.3, 64, 0);
    drawRing3D(sphereR * 1.46, 0.55 - t * 0.3, 1.1 + mx * 0.35 + t * 0.42, -t * 0.22, coreCx, coreCy, fov, 0.16, 1.6, 72, 4);
    drawRing3D(sphereR * 1.68, -0.75 + t * 0.18, 0.4 - t * 0.28, t * 0.5, coreCx, coreCy, fov, 0.11, 1.1, 72, 2);

    // 3. Forward-drifting 3D starfield / neural dust
    const speed = isRed ? 2.4 : 1.3;
    for (let i = 0; i < particles.length; i++) {
      const p = particles[i];
      p.z -= speed;
      if (p.z < 60) {
        p.z = 1480;
        p.x = (Math.random() - 0.5) * 1800;
        p.y = (Math.random() - 0.5) * 1100;
      }
      const pr = project(p.x - mx * 90, p.y - my * 60 + (smoothScroll - 0.5) * 260, p.z, W * 0.5, H * 0.5, fov);
      if (!pr || pr.x < -10 || pr.x > W + 10 || pr.y < -10 || pr.y > H + 10) continue;
      const al = Math.min(0.65, pr.k * 0.85 * (1 - p.z / 1550));
      ctx.fillStyle = `rgba(${colR|0},${colG|0},${colB|0},${al.toFixed(3)})`;
      ctx.beginPath();
      ctx.arc(pr.x, pr.y, Math.max(0.6, p.s * pr.k * 1.5), 0, Math.PI * 2);
      ctx.fill();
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
// Sapforce-Style Sculptural 3D Liquid-Chrome Orb (#sapOrb)
// Uses Three.js WebGL (with real metallic ribbon + displaced liquid core +
// orbiting energy rings), reacting live to mouse & Sharingan / Nexus Blue.
// Falls back cleanly to a crisp 2D canvas orb if WebGL or CDN is unavailable.
// =====================================================================
(async function initSapOrb() {
  const canvas = document.getElementById("sapOrb");
  if (!canvas) return;

  const prefersReduced = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  let targetMx = 0, targetMy = 0, mx = 0, my = 0;
  window.addEventListener("pointermove", (e) => {
    targetMx = (e.clientX / Math.max(window.innerWidth, 1)) * 2 - 1;
    targetMy = (e.clientY / Math.max(window.innerHeight, 1)) * 2 - 1;
  }, { passive: true });

  function isSharingan() {
    return document.documentElement.getAttribute("data-theme") === "sharingan";
  }

  try {
    const THREE = await import("https://cdn.jsdelivr.net/npm/three@0.170.0/build/three.module.js");
    const renderer = new THREE.WebGLRenderer({ canvas, alpha: true, antialias: true, powerPreference: "high-performance" });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    renderer.toneMapping = THREE.ACESFilmicToneMapping;
    renderer.toneMappingExposure = 1.18;

    const scene = new THREE.Scene();
    const camera = new THREE.PerspectiveCamera(36, 1, 0.1, 100);
    camera.position.set(0, 0, 6.2);

    function resize() {
      const box = canvas.parentElement.getBoundingClientRect();
      const s = Math.max(200, Math.floor(Math.min(box.width, box.height)));
      renderer.setSize(s, s, false);
    }
    resize();
    window.addEventListener("resize", resize);

    // Rich studio lighting for liquid chrome & glowing glass reflections
    scene.add(new THREE.AmbientLight(0xd9e9f5, 0.55));
    const keyLight = new THREE.DirectionalLight(0xffffff, 2.8);
    keyLight.position.set(4, 5, 5);
    scene.add(keyLight);

    const accentLight = new THREE.PointLight(0x80dbed, 16, 18);
    accentLight.position.set(-2.6, 1.8, 3.2);
    scene.add(accentLight);

    const rimLight = new THREE.PointLight(0x46cbff, 12, 16);
    rimLight.position.set(3.2, -2.2, 2.0);
    scene.add(rimLight);

    const topRim = new THREE.DirectionalLight(0xc8e4f7, 1.4);
    topRim.position.set(-3, 4, -4);
    scene.add(topRim);

    const group = new THREE.Group();
    scene.add(group);

    // 1. Dark brushed metallic inner sphere
    const baseGeo = new THREE.SphereGeometry(1.16, 64, 64);
    const baseMat = new THREE.MeshStandardMaterial({
      color: 0x2a3b4c,
      metalness: 0.78,
      roughness: 0.34,
    });
    const baseSphere = new THREE.Mesh(baseGeo, baseMat);
    group.add(baseSphere);

    // 2. Undulating liquid-energy glass overlay shell (displaced every frame!)
    const liquidGeo = new THREE.IcosahedronGeometry(1.25, 5);
    const origPos = Float32Array.from(liquidGeo.attributes.position.array);
    const liquidMat = new THREE.MeshPhysicalMaterial({
      color: 0x80dbed,
      emissive: 0x1b6d85,
      emissiveIntensity: 0.55,
      metalness: 0.25,
      roughness: 0.14,
      transmission: 0.12,
      clearcoat: 1.0,
      clearcoatRoughness: 0.08,
      transparent: true,
      opacity: 0.88,
    });
    const liquidMesh = new THREE.Mesh(liquidGeo, liquidMat);
    group.add(liquidMesh);

    // 3. Sculptural brushed-silver chrome ribbon wrapping around the sphere (TorusKnot)
    const ribbonGeo = new THREE.TorusKnotGeometry(1.36, 0.175, 180, 28, 2, 3);
    const ribbonMat = new THREE.MeshStandardMaterial({
      color: 0xd9e2ea,
      metalness: 0.96,
      roughness: 0.16,
    });
    const ribbon = new THREE.Mesh(ribbonGeo, ribbonMat);
    ribbon.rotation.set(0.5, 0.2, 0.3);
    group.add(ribbon);

    // 4. Two thin orbiting chrome + energy rings
    const ringMatA = new THREE.MeshStandardMaterial({ color: 0x80dbed, emissive: 0x46cbff, emissiveIntensity: 0.8, metalness: 0.7, roughness: 0.2 });
    const ringA = new THREE.Mesh(new THREE.TorusGeometry(2.05, 0.016, 16, 128), ringMatA);
    ringA.rotation.set(1.22, 0.35, 0.25);
    group.add(ringA);

    const ringMatB = new THREE.MeshStandardMaterial({ color: 0xcbd5e1, metalness: 0.95, roughness: 0.18 });
    const ringB = new THREE.Mesh(new THREE.TorusGeometry(2.24, 0.013, 16, 128), ringMatB);
    ringB.rotation.set(1.35, -0.45, -0.2);
    group.add(ringB);

    const blueCol = new THREE.Color(0x80dbed);
    const blueEm = new THREE.Color(0x186f88);
    const blueBase = new THREE.Color(0x283a4d);
    const redCol = new THREE.Color(0xff3b3f);
    const redEm = new THREE.Color(0x8f0d12);
    const redBase = new THREE.Color(0x3a1c1e);

    let time = 0;
    function render() {
      const red = isSharingan();
      mx += (targetMx - mx) * 0.05;
      my += (targetMy - my) * 0.05;
      if (!prefersReduced) time += red ? 0.016 : 0.011;

      // Live smooth color morph: Ice Cyan <-> Mangekyō Crimson
      liquidMat.color.lerp(red ? redCol : blueCol, 0.06);
      liquidMat.emissive.lerp(red ? redEm : blueEm, 0.06);
      baseMat.color.lerp(red ? redBase : blueBase, 0.06);
      accentLight.color.lerp(red ? redCol : blueCol, 0.06);
      rimLight.color.lerp(red ? redCol : blueCol, 0.06);
      ringMatA.color.lerp(red ? redCol : blueCol, 0.06);
      ringMatA.emissive.lerp(red ? redEm : blueEm, 0.06);

      // Organic liquid displacement waves
      if (!prefersReduced) {
        const pos = liquidGeo.attributes.position.array;
        for (let i = 0; i < pos.length; i += 3) {
          const ox = origPos[i], oy = origPos[i + 1], oz = origPos[i + 2];
          const wave = Math.sin(ox * 2.8 + time * 1.6) * Math.cos(oy * 2.6 - time * 1.2) * Math.sin(oz * 2.4 + time * 0.9);
          const scale = 0.96 + wave * 0.16;
          pos[i] = ox * scale;
          pos[i + 1] = oy * scale;
          pos[i + 2] = oz * scale;
        }
        liquidGeo.attributes.position.needsUpdate = true;
        liquidGeo.computeVertexNormals();
      }

      group.rotation.y = time * 0.28 + mx * 0.55;
      group.rotation.x = Math.sin(time * 0.2) * 0.14 + my * 0.35;
      ribbon.rotation.z = time * 0.18;
      ringA.rotation.z = time * 0.32;
      ringB.rotation.z = -time * 0.24;

      renderer.render(scene, camera);
      if (!prefersReduced) requestAnimationFrame(render);
    }
    requestAnimationFrame(render);
  } catch (err) {
    // Graceful 2D orbital orb fallback if WebGL or CDN is blocked
    console.warn("Three.js orb fallback active:", err);
    const ctx = canvas.getContext("2d");
    if (!ctx) return;
    canvas.width = 520; canvas.height = 520;
    let a = 0;
    const draw = () => {
      const red = isSharingan();
      ctx.clearRect(0, 0, 520, 520);
      const grad = ctx.createRadialGradient(210, 195, 25, 260, 260, 170);
      grad.addColorStop(0, red ? "#ff9294" : "#d8f8ff");
      grad.addColorStop(0.45, red ? "#ff3b3f" : "#80dbed");
      grad.addColorStop(1, red ? "#2b090b" : "#0b1a24");
      ctx.beginPath(); ctx.arc(260, 260, 150, 0, Math.PI * 2); ctx.fillStyle = grad; ctx.fill();
      ctx.strokeStyle = "rgba(220,235,245,0.6)"; ctx.lineWidth = 2;
      ctx.beginPath(); ctx.ellipse(260, 260, 225, 72, -0.35 + Math.sin(a) * 0.08, 0, Math.PI * 2); ctx.stroke();
      ctx.strokeStyle = red ? "rgba(255,59,63,0.75)" : "rgba(128,219,237,0.75)";
      ctx.beginPath(); ctx.ellipse(260, 260, 205, 58, 0.42 - Math.cos(a) * 0.08, 0, Math.PI * 2); ctx.stroke();
      a += 0.016;
      if (!prefersReduced) requestAnimationFrame(draw);
    };
    draw();
  }
})();
