# Changelog

Versions follow [Semantic Versioning](https://semver.org).

## 0.3.0 (Nexus AI Version 0.3), December 2026

This Nexus AI release is developed by Ayushh. (Based on `techgptoffical/ITACHI` 0.9.0, MIT License.)

- Added free **Microsoft Edge Neural TTS** fallback voice (`EdgeVoice`, `scripts/edge_speak.py`) right between **Gemini Live (`Charon`)** and offline **Kokoro** — streams natural English (`en-IN-PrabhatNeural`), Hindi, and Hinglish (`hi-IN-MadhurNeural`) at 24 kHz PCM with configurable voice pickers and toggle in **Settings → Voice**.
- Added **`current_time`** tool and live persona instruction so Gemini Live always answers time/countdown questions accurately.
- Added **`conversation_search`** tool + cross-script **Hindi / English / Hinglish** memory recall (loads saved facts directly into Gemini Live & local private recall, with full-list fallback in `memory_search`).
- Permanently locked the owner name to **`Ayushh`** (blocks saving/changing any alternate or optional name for `Owner`, `Ayush`, `Ayushh`, `Ayush Singh`, or `Ayush Edits`).
- Fixed website opening & YouTube search (`open youtube and search ...`, `FindSite` / `IsKnownBareSite`, turn taint reset `Run.ResetTurn()`, and aliases like `browser`, `jiohotstar`, `hotstar`, `wikipedia`, `discord`, `telegram`, `notion`).
- Fixed **`System.IntPtr` JSON serialization crash** when scrolling past top/bottom of a window (`Sight.cs`).
- Expanded **Sharingan** fuzzy matching (EN + Devanagari) to catch speech-recognition variants like `sarangan mode`.
- Replaced remaining **`Say "Jarvis"`** UI labels with **`Say "Nexus"`** across HUD, Controls, and Settings.
- Fixed double colon in storage output (**`Drive C:`** instead of `Drive C::`).
- Updated README screenshots (`cockpit.jpg`, `research.jpg`, `deep-focus.jpg`) header branding from `ITACHI` to **`NEXUS AI`**.

## 0.2.0 (Nexus AI Version 0.2), December 2026

This Nexus AI release is developed by Ayushh. (Based on `techgptoffical/ITACHI` 0.9.0, MIT License.)

- Added unified **`system_info`** tool and fast-path intent for live **RAM/memory usage, CPU load, GPU load/temperature/VRAM, storage, battery, uptime, and PC specs** (English, Hinglish, and Hindi).
- Added **`storage`** tool and instant fast-path intent showing free, used, and total GB per drive.
- Added **`creator`** fast-path intent and voice persona rule (`"I was developed by Ayushh."`).
- Fixed **Settings → Memory** tab crash (`InvalidCastException`: `Grid` → `TextBox` in `NexusAI.Control/Program.cs`).
- Fixed space/hyphen app-window matching in `Desk.Find(...)` (so spoken `"anti-gravity"` opens **Antigravity**) and updated live voice persona to always try `app_open` / `window` instead of reading the Windows taskbar.

## 0.1.0 (Nexus AI Version 0.1), December 2026

First Nexus AI release (based on `techgptoffical/ITACHI` 0.9.0, MIT License).

- Full Nexus AI rebrand (projects, executables, UI, installer, extension, PWA, docs).
- Native live Google Search grounding in Gemini Live voice sessions (toggleable via `voice.search`).
- Raised silence detection from `500 ms` to `800 ms` for smoother Hinglish pauses.
- Added read-only `battery` tool (charge %, charging state, time remaining, battery saver).
- Seamless DPAPI salt migration for existing keys (`itachi.v1` → `nexus.v1`).
- Fixed `sherpa-onnx` keyword-spotter label (`@NEXUS`).

## 0.9.0, December 2026

First public version.

- Talk or type in English, Hindi and Hinglish, with an optional wake word.
- Day planning, reminders, memory, research with sources, and visual explanations.
- Opens apps and files, controls media, and presses buttons in other windows, under a permission system with a full record and an emergency stop.
- Choice of AI: Gemini, OpenAI, Anthropic, OpenRouter, Groq, any OpenAI-format server, or an offline model.
- Offline voice, hearing and AI models, downloaded inside the app and checked before use.
- Installer for Windows 11 and Windows 10 (version 2004 or newer). Not yet tested on a real Windows 10 PC.
- An original eye design as an alternative to the default one.
