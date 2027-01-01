<div align="center">

# Nexus AI

**A local-first personal AI assistant for Windows — voice automation, coding & bug checks, college PDF tutor, and auto-saved chat.**

*Developed by **Ayushh***

[![Release](https://img.shields.io/github/v/release/Ayush-0915/NEXUS-AI?style=flat-square&color=80DBED&labelColor=0D1117)](https://github.com/Ayush-0915/NEXUS-AI/releases/latest)
[![Build](https://img.shields.io/github/actions/workflow/status/Ayush-0915/NEXUS-AI/build.yml?style=flat-square&labelColor=0D1117)](https://github.com/Ayush-0915/NEXUS-AI/actions/workflows/build.yml)
[![Licence: MIT](https://img.shields.io/badge/licence-MIT-8CD6A8?style=flat-square&labelColor=0D1117)](LICENSE)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-3CC8FF?style=flat-square&labelColor=0D1117)
![.NET 10](https://img.shields.io/badge/.NET-10-80DBED?style=flat-square&labelColor=0D1117)

**[Download v1.0.0 Installer](https://github.com/Ayush-0915/NEXUS-AI/releases/latest)** · **[Live Website](https://ayush-0915.github.io/NEXUS-AI/)** · **[Features](#what-nexus-ai-can-do)** · **[Setup](#install)** · **[Shortcuts](#keyboard-shortcuts)** · **[Agensi Skill](https://agensi.io/skills/build-a-windows-voice-ai-assistant)** · **[Contact](#contact)**

<br />

<img src="docs/images/cockpit.jpg" alt="Nexus AI live blue glass cockpit" width="100%" />

</div>

---

Nexus AI sits neatly over your Windows desktop as a translucent HUD cockpit. Talk to it hands-free in **English, Hindi, or Hinglish**, or type anytime inside the built-in **Chat** window. It saves every conversation locally on your PC, lets you upload PDFs or source code files, writes and checks code for bugs, connects to your daily apps, and asks before doing anything risky.

It is **free, open source, and has zero telemetry**. You bring your own AI key (free tiers like **Groq** work great with zero GPU) or run models offline on **NVIDIA (CUDA)**, **AMD / Intel / Intel MacBook Boot Camp (Vulkan + CPU)**, and **low-end PCs** (`1.1 GB` Qwen 2.5 1.5B + `82 MB` CPU Whisper Base).

---

## Live Screenshots

| Crimson Mangekyō Sharingan | Chat & Study Files (Local History) |
|:---:|:---:|
| <img src="docs/images/sharingan.jpg" alt="Nexus AI Mangekyō Sharingan mode" width="100%" /> | <img src="docs/images/chat.jpg" alt="Nexus AI Chat and Study Files window" width="100%" /> |

| Connected Daily Apps | Deep Focus (MIT-Licensed Gold Eye) |
|:---:|:---:|
| <img src="docs/images/connections.jpg" alt="Nexus AI connected Gmail, Calendar, Drive, YouTube, and GitHub" width="100%" /> | <img src="docs/images/deep-focus.jpg" alt="Nexus AI original gold deep-focus eye" width="100%" /> |

---

## What Nexus AI Can Do

### 🚀 Universal Hardware & Zero-Effort First Run (`v1.0.0`)
- **Works on ANY Windows 10/11 PC:** NVIDIA (`CUDA`), **AMD Radeon / Intel Arc & Iris / Intel MacBook Pro Boot Camp** (`Vulkan 30 MB` + `OpenBLAS CPU 22 MB`), and **CPU-only / non-GPU laptops**.
- **Guided first-run setup wizard:** Auto-opens on first launch (`2.2 s`). Paste one free **Groq** key (recommended for all laptops — zero GPU needed) or **Google Gemini** key with a visible **Save** button + `Enter`, auto-inspects your GPU & VC++ runtime, recommends the right offline pack in 1 click, and finishes with **`Check & Launch HUD`**.
- **Low-end offline AI (`mind.tiny`, `1.1 GB`):** Official `Qwen2.5-1.5B-Instruct-Q4_K_M.gguf` (`4096` context, `-fa auto`, `-ngl 0` CPU mode) running smoothly alongside cloud API keys as automatic offline backup.
- **Lightweight `82 MB` CPU voice recognizer:** Official `ggml-base-q5_1.bin` (`60 MB`) + OpenBLAS (`22 MB`), visible right in **Settings → Voice** with live status & 1-click download.
- **Free `GroqWhisper` cloud voice hearing:** Automatic `whisper-large-v3-turbo` fallback for English, Hindi & Hinglish when no Gemini key and no local Whisper pack are installed.
- **Reliable voice & diagnostics:** `500 ms` speaker-echo tail guard, no noise cancellation while thinking, instant Gemini session cleanup on key removal, `gemini-2.5-flash` + `404`/`429` auto-fallback, `gemini-live-1` first, `startup-error.txt`, **Network check**, and **Copy diagnostic report** (never includes API keys).
- *Compatibility note:* Apple Silicon MacBooks (`M1/M2/M3/M4`) require Windows 11 ARM via Parallels/VM (the `.exe` uses Windows-only `WPF`, `Direct3D 11`, `Win32`, `Shell32`, and `DPAPI` APIs).

### ✨ Siri-Style Windows Experience
- **Ambient edge glow + compact status pill:** When the full cockpit is closed, listening/thinking/speaking pulses softly around all 4 monitor edges (Ice Cyan or Sharingan Crimson) with a non-blocking top-right status pill.
- **On-screen selection actions (+ inline replace):** Highlight text in any app and say **“explain this”**, **“summarize this”**, **“fix this”**, **“translate this to Hindi”**, or **“fix this and replace”**. Restores your previous clipboard text afterward and blocks secrets automatically.
- **Focus modes:** **“study mode”**, **“coding mode”**, **“chill mode”**, **“focus mode”** (custom durations like *“for 30 minutes”*) adjust brightness, volume, Do Not Disturb, VS Code, GitHub streak, and timers in one phrase. Say **“normal mode”** to restore.
- **Explain Screen Error (OCR):** **“what's the error on my screen?”** scans the active window offline via Windows OCR, extracts error/stack-trace lines, blocks secrets, and pinpoints the root cause & fix.
- **Active Web Page Summarizer:** **“summarize this page”** grabs the active browser tab URL (SSRF-protected, with offline OCR fallback) and returns a crisp summary.
- **Screenshot OCR Search:** **“find my screenshot with error code”** searches recent images in `Pictures\Screenshots\` using offline Windows OCR cached in SQLite (`shot_ocr`) for instant repeat lookups.
- **Multi-turn follow-ups & chaining:** **“copy that”**, **“save that answer”**, **“repeat that”**, **“say that in Hindi”**, plus chained commands like *“dim the screen and check my github streak”*.
- **Instant offline & live utilities:** Exact **math**, **unit conversions** (*“15 km in miles”*, *“convert 72 F to C”*, *“2.5 gb to mb”*), **world clock** (*“time in Tokyo”*), and **live currency converter** (*“50 USD in INR”*, 6-hour local cache).

### 🎙️ Hands-Free Voice Automation
- **Strict English / Hindi / Hinglish lock:** Prevents Gemini Live from drifting into unrelated languages on short/noisy clips and filters foreign mis-transcriptions out of recent context.
- **Wake up by name or word:** Offline `sherpa-onnx` keyword spotting listens locally on your PC for **“Hey Nexus”**, **“Nexus”**, or **“listen”**. Zero audio leaves your PC before a trigger.
- **Pause with “wait”:** Say **“wait”**, **“wait a second”**, **“hold on”**, **“pause listening”**, or **“mute mic”** (also Hindi/Hinglish like *“thoda ruko”*, *“ek second”*, *“माइक म्यूट करो”*). Nexus immediately stops cloud streaming and waits locally until you say **“listen”**, **“Hey Nexus”**, or **“Nexus”** (or closes the mic completely if wake word is off).
- **Automate Windows without touching the mouse:** Open desktop apps, search YouTube directly, snap/minimize/close windows, adjust volume, skip media, inspect screen elements and click buttons, set timers/reminders, and answer live **battery, RAM, CPU, GPU temp/VRAM, disk storage, and exact local time** questions.
- **Smart voice fallback chain:**
  1. **Gemini Live** (`Charon` — natural real-time voice)
  2. **Microsoft Edge Neural TTS** (`en-IN-PrabhatNeural` & `hi-IN-MadhurNeural` — free fallback supporting English, Hindi & Hinglish!)
  3. **Kokoro** (offline local voice)
  4. **Windows SAPI** (emergency fallback)

### 💻 Coding & Bug-Finding Assistant
- **Write programs:** Ask Nexus to write a program (Python, C#, JavaScript, TypeScript, HTML, CSS, C/C++, Java, Go, Rust, SQL, PowerShell, etc.). Clean source files save directly into **`Documents\Nexus Code\`** and are checked automatically.
- **Read & debug code (`code_read` + `code_check`):** Reads source files with **1-indexed line numbers** and runs fast, **non-executing** checks:
  - `.py` → Python `ast.parse` (exact `SyntaxError` line)
  - `.js` / `.mjs` / `.cjs` → `node --check`
  - `.json` → `JsonDocument.Parse` (exact line & position)
  - `.xml` / `.xaml` / `.csproj` → `XDocument.Load` (exact line & column)
  - `.cs`, `.java`, `.c`, `.cpp`, `.ts`, `.go`, `.rs`, `.sql`, `.ps1`, `.sh`, `.css`, etc. → balanced bracket/brace/paren & unclosed comment/string check
- **Safe by default:** Never executes untrusted code and blocks secret/credential files (`.env`, `*.key`, `*.pem`, `credentials.json`).

### 📚 Personal Teacher & PDF Study Buddy
- Attach or ask about **college assignments, exam papers, syllabus notes, or scanned PDFs** (`.pdf`, `.txt`, `.md`, `.csv`).
- Built-in multi-page offline **Windows OCR** reads scanned PDFs in chunks and explains concepts step by step, summarizes key formulas & exam answers, quizzes you one question at a time, and remembers weak topics in English, Hindi, or Hinglish.

### 💬 Auto-Saved Chat History & File Upload
- **100% local auto-save:** Every voice and typed conversation persists automatically in SQLite (`data\nexus.db`) across restarts.
- **Built-in `Chat` window** (click **`Chat`** on the dock):
  - Copy any message easily and search across past conversations.
  - **`Load older messages`** pages back through up to **2,000** messages right inside Chat.
  - **`Save chat`** exports your **entire** matching history (no row cap) to **Markdown (`.md`)** or **plain text (`.txt`)**.
  - **`Attach file`** uploads PDFs, notes, or source code files straight into the conversation and automatically runs study/bug-check prompts.
  - **`Voice: On / Off`** toggle for silent reading or spoken replies.

### 🔗 Connected Daily Apps, PC Controls & In-App Updates
- **PC controls with Undo:** Laptop **screen brightness** (WMI, with undo), **per-app volume mixer** (*“mute Chrome”*, *“set Spotify volume to 25”*), **Windows Dark / Light mode toggle** + quick `ms-settings:` opens (Wi-Fi, Bluetooth, Night Light, Display, Sound, Battery), **empty Recycle Bin** (item count & MB freed), and **smart clipboard** with secret guard (blocks API keys, passwords & card numbers).
- **Integrations:** Connect **Gmail**, **Google Calendar**, **Google Drive**, **YouTube**, and **GitHub** (including exact live **GitHub streak** via GraphQL + private commits and public HTML fallback), plus optional **Google Sheets** and **Phone** sync.
- **In-app HUD updater:** Click **`Updates`** on the bottom dock to check GitHub Releases, verify **`SHA256.txt`**, and install new versions silently right inside the app.
- **Persistent memory & past-chat recall:** Remembers lasting facts across English, Hindi (Devanagari), and Hinglish spellings, and searches past turns with `conversation_search`.
- **Quiet Windows auto-start:** Starts neatly on sign-in with `--quiet-start --rest` (toggle in **Settings → Behaviour → Start with Windows**).
- **Dual HUD modes:** Switch live between **Nexus Ice Blue**, **Mangekyō Sharingan** (crimson), and **Deep Focus** (original MIT-licensed gold eye).

---

## Install

1. Download **`NexusAI-Setup-1.0.0.exe`** (or the portable **`NexusAI-1.0.0-win-x64.zip`**) from the [latest GitHub release](https://github.com/Ayush-0915/NEXUS-AI/releases/latest).
   - Requires **64-bit Windows 10 (2004+) or Windows 11**, ~300 MB disk space, no administrator rights needed.
2. Because the installer isn't EV code-signed, Windows SmartScreen may show *"Windows protected your PC"*. Verify the SHA-256 against `SHA256.txt` on the release page first, then click **More info → Run anyway**:
   ```powershell
   Get-FileHash .\NexusAI-Setup-1.0.0.exe
   ```
3. Launch Nexus AI and paste one AI key on the first screen (see below).

<p align="center">
  <img src="docs/images/first-steps.jpg" alt="Nexus AI first-run setup window" width="680" />
</p>

> To uninstall: **Windows Settings → Apps → Nexus AI**. Your local data is kept unless you choose to remove it.

---

## Connect an AI Provider

Open **Settings → AI** (type `settings` or click **Controls** on the dock) and paste any one key:

| Provider | Where to get a key | Notes |
|---|---|---|
| **Google Gemini** | https://aistudio.google.com/apikey | Free tier available; also powers **Gemini Live** voice |
| **Groq** | https://console.groq.com/keys | Fast free tier available |
| **OpenRouter** | https://openrouter.ai/settings/keys | Free & paid models |
| **OpenAI (ChatGPT)** | https://platform.openai.com/api-keys | Pay per use |
| **Anthropic (Claude)** | https://platform.claude.com/settings/keys | Pay per use |
| **Local / Custom** | Ollama, LM Studio, or OpenAI-compatible URL | Runs fully on your PC |

Keys are encrypted with **Windows DPAPI** for your account only. Never share keys in screenshots, videos, or commits.

**Offline mode:** Open **Settings → Offline** to download local speech recognition, Kokoro voice, and a local AI model (offline AI/ASR require an NVIDIA GPU and the [Microsoft Visual C++ x64 runtime](https://aka.ms/vs/17/release/vc_redist.x64.exe)).

---

## Keyboard Shortcuts

| Shortcut | Action |
|---|---|
| `Ctrl+Alt+V` | Talk / stop listening (also unmutes after `"wait"`) |
| `Ctrl+Alt+Space` | Type a command (`Ctrl+Alt+I` fallback if taken) |
| `Ctrl+Alt+H` | Open or close the glass cockpit |
| `Ctrl+Alt+X` | Dismiss overlay and stop speaking |
| `Ctrl+Alt+Y` / `N` | Approve or decline a permission prompt |
| `Ctrl+Alt+End` | Emergency stop (type `resume` to continue) |

### Things to Try
- *"Hey Nexus, what's my RAM, battery, and storage right now?"*
- *"Study mode"* → brightness 55%, volume 20%, DND, 45m timer · *"Normal mode"* to restore
- *"Explain this"* / *"Fix this and replace"* (with text highlighted in any app)
- *"What's the error on my screen?"* · *"Summarize this page"*
- *"Find my screenshot with error code"*
- *"50 USD in INR"* · *"15 km in miles"* · *"Time in Tokyo"*
- *"Mute Chrome"* · *"Set brightness to 60"* · *"Turn on dark mode"*
- *"Empty my recycle bin"* · *"Check my GitHub streak"*
- *"Read my clipboard"* (blocks secrets automatically!)
- *"Wait"* → pauses locally · *"Listen"* → wakes right back up
- *"Check calc.py and find the bug"* (or attach any code file in **Chat**)
- *"Teach me unit-3-notes.pdf step by step and quiz me"*
- *"Copy that"* · *"Say that in Hindi"*

---

## Privacy & Safety

- **Local-first storage:** Memory, saved chat history, tasks, and encrypted keys stay on your PC (`%LOCALAPPDATA%\NexusAI` for installed builds, `data\` for source builds).
- **Guardian permission gate:** Risky or irreversible actions wait for explicit approval (`Ctrl+Alt+Y / N`), and every action is logged in a local ledger.
- **No account, no analytics, no telemetry.** See [docs/SECURITY.md](docs/SECURITY.md) for full details.

---

## Showcase Website

Live at **[ayush-0915.github.io/NEXUS-AI](https://ayush-0915.github.io/NEXUS-AI/)** (source in [`website/`](website/)) — featuring the obsidian-black + Ice Cyan HUD theme, a live **Sharingan / Nexus Blue** mode toggle with real pure-black recorded transition clips & synced audio, interactive command preview, setup guide, contact card, and early-access pre-registration form.

```powershell
cd website
python -m http.server 8080
```

## Agensi Marketplace Skill

Build your own private Windows voice AI assistant with our published, security-approved agent skill:
**[Build a Windows Voice AI Assistant](https://agensi.io/skills/build-a-windows-voice-ai-assistant)** on Agensi.

---

## Build From Source

Requires Windows 10/11, the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), and [Git for Windows](https://git-scm.com/download/win).

```bash
git clone https://github.com/Ayush-0915/NEXUS-AI.git
cd NEXUS-AI
bash scripts/get-models.sh small   # small offline voice models (~20 MB)
./run.sh                           # builds and starts Nexus AI
./test.sh                          # runs the test suite
```

For the optional free Microsoft Edge Neural TTS fallback voice:
```powershell
python -m venv .venv
.\.venv\Scripts\pip install -r scripts\requirements-voice.txt
```

To build the installer and portable ZIP:
```powershell
./scripts/package.ps1
```

More docs: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) · [docs/INTEGRATIONS.md](docs/INTEGRATIONS.md) · [CHANGELOG.md](CHANGELOG.md) · [CONTRIBUTING.md](CONTRIBUTING.md)

---

## Known Limits

- Primarily developed and tested on Windows 11 (64-bit). Windows 10 is supported by code; bug reports are welcome.
- Offline AI and Whisper speech recognition require an NVIDIA GPU.
- FFmpeg is required for Edge Neural TTS playback, silence cutting, and subtitles.
- Pressing UI buttons in third-party apps works best on standard desktop apps and can occasionally miss custom-drawn controls.

---

## Contact

- **Developer:** Ayush Singh (**Ayushh**)
- **GitHub:** [@Ayush-0915](https://github.com/Ayush-0915)
- **Email:** [ayushofficaluse@gmail.com](mailto:ayushofficaluse@gmail.com)
- **Website:** [ayush-0915.github.io/NEXUS-AI](https://ayush-0915.github.io/NEXUS-AI/)
- **Agensi Skill:** [Build a Windows Voice AI Assistant](https://agensi.io/skills/build-a-windows-voice-ai-assistant)
- **Releases:** [github.com/Ayush-0915/NEXUS-AI/releases/latest](https://github.com/Ayush-0915/NEXUS-AI/releases/latest)

Security issues can be reported privately via [`.github/SECURITY.md`](.github/SECURITY.md).

---

## Licence & Attribution

Licensed under the **[MIT License](LICENSE)**.

Nexus AI is based on [techgptoffical/ITACHI](https://github.com/techgptoffical/ITACHI) (MIT License). Third-party notices are in [docs/THIRD_PARTY_LICENSES.md](docs/THIRD_PARTY_LICENSES.md). The optional Sharingan name and eye design reference an existing character and are **not** covered by the MIT License — read [NOTICE.md](NOTICE.md) before reusing them. The original **Deep Focus** eye design (selectable in **Settings → Behaviour**) is covered by the MIT License.
