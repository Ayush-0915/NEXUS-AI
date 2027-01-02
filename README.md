<div align="center">

# Nexus AI

**A local-first personal AI assistant for Windows, with voice control, coding help, a PDF study tutor and a permission system for every action.**

English · Hindi · Hinglish

[![Release](https://img.shields.io/github/v/release/Ayush-0915/NEXUS-AI?style=flat-square)](https://github.com/Ayush-0915/NEXUS-AI/releases/latest)
[![Build](https://img.shields.io/github/actions/workflow/status/Ayush-0915/NEXUS-AI/build.yml?style=flat-square)](https://github.com/Ayush-0915/NEXUS-AI/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-green?style=flat-square)](LICENSE)
![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-blue?style=flat-square)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?style=flat-square)

[**Download**](https://github.com/Ayush-0915/NEXUS-AI/releases/latest) · [**Website**](https://ayush-0915.github.io/NEXUS-AI/) · [Features](#features) · [Workflow](#workflow) · [Architecture](#architecture) · [Build](#build-from-source)

<img src="docs/images/cockpit.jpg" alt="Nexus AI cockpit" width="100%" />

</div>

> Nexus AI is built on [ITACHI](https://github.com/techgptoffical/ITACHI) (MIT License) and extended by [Ayush Singh](https://github.com/Ayush-0915).

## Overview

Nexus AI is a translucent HUD that sits over your Windows desktop. Talk to it or type, and it can operate apps, answer questions about your screen, review code, teach from your documents and plan your day.

- **Local-first.** Memory, chat history and encrypted keys stay on your PC.
- **Bring your own model.** Use Gemini, Groq, OpenRouter, OpenAI, Anthropic, any OpenAI-compatible server, or an offline model.
- **Permission-gated.** Risky actions wait for your approval and are logged.
- **No account and no telemetry.**

## Features

| Area | What you get |
|---|---|
| **Voice** | Offline wake word ("Hey Nexus"), real-time conversation with Gemini Live, fallbacks to other voices, "wait" and "listen" to pause and resume |
| **Desktop control** | Open apps, manage windows, volume, brightness, media, timers and reminders |
| **Screen awareness** | Explain or fix selected text, read on-screen errors with OCR, summarize web pages, search screenshots |
| **Coding** | Generates programs and checks source files for syntax errors without running them |
| **Study tutor** | Reads PDFs (including scanned ones), explains step by step and quizzes you |
| **Memory and chat** | Searchable local history, Markdown and text export, recall across languages |
| **Integrations** | Gmail, Google Calendar, Drive, Sheets, YouTube, GitHub and phone sync |
| **Focus modes** | Study, coding, chill and focus presets, restored with "normal mode" |

## Screenshots

| Chat and study files | Connected apps |
|:---:|:---:|
| <img src="docs/images/chat.jpg" alt="Chat window" width="100%" /> | <img src="docs/images/connections.jpg" alt="Connected apps" width="100%" /> |
| **Deep Focus mode** | **Sharingan mode** |
| <img src="docs/images/deep-focus.jpg" alt="Deep Focus mode" width="100%" /> | <img src="docs/images/sharingan.jpg" alt="Sharingan mode" width="100%" /> |

## Getting Started

**Requirements:** 64-bit Windows 10 (version 2004 or later) or Windows 11. No administrator rights needed.

1. Download the installer or portable ZIP from the [latest release](https://github.com/Ayush-0915/NEXUS-AI/releases/latest).
2. The installer is not code-signed, so SmartScreen may warn you. Compare the hash with `SHA256.txt` on the release page, then choose **More info → Run anyway**.
   ```powershell
   Get-FileHash .\NexusAI-Setup-1.0.0.exe
   ```
3. Launch Nexus AI and follow the setup wizard. A free [Groq](https://console.groq.com/keys) or [Gemini](https://aistudio.google.com/apikey) key is the quickest start.

### Offline mode

Download local models from **Settings → Offline**.

| Hardware | Runtime | Local model options |
|---|---|---|
| NVIDIA GPU | CUDA | Gemma 4 12B, Whisper large-v3-turbo |
| AMD or Intel GPU | Vulkan | Qwen 2.5 1.5B, Whisper Base (CPU) |
| CPU only | CPU | Qwen 2.5 1.5B, Whisper Base |

## Usage

| Shortcut | Action |
|---|---|
| `Ctrl+Alt+V` | Talk or stop listening |
| `Ctrl+Alt+Space` | Type a command (fallback: `Ctrl+Alt+I`) |
| `Ctrl+Alt+H` | Open or close the cockpit |
| `Ctrl+Alt+X` | Dismiss and stop speaking |
| `Ctrl+Alt+Y` / `N` | Approve or decline an action |
| `Ctrl+Alt+End` | Emergency stop (type `resume` to continue) |

Try saying:

- "What's the error on my screen?"
- "Study mode"
- "Explain this" (with text selected)
- "Check calc.py and find the bug"
- "Teach me unit-3-notes.pdf and quiz me"

## Workflow

### 1. End-to-end request flow

```mermaid
flowchart TD
    A["Voice, typed text, phone or timer"] --> B["Router: split multiple requests"]
    B --> C{"Known command or saved workflow?"}
    C -->|Yes| D["Fast path, no model needed"]
    C -->|No| E["Local or cloud model picks tools"]
    D --> F{"Guardian check"}
    E --> F
    F -->|Allow| H["Run the action"]
    F -->|Ask| G["You approve or decline"]
    F -->|Deny| K["Explain why"]
    G -->|Approve| H
    G -->|Decline| K
    H --> I["Log and verify the result"]
    I --> J["Show and speak the answer"]
    K --> J
```

### 2. Voice flow

```mermaid
flowchart TD
    A["Wake word or Ctrl+Alt+V"] --> B{"Gemini Live available?"}
    B -->|Yes| C["Real-time conversation with Gemini Live"]
    B -->|No| D["Speech to text: local Whisper, else Groq Whisper"]
    D --> E["Assistant handles the request"]
    E --> F["Text to speech: Edge, then Kokoro, then Windows voice"]
    C --> G["Reply, then keep listening"]
    F --> G
```

Both paths use the same tools and the same permission rules.

### 3. Permission flow

| Risk level | Examples | What happens |
|---|---|---|
| Read | Read mail, calendar or screen | Allowed |
| Reversible | Open an app, change volume | Allowed, unless observer mode requires approval |
| Consequential | Click in an app, change the calendar | Needs approval, unless you asked directly or gave standing permission |
| Irreversible | Send email, delete files, run a command | Needs approval every time |

- Text from emails, web pages or screenshots cannot trigger changes by itself.
- An approval covers only the exact action shown, works once and expires after 10 minutes.
- `Ctrl+Alt+End` stops running actions and cancels pending approvals.

## Architecture

Separate Windows processes communicate over a named pipe restricted to your account.

| Component | Role |
|---|---|
| `NexusAI.Spatial` | Cockpit UI, shortcuts and sound (Direct3D 11) |
| `NexusAI.Service` | Models, voice, memory, tools and integrations |
| `NexusAI.Core` | Intent routing, planning, storage and the Guardian |
| `NexusAI.Hands` | Windows UI Automation and OCR |
| `NexusAI.Control` | Settings, setup and chat windows |
| `NexusAI.Cli` | Scripting commands and an MCP server |

**Tech stack:** C#, .NET 10, Direct3D 11, SQLite, llama.cpp, whisper.cpp, sherpa-onnx, Kokoro

Details: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)

## Build From Source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and [Git for Windows](https://git-scm.com/download/win). Run these in Git Bash:

```bash
git clone https://github.com/Ayush-0915/NEXUS-AI.git
cd NEXUS-AI
bash scripts/get-models.sh small   # wake word and voice detection models
./run.sh                           # build and start
./test.sh                          # run tests
```

Build the installer and portable ZIP from PowerShell with `./scripts/package.ps1`.

Tests need a sound device and the voice models, so run them on a real PC. CI verifies the build only.

## Privacy and Security

- API keys are encrypted with Windows DPAPI.
- The action history is append-only and hash-chained, so edits are detectable.
- Wake word detection runs on your device.
- **Cloud features send data to their provider.** This includes prompts sent to online models, audio sent to Gemini Live or Groq for speech, and reply text sent to Microsoft Edge TTS.

See [docs/SECURITY.md](docs/SECURITY.md). Report vulnerabilities through the [security policy](.github/SECURITY.md).

## Known Limitations

- Developed mainly on Windows 11; Windows 10 has had less testing.
- Smaller offline models are less capable than the 12B or cloud models.
- Some media and subtitle features require FFmpeg.
- UI control can miss custom-drawn buttons in some third-party apps.

## Contributing

Issues and pull requests are welcome. Read [CONTRIBUTING.md](CONTRIBUTING.md) first. Release notes are in [CHANGELOG.md](CHANGELOG.md).

## License and Attribution

Released under the [MIT License](LICENSE).

- Based on [ITACHI](https://github.com/techgptoffical/ITACHI) by its original authors (MIT).
- Third-party software, models and fonts keep their own licenses: [THIRD_PARTY_LICENSES.md](docs/THIRD_PARTY_LICENSES.md).
- The Sharingan name and eye design are **not** covered by the MIT License. See [NOTICE.md](NOTICE.md).

## Author

**Ayush Singh** · [GitHub](https://github.com/Ayush-0915) · [Email](mailto:ayushofficaluse@gmail.com) · [Website](https://ayush-0915.github.io/NEXUS-AI/)

Related: [Build a Windows Voice AI Assistant](https://agensi.io/skills/build-a-windows-voice-ai-assistant), an agent skill on Agensi.
