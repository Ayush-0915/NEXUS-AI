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
  document.body.classList.remove("preview-open");
  stopAllModeAudio();
  if (modePreviewVideo) {
    try { modePreviewVideo.pause(); } catch {}
  }
  previewHideTimer = setTimeout(() => {
    modePreview.hidden = true;
  }, 170);
}

function playModePreview(mode) {
  if (!modePreview || !modePreviewVideo) {
    playModeSound(mode);
    return;
  }
  clearTimeout(previewHideTimer);
  stopAllModeAudio();
  document.body.classList.add("preview-open");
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
  blue: "assets/nexus-sculpture.jpg?v=20270101s",
  sharingan: "assets/nexus-sculpture-sharingan.jpg?v=20270101s",
};
function applyTheme(mode, syncShot = false) {
  const isRed = mode === "sharingan";
  if (isRed) document.documentElement.setAttribute("data-theme", "sharingan");
  else document.documentElement.removeAttribute("data-theme");
  if (themeLabel) themeLabel.textContent = isRed ? "Nexus Blue" : "Sharingan";
  if (themeColorMeta) themeColorMeta.setAttribute("content", isRed ? "#f5ebeb" : "#edf3f9");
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

// Preload alternate-mode sculptures & screenshots quietly during idle time so switching is 0 ms
const prewarmAssets = () => {
  [SCULPT_URLS.blue, SCULPT_URLS.sharingan, "assets/sharingan.jpg", "assets/cockpit.jpg"].forEach((src) => {
    const im = new Image();
    im.decoding = "async";
    im.src = src;
    if (im.decode) im.decode().catch(() => {});
  });
};
if ("requestIdleCallback" in window) requestIdleCallback(prewarmAssets, { timeout: 2000 });
else setTimeout(prewarmAssets, 900);

// Pre-warm the next mode video on first hover/touch of the toggle button
let warmedVideo = false;
const warmNextVideo = () => {
  if (warmedVideo || !modePreviewVideo) return;
  warmedVideo = true;
  const next = document.documentElement.getAttribute("data-theme") === "sharingan" ? "blue" : "sharingan";
  if (!modePreviewVideo.getAttribute("src")) {
    modePreviewVideo.setAttribute("src", MODE_VIDEO_URLS[next]);
    modePreviewVideo.preload = "auto";
    modePreviewVideo.load();
  }
};
themeBtn?.addEventListener("pointerenter", warmNextVideo, { once: true, passive: true });
themeBtn?.addEventListener("touchstart", warmNextVideo, { once: true, passive: true });

themeBtn?.addEventListener("click", () => {
  const next = document.documentElement.getAttribute("data-theme") === "sharingan" ? "blue" : "sharingan";
  // Pause heavy animations & open preview first, then flip theme cleanly next frame to prevent drops
  document.body.classList.add("preview-open");
  playModePreview(next);
  requestAnimationFrame(() => applyTheme(next, true));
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
// Lightweight Scroll Progress Beam + Active Nav Pill Scroll-Spy
// =====================================================================
(function initScrollBeamAndSpy() {
  const scrollBeam = document.getElementById("scrollBeam");
  const navItems = [...document.querySelectorAll('#navLinks a[href^="#"]:not(.pill-brand):not(.nav-mobile-cta)')];
  const spyTargets = [
    { id: "how", link: navItems.find((a) => a.getAttribute("href") === "#how") },
    { id: "showcase", link: navItems.find((a) => a.getAttribute("href") === "#showcase") },
    { id: "features", link: navItems.find((a) => a.getAttribute("href") === "#features") },
    { id: "setup", link: navItems.find((a) => a.getAttribute("href") === "#setup") },
    { id: "early-access", link: navItems.find((a) => a.getAttribute("href") === "#contact") },
  ].map((s) => ({ ...s, el: document.getElementById(s.id) })).filter((s) => s.el && s.link);

  function setActive(link) {
    navItems.forEach((a) => {
      const on = a === link;
      a.classList.toggle("active", on);
      if (on) a.setAttribute("aria-current", "location");
      else a.removeAttribute("aria-current");
    });
  }

  let raf = 0;
  function updateOnScroll() {
    raf = 0;
    const y = window.scrollY;
    const max = Math.max(1, document.documentElement.scrollHeight - window.innerHeight);
    if (scrollBeam) {
      const prog = Math.min(1, Math.max(0, y / max));
      scrollBeam.style.width = (prog * 100).toFixed(2) + "%";
    }
    if (!spyTargets.length) return;
    // Clear highlight when back at hero top
    if (y < Math.max(160, spyTargets[0].el.offsetTop - 220)) {
      setActive(null);
      return;
    }
    // Always highlight Contact at very bottom of page
    if (y + window.innerHeight >= document.documentElement.scrollHeight - 48) {
      setActive(spyTargets[spyTargets.length - 1].link);
      return;
    }
    const probe = y + Math.min(window.innerHeight * 0.32, 240);
    let current = spyTargets[0].link;
    for (const s of spyTargets) {
      if (s.el.offsetTop <= probe) current = s.link;
    }
    setActive(current);
  }

  window.addEventListener("scroll", () => {
    if (!raf) raf = requestAnimationFrame(updateOnScroll);
  }, { passive: true });
  window.addEventListener("resize", () => {
    if (!raf) raf = requestAnimationFrame(updateOnScroll);
  }, { passive: true });

  // Instant visual highlight on click
  navItems.forEach((a) => {
    a.addEventListener("click", () => setActive(a));
  });
  document.querySelector(".pill-brand")?.addEventListener("click", () => setActive(null));
  document.querySelector(".nav-mobile-brand")?.addEventListener("click", () => setActive(null));

  updateOnScroll();
})();

// =====================================================================
// Lightweight rAF-throttled 3D Pointer Tilt on Cards (desktop only)
// =====================================================================
(function initTilt3D() {
  if (!window.matchMedia("(pointer: fine)").matches || window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
  const targets = document.querySelectorAll(".card, .pipe-step, .contact-card, .form-card, .spot-media .spot-img-btn, .code-showcase");
  targets.forEach((el) => {
    el.classList.add("tilt-3d");
    const strength = el.classList.contains("card") || el.classList.contains("pipe-step") ? 5.0 : 3.0;
    let raf = 0, lastE = null;
    el.addEventListener("pointermove", (e) => {
      lastE = e;
      if (raf) return;
      raf = requestAnimationFrame(() => {
        raf = 0;
        if (!lastE) return;
        const r = el.getBoundingClientRect();
        const px = (lastE.clientX - r.left) / Math.max(r.width, 1);
        const py = (lastE.clientY - r.top) / Math.max(r.height, 1);
        const rx = (0.5 - py) * strength * 2;
        const ry = (px - 0.5) * strength * 2;
        el.style.setProperty("--mx", `${(px * 100).toFixed(1)}%`);
        el.style.setProperty("--my", `${(py * 100).toFixed(1)}%`);
        el.style.setProperty("--glare", "1");
        el.style.transform = `perspective(920px) rotateX(${rx.toFixed(2)}deg) rotateY(${ry.toFixed(2)}deg)`;
      });
    }, { passive: true });
    el.addEventListener("pointerleave", () => {
      if (raf) { cancelAnimationFrame(raf); raf = 0; }
      lastE = null;
      el.style.setProperty("--glare", "0");
      el.style.transform = "";
    });
  });
})();

// =====================================================================
// rAF-throttled Subtle Mouse Parallax on the Studio Sculpture (#sfSculpt)
// Uses CSS custom properties (--sx / --sy) composed with individual `translate`
// so it never collides with the continuous 3D `transform` keyframe animation
// or breaks `mix-blend-mode: multiply`.
// =====================================================================
(function initSculptTilt() {
  const img = document.getElementById("sfSculpt");
  if (!img || !window.matchMedia("(pointer: fine)").matches || window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
  const hero = img.closest(".sf-hero") || document;
  let raf = 0, lastE = null;
  hero.addEventListener("pointermove", (e) => {
    lastE = e;
    if (raf) return;
    raf = requestAnimationFrame(() => {
      raf = 0;
      if (!lastE) return;
      const r = hero.getBoundingClientRect();
      const px = (lastE.clientX - r.left) / Math.max(r.width, 1) - 0.5;
      const py = (lastE.clientY - r.top) / Math.max(r.height, 1) - 0.5;
      img.style.setProperty("--sx", `${(px * 26).toFixed(1)}px`);
      img.style.setProperty("--sy", `${(py * 18).toFixed(1)}px`);
    });
  }, { passive: true });
  hero.addEventListener("pointerleave", () => {
    if (raf) { cancelAnimationFrame(raf); raf = 0; }
    lastE = null;
    img.style.setProperty("--sx", "0px");
    img.style.setProperty("--sy", "0px");
  });
})();

// =====================================================================
// Nexus Animated Custom Cursor (Geometric Pointer + Comet Trail +
// Lock-On Reticle + Click Shockwave Ripple). Auto-sleeps at 0% CPU when idle.
// =====================================================================
(function initNexusCursor() {
  if (
    !window.matchMedia("(hover: hover) and (pointer: fine)").matches ||
    window.matchMedia("(prefers-reduced-motion: reduce)").matches
  ) return;

  const cursor = document.getElementById("nxCursor");
  const trailWrap = document.getElementById("nxTrail");
  if (!cursor || !trailWrap) return;

  const dots = [...trailWrap.querySelectorAll("i")];
  const pts = dots.map(() => ({ x: -100, y: -100 }));
  document.documentElement.classList.add("nx-has-cursor");

  let mx = -100, my = -100;
  let tilt = 0, lastMx = -100;
  let shown = false;
  let raf = 0;

  const INTERACTIVE = "a, button, [role='tab'], .chip, .interest, .stage-img-btn, .spot-img-btn, .sf-circle-cta, .card";
  const TEXT_INPUT = "input, textarea, select";

  function tick() {
    let moving = false;
    // Slight velocity-based pointer tilt for organic feel
    const vx = Math.max(-18, Math.min(18, mx - lastMx));
    lastMx += (mx - lastMx) * 0.25;
    tilt += (vx * 1.1 - tilt) * 0.22;
    cursor.style.transform = `translate3d(${mx}px, ${my}px, 0) rotate(${tilt.toFixed(1)}deg)`;
    if (Math.abs(tilt) > 0.25 || Math.abs(mx - lastMx) > 0.25) moving = true;

    let leadX = mx, leadY = my;
    for (let i = 0; i < pts.length; i++) {
      const p = pts[i];
      const ease = 0.34 - i * 0.032;
      p.x += (leadX - p.x) * ease;
      p.y += (leadY - p.y) * ease;
      const dist = Math.hypot(leadX - p.x, leadY - p.y);
      if (dist > 0.45) moving = true;
      const alpha = shown ? Math.min(0.85, (1 - i / pts.length) * 0.72 * Math.min(1, dist / 6 + 0.06)) : 0;
      dots[i].style.transform = `translate3d(${p.x.toFixed(1)}px, ${p.y.toFixed(1)}px, 0)`;
      dots[i].style.opacity = alpha.toFixed(2);
      leadX = p.x;
      leadY = p.y;
    }

    if (moving && shown) {
      raf = requestAnimationFrame(tick);
    } else {
      tilt = 0;
      cursor.style.transform = `translate3d(${mx}px, ${my}px, 0) rotate(0deg)`;
      dots.forEach((d) => { d.style.opacity = "0"; });
      raf = 0;
    }
  }

  window.addEventListener("pointermove", (e) => {
    mx = e.clientX;
    my = e.clientY;
    if (!shown) {
      shown = true;
      lastMx = mx;
      pts.forEach((p) => { p.x = mx; p.y = my; });
      cursor.classList.add("visible");
    }
    const t = e.target;
    const onText = t && t.closest && t.closest(TEXT_INPUT);
    const isHover = !onText && t && t.closest && t.closest(INTERACTIVE);
    cursor.classList.toggle("on-text", Boolean(onText));
    cursor.classList.toggle("is-hover", Boolean(isHover));
    if (!raf) raf = requestAnimationFrame(tick);
  }, { passive: true });

  window.addEventListener("pointerdown", (e) => {
    cursor.classList.add("is-down");
    const rip = document.createElement("span");
    rip.className = "nx-ripple";
    rip.style.setProperty("--rx", `${e.clientX}px`);
    rip.style.setProperty("--ry", `${e.clientY}px`);
    document.body.appendChild(rip);
    rip.addEventListener("animationend", () => rip.remove(), { once: true });
    setTimeout(() => rip.remove(), 500);
  }, { passive: true });

  window.addEventListener("pointerup", () => cursor.classList.remove("is-down"), { passive: true });
  document.addEventListener("pointerleave", () => {
    shown = false;
    cursor.classList.remove("visible", "is-hover", "is-down", "on-text");
    dots.forEach((d) => { d.style.opacity = "0"; });
  });
})();
