using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using NexusAI.Core;
using static NexusAI.Control.Kit;

namespace NexusAI.Control;

/// <summary>The pages that make a new copy of Nexus AI usable: the first steps, the AI it thinks with, and what can run on this PC.</summary>
sealed partial class Window_
{
    static void Web(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose();
    static Button Link(string word, string url) => Do(word, () => { Web(url); return Task.CompletedTask; });
    /// <summary>The written guide that came with this copy.</summary>
    static void Guide(string name) { for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent) { var f = Path.Combine(d.FullName, "docs", name); if (File.Exists(f)) { Process.Start(new ProcessStartInfo("notepad.exe") { ArgumentList = { f }, UseShellExecute = false })?.Dispose(); return; } } Say?.Invoke("The guide isn't next to this copy. It is in the docs folder of the source code."); }
    static StackPanel Side(params UIElement[] e) { var p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; foreach (var x in e) { if (p.Children.Count > 0 && x is FrameworkElement f) f.Margin = new(20, 0, 0, 0); if (x is FrameworkElement m) m.VerticalAlignment = VerticalAlignment.Center; p.Children.Add(x); } return p; }
    static string Gb(double n) => n >= 1e9 ? $"{n / 1e9:0.0} GB" : $"{n / 1e6:0} MB";

    // ------------------------------------------------------------------ first steps

    async Task Start()
    {
        var ai = await Call("ai"); var ready = ai.Bool("ready") == true; var voice = ai.Str("voice") == "gemini";
        var parts = await Call("parts");
        var gpu = parts.TryGetProperty("gpu", out var g) && g.ValueKind == JsonValueKind.Object ? g : default;
        var gb = gpu.Num("gb") ?? 0;
        var vendor = gpu.Str("vendor") ?? "";
        var gpuName = gpu.ValueKind == JsonValueKind.Object ? gpu.Str("name") ?? "Unknown GPU" : "No dedicated GPU";
        var hasRuntime = parts.Bool("runtime") != false;
        var partList = parts.GetProperty("parts").EnumerateArray().ToList();
        string recId = gb >= 12 ? "mind.large" : gb >= 8 ? "mind.medium" : gb >= 6 ? "mind.small" : "mind.tiny";
        var recPart = partList.FirstOrDefault(p => p.Str("id") == recId);
        var recInstalled = recPart.ValueKind == JsonValueKind.Object && recPart.Bool("installed") == true;
        var recName = recPart.ValueKind == JsonValueKind.Object ? recPart.Str("name") ?? "Offline voice" : "Offline voice";
        var recBytes = recPart.ValueKind == JsonValueKind.Object ? recPart.Num("left") ?? 0 : 0;

        Put(Text("Welcome to Nexus AI. Just paste one free API key below — everything else is checked automatically for your PC.", 18.5, Mist));
        Put(Head("1.  Connect an online AI key (free)"));
        if (ready)
        {
            var cid = ai.Str("chosen") ?? "groq";
            var cname = ai.GetProperty("providers").EnumerateArray().FirstOrDefault(p => p.Str("id") == cid).Str("name") ?? cid;
            Put(Row("Ready", ai.Bool("on") == true ? $"Connected to {cname}. Click “Test it” to double-check, or open AI to switch providers." : "Using offline AI on this PC.", Side(Do("Test it", async () => { Say?.Invoke("Testing connection…"); var r = await Call("ai.try", new { id = cid }); Say?.Invoke(r.Bool("tools") == true ? $"OK: {r.Str("model")} answered in {r.Num("ms") / 1000:0.0}s and can use tools." : $"{r.Str("model")} answered, but didn't use tools. Try another model."); }), Do("Change", () => Go("AI")))));
        }
        else
        {
            Put(
                Row("Recommended for ALL laptops: free Groq key", "Fastest setup with big free limits — gives instant thinking AND cloud voice hearing on any PC (Intel, AMD, or MacBook Boot Camp, no GPU needed).", Link("Get free Groq key", "https://console.groq.com/keys")),
                Row("Paste Groq key", "Press Enter or click Save. Encrypted for your Windows account.", Secret("ai.groq", async () => { Say?.Invoke("Checking Groq key…"); await Use("groq"); await Go("Start"); Say?.Invoke("Groq works! Voice hearing + thinking are ready."); })),
                Row("Alternative: free Google Gemini key", "Also enables Gemini Live native voice. Note: free-tier Live quotas are stricter than Groq.", Link("Get free Gemini key", "https://aistudio.google.com/apikey")),
                Row("Paste Gemini key", "Press Enter or click Save. Encrypted for your Windows account.", Secret("gemini", async () => { Say?.Invoke("Checking Gemini key…"); await Use("gemini"); await Go("Start"); Say?.Invoke("Gemini works! Press Ctrl+Alt+V and say hello."); })),
                Row("Other providers", "ChatGPT, Claude, OpenRouter, or your own local server.", Do("Choose another AI", () => Go("AI")))
            );
        }

        Put(Head("2.  Your PC check & recommended offline model"));
        var hwText = vendor switch
        {
            "nvidia" => $"{gpuName} ({gb:0} GB) — NVIDIA CUDA ready",
            "amd" => $"{gpuName}{(gb > 0 ? $" ({gb:0} GB)" : "")} — AMD Vulkan + CPU ready",
            "intel" => $"{gpuName}{(gb > 0 ? $" ({gb:0} GB)" : "")} — Intel Vulkan + CPU ready",
            _ => "No dedicated GPU — cloud voice (Groq) + CPU Offline voice recommended"
        };
        Put(Row("Detected hardware", "Nexus automatically picks CUDA for NVIDIA, lightweight Vulkan + CPU for AMD/Intel/MacBook Boot Camp.", Text(hwText, 15.5, Good)));
        if (!hasRuntime) Put(Row("Microsoft Visual C++ runtime missing", "Needed only if you download offline AI/hearing packs.", Do("Get from Microsoft", () => { Web("https://aka.ms/vs/17/release/vc_redist.x64.exe"); return Task.CompletedTask; })));
        Put(Row(
            $"Recommended pack: {recName}",
            recInstalled ? "Already installed and ready for offline use." : recId == "voice" ? "Runs on your CPU (works on every Windows PC, no GPU needed)." : "Automatically matched to your GPU so you can run both online and offline.",
            recInstalled ? Text("Installed", 16, Good) : Side(Do($"Install {Gb(recBytes)}", async () => { Say?.Invoke($"Starting download: {recName}…"); await Call("parts.get", new { id = recId }); Say?.Invoke($"Downloading {recName} in the background. You can watch progress in Offline."); await Go("Offline"); }), Do("See all packs", () => Go("Offline")))
        ));
        if (ready && !voice) Put(Row("Voice setup", "With a Groq key you already have cloud voice hearing. Optional: install Offline voice (350 MB) for offline speech.", Do("Open Voice", () => Go("Voice"))));

        Put(Head("3.  About you & shortcuts")); You_(true);
        Put(Keys("Ctrl+Alt+V", "Talk to me. Press it again to stop."), Keys("Ctrl+Alt+Space", "Type to me (fallback: Ctrl+Alt+I)."), Keys("Ctrl+Alt+H", "Open or close the main HUD."), Keys("Ctrl+Alt+X", "Close everything and stop speaking."), Keys("Ctrl+Alt+Y  or  N", "Approve or deny a permission request."), Keys("Ctrl+Alt+End", "Emergency stop, until you type “resume”."));
        Put(Row("Call me by name", "Listens locally for “Hey Nexus”, “Nexus”, or “listen”.", Switch("Call me by name", On("voice.wake"), Keep("voice.wake"))), Row("Remember my facts & chats with AI key", "Allows your online AI key to recall saved memory, earlier chats, and study notes. Leave off to keep private context strictly on this PC (offline AI always has it).", Switch("Let the online AI see private things", On("cloud.private"), Keep("cloud.private"))), Row("Start with Windows", null, Switch("Start with Windows", Startup.On, v => { Startup.Set(v == "true"); Say?.Invoke("Saved."); return Task.CompletedTask; })));
        Put(Text("Everything here can be changed later. Type “settings” anytime to reopen this page.", 15, Mist).Gap(t: 22),
            Side(
                Do("Check & Launch HUD", async () =>
                {
                    Say?.Invoke("Running quick check…");
                    try
                    {
                        var net = await Call("net.check");
                        var okList = net.GetProperty("checks").EnumerateArray().Where(c => c.Bool("ok") == true).Select(c => c.Str("name"));
                        var aiNow = await Call("ai");
                        if (aiNow.Bool("ready") == true && aiNow.Bool("on") == true)
                        {
                            var cid = aiNow.Str("chosen") ?? "groq";
                            var tr = await Call("ai.try", new { id = cid });
                            Say?.Invoke($"All good ({string.Join(", ", okList)} · {tr.Str("model")}). Opening HUD!");
                        }
                        else
                        {
                            Say?.Invoke($"Network OK ({string.Join(", ", okList)}). Opening HUD!");
                        }
                    }
                    catch (Exception ex) { Say?.Invoke(ex.Message); }
                    await Task.Delay(700);
                    Close();
                }, Signal, 18),
                Do("Close", () => { Close(); return Task.CompletedTask; }, Mist, 16)
            ).Gap(t: 12, b: 30));
    }
    static FrameworkElement Keys(string key, string what) => Row(key, null, Text(what, 15, Mist));

    void You_(bool brief)
    {
        Put(Row("Call you", "How I address you.", Field("Call you", V("address", "sir"), Keep("address"), 160)), Row("What you do", "One sentence, such as “a photographer who runs a small shop”. I use it to give better answers. It goes to the AI you choose.", Field("What you do", V("about", ""), Keep("about"), 340)), Row("Your city", "For the weather.", Field("Your city", V("city", ""), Keep("city"), 200)));
        if (brief) return;
        Put(Row("A little humour", "At most once a day, and never about something serious.", Switch("A little humour", V("humour", "true") == "true", Keep("humour"))), Row("Favourite YouTube channel", "For “play the latest video from my favourite channel”.", Field("Favourite channel", V("youtube.favorite", ""), Keep("youtube.favorite"), 260)));
        Put(Head("Where your files are"), Row("Folders I may search", "Separated by semicolons. Empty means Desktop, Documents, Downloads and your media folders.", Field("Folders I may search", V("files.folders", ""), Keep("files.folders"), 340)), Row("Recording folders", "Separated by semicolons. Empty means Videos.", Field("Recording folders", V("recordings.folders", ""), Keep("recordings.folders"), 340)));
    }
    Task You() { You_(false); return Task.CompletedTask; }

    // ------------------------------------------------------------------ the AI

    /// <summary>Checks the key, takes the suggested model if none was chosen, and switches this service on.</summary>
    async Task Use(string id)
    {
        var r = await Call("ai.models", new { id });
        var cur = V("cloud.model." + id, "");
        var valid = cur.Length > 0 && r.TryGetProperty("models", out var ml) && ml.ValueKind == JsonValueKind.Array && ml.EnumerateArray().Any(m => m.ToString() == cur);
        if (!valid)
        {
            var best = r.Str("suggested") ?? throw new InvalidOperationException("The key works, but no suitable model is offered. Type a model name yourself.");
            await Call("settings.set", new { key = "cloud.model." + id, value = best });
        }
        await Call("settings.set", new { key = "cloud.provider", value = id }); await Call("settings.set", new { key = "mind.cloud", value = "true" });
    }

    async Task Ai()
    {
        var ai = await Call("ai"); var on = ai.Bool("on") == true; var local = ai.Bool("local") == true; var chosen = ai.Str("chosen");
        Put(Row("Thinking right now with", on && local ? "Both are set up. If the first can't answer, the other one does." : null, Text(ai.Bool("ready") != true ? "Nothing yet" : on && ai.GetProperty("providers").EnumerateArray().Any(p => p.Str("id") == chosen && p.Bool("ready") == true) && (!local || V("mind.prefer", "local") == "cloud") ? ai.GetProperty("providers").EnumerateArray().First(p => p.Str("id") == chosen).Str("name")! : local ? "This PC" : "Nothing yet", 16, ai.Bool("ready") == true ? Good : Amber)));
        if (local) Put(Row("Ask first", null, Pick("Ask first", [("local", "This PC"), ("cloud", "Online AI")], V("mind.prefer", "local"), Keep("mind.prefer"))));
        Put(Row("Use an online AI", "Your questions then go to the service below, under your own key.", Switch("Use an online AI", on, async v => { await Keep("mind.cloud")(v); await Go("AI"); })));
        Put(Head("Service"));
        foreach (var p in ai.GetProperty("providers").EnumerateArray())
        {
            var id = p.Str("id")!; var name = p.Str("name")!; var mine = id == chosen; var key = p.Bool("key") == true; var open = _open == id || _open == null && mine;
            Put(Row(name, p.Str("cost"), Side(Text(mine && on && p.Bool("ready") == true ? "In use" : key ? "Key saved" : "", 16, mine && on ? Good : Mist), Do(open ? "Close" : "Set up", async () => { _open = open ? "" : id; await Go("AI"); })), mine ? Ice : null)); if (!open) continue;
            var inside = new StackPanel { Margin = new(28, 0, 0, 14) }; Put(inside); void In(params UIElement[] e) { foreach (var x in e) inside.Children.Add(x); }
            if (id == "custom") In(Row("Address", "For Ollama: http://localhost:11434/v1   For LM Studio: http://localhost:1234/v1", Field("Address", V("cloud.url", ""), Keep("cloud.url"), 320)));
            In(Row(id == "custom" ? "Key, if it needs one" : "Key", key ? "A key is saved. Paste a new one to replace it, then press Enter or click Save." : "Paste it and press Enter or click Save. It is encrypted for your Windows account and never shown again.", p.Str("keyPage") is { Length: > 0 } page ? Side(Secret(p.Str("id") == "gemini" ? "gemini" : "ai." + id, async () => { Say?.Invoke("Checking the key."); await Use(id); _open = id; await Go("AI"); Say?.Invoke("The key works, and this service is in use."); }), Link("Get a key", page)) : Secret("ai." + id, () => Go("AI"))));
            var list = new StackPanel(); In(Row("Model", "Press “Show models” to pick from what your key offers.", Side(Field("Model", p.Str("model") ?? "", Keep("cloud.model." + id), 260), Do("Show models", async () => { Say?.Invoke("Asking for the list."); var r = await Call("ai.models", new { id }); Say?.Invoke("The key works."); Offer(list, r.GetProperty("models").EnumerateArray().Select(m => (m.ToString(), m.ToString())).ToArray(), p.Str("model"), async v => { await Keep("cloud.model." + id)(v); _open = id; await Go("AI"); Say?.Invoke("Saved."); }); }))), list);
            var acts = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 12, 0, 0) }; if (!mine || !on) acts.Children.Add(Do("Use this one", async () => { Say?.Invoke("Checking."); await Use(id); _open = id; await Go("AI"); Say?.Invoke($"{name} is in use."); }).Gap(r: 26));
            acts.Children.Add(Do("Test it", async () => { Say?.Invoke("Asking it one question."); var r = await Call("ai.try", new { id }); Say?.Invoke(r.Bool("tools") == true ? $"{r.Str("model")} answered in {r.Num("ms") / 1000:0.0} seconds and can use my tools." : $"{r.Str("model")} answers, but it didn't use a tool when asked. It can talk, but not do things. Choose another model."); }).Gap(r: 26));
            if (key) acts.Children.Add(Do("Remove the key", async () => { await Call("secret.set", new { name = id == "gemini" ? "gemini" : "ai." + id, value = "" }); _open = id; await Go("AI"); Say?.Invoke("Removed."); }, Mist)); In(acts);
        }
        Put(Head("Privacy and limits"), Row("Let the online AI see private things", "Off: mail, memory and earlier chats are kept from it, so it can't help with those. On: they are sent to the service when a question needs them. A server on this PC may always see them.", Switch("Let the online AI see private things", On("cloud.private"), Keep("cloud.private"))), Row("Most requests in a day", "I stop asking the online AI after this many. One question can take several requests.", Field("Most requests in a day", V("cloud.day", "200"), Keep("cloud.day"), 80)));
    }
    string? _open;

    // ------------------------------------------------------------------ what runs on this PC

    async Task Offline()
    {
        var r = await Call("parts"); var gpu = r.TryGetProperty("gpu", out var g) && g.ValueKind == JsonValueKind.Object ? g : default; var gb = gpu.Num("gb") ?? 0; var vendor = gpu.Str("vendor") ?? "";
        var gpuNote = vendor == "nvidia" ? $"CUDA acceleration enabled ({gpu.Str("name")})."
            : vendor is "amd" or "intel" ? $"Using lightweight Vulkan + CPU offline runners for {gpu.Str("name")} (no CUDA needed). Or add a free Groq key in Settings → AI for instant cloud voice & thinking."
            : "No dedicated GPU detected. Add a free Groq key in Settings → AI for instant cloud voice hearing & thinking, or use Offline voice/hearing on CPU below.";
        var gpuText = gpu.ValueKind != JsonValueKind.Object ? "None" : gb > 0 ? $"{gpu.Str("name")}, {gb:0} GB" : $"{gpu.Str("name")}";
        Put(Text("These pieces let me work without the internet, and keep everything on this PC. Each is optional. They come from their publishers, and I check every file before using it.", 15, Mist));
        Put(Row("Graphics card", gpuNote, Text(gpuText, 16, Mist)), Row("Folder", $"{r.Str("folder")}\n{Gb(r.Num("free") ?? 0)} free on that drive. Files that are already downloaded aren't moved.", Do("Change", async () => { var d = new Microsoft.Win32.OpenFolderDialog { Title = "Where should the large files go?" }; if (d.ShowDialog(this) != true) return; await Call("parts.folder", new { folder = d.FolderName }); await Go("Offline"); }))); if (r.Bool("runtime") == false) Put(Row("Microsoft Visual C++ runtime", "The offline AI and offline hearing need this free part of Windows, and it isn't on this PC. The voice works without it.", Do("Get it from Microsoft", () => { Web("https://aka.ms/vs/17/release/vc_redist.x64.exe"); return Task.CompletedTask; }))); Put(Head("Pieces"));
        var rows = new Dictionary<string, (StackPanel Right, TextBlock Note)>();
        foreach (var p in r.GetProperty("parts").EnumerateArray()) { var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right }; var note = Text("", 14.5, Mist); Put(Row(p.Str("name")!, $"{p.Str("what")} {p.Str("needs")}".Trim(), right), note); rows[p.Str("id")!] = (right, note); }
        void Fill(JsonElement now)
        {
            var busy = now.Bool("busy") == true;
            foreach (var p in now.GetProperty("parts").EnumerateArray())
            {
                var id = p.Str("id")!; var (right, note) = rows[id]; var have = p.Bool("installed") == true; var mine = p.Bool("busy") == true; var state = $"{have}{mine}{busy}"; var total = p.Num("total") ?? 0;
                note.Text = mine ? $"{p.Str("doing")}, {Gb(p.Num("got") ?? 0)} of {Gb(total)}" : p.Str("failed") ?? ""; note.Foreground = mine ? Signal : Amber; note.Visibility = note.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed; if ((string?)right.Tag == state) continue; right.Tag = state; right.Children.Clear();
                if (mine) right.Children.Add(Do("Stop", async () => await Call("parts.stop"), Mist));
                else if (have) { right.Children.Add(Text("Installed", 16, Good)); if (!busy) right.Children.Add(Do("Remove", async () => { if (_sure != id) { _sure = id; Say?.Invoke("Press Remove again to delete its files from this PC."); return; } _sure = null; Fill(await Call("parts.remove", new { id })); Say?.Invoke("Removed."); }, Mist).Gap(20)); }
                else if (!busy) right.Children.Add(Do($"Download {Gb(p.Num("left") ?? 0)}", async () => { var need = p.Num("gpuGb") ?? 0; if (gb + .6 < need && _sure != id) { _sure = id; Say?.Invoke($"This wants a card with {need:0} GB, and {(gb == 0 ? "none was found" : $"yours has {gb:0}")}. It probably won't work. Press again to download anyway."); return; } _sure = null; await Call("parts.get", new { id }); Fill(await Call("parts")); }));
            }
        }
        Fill(r); var turn = _turn; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; t.Tick += async (_, _) => { if (turn != _turn || !IsLoaded) { t.Stop(); return; } try { Fill(await Call("parts")); } catch (Exception e) when (e is IOException or InvalidOperationException or TimeoutException) { t.Stop(); } }; t.Start();
        Put(Head("How it uses this PC"), Row("Use the offline AI", "Off leaves its files in place. Works together with your online API key as automatic backup.", Switch("Use the offline AI", V("mind.local", "true") == "true", Keep("mind.local"))), Row("Size to use", "If more than one is installed.", Pick("Size to use", [("tiny", "Tiny"), ("small", "Small"), ("medium", "Medium"), ("large", "Large")], V("mind.size", "large"), Keep("mind.size"))), Row("A model file of your own", "The full path of a .gguf file. Empty uses the choice above.", Field("A model file of your own", V("mind.path", ""), Keep("mind.path"), 340)));
        Put(Row("Use of this PC", "Eco returns the graphics card quickly. Performance keeps the model loaded. Games and recordings always get the graphics card back.", Pick("Use of this PC", [("eco", "Eco"), ("balanced", "Balanced"), ("performance", "Performance")], V("profile", "balanced"), Keep("profile"))), Row("Free the graphics card after", "Minutes without use. Empty follows the choice above.", Field("Free the graphics card after", V("mind.release", ""), Keep("mind.release"), 60)), Row("Pause the offline AI while rendering", null, Switch("Pause the offline AI while rendering", On("yield.render"), Keep("yield.render"))));
    }
    string? _sure;

    Task About()
    {
        Put(
            Row("Nexus AI", "A personal assistant for Windows. Free and open source under the MIT licence.", Text(typeof(Window_).Assembly.GetName().Version!.ToString(3), 16, Mist)),
            Row("Network check", "Tests HTTPS reachability to Gemini, Groq, and GitHub (no keys sent).", Do("Check now", async () =>
            {
                Say?.Invoke("Checking network…");
                var r = await Call("net.check");
                var parts = r.GetProperty("checks").EnumerateArray().Select(c => $"{c.Str("name")}: {(c.Bool("ok") == true ? $"OK ({c.Num("ms"):0} ms)" : "BLOCKED/FAILED")}");
                Say?.Invoke(string.Join("  ·  ", parts));
            })),
            Row("Diagnostic report", "Copies OS, version, provider/model, and last 30 log lines. Never includes API keys.", Do("Copy report", async () =>
            {
                var r = await Call("diag");
                Clipboard.SetText(r.Str("text") ?? "");
                Say?.Invoke("Diagnostic report copied to clipboard.");
            })),
            Row("Your data", "Memory, tasks, keys and logs. It stays on this PC.", Do("Open the folder", () => { Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { Paths.Data }, UseShellExecute = false })?.Dispose(); return Task.CompletedTask; })),
            Row("Connecting accounts", "Google, GitHub, your phone.", Do("Open the guide", () => { Guide("INTEGRATIONS.md"); return Task.CompletedTask; })),
            Row("Security", "What I may do, and what leaves this PC.", Do("Open the guide", () => { Guide("SECURITY.md"); return Task.CompletedTask; })),
            Row("Licences", "The other people's work I'm built on.", Do("Open the list", () => { Guide("THIRD_PARTY_LICENSES.md"); return Task.CompletedTask; }))
        );
        Put(Text("This is a fan-named project. It is not connected with, or approved by, the makers of any anime, film or game.", 15, Mist).Gap(t: 24)); return Task.CompletedTask;
    }
}
