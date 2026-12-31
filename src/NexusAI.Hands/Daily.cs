using System.Diagnostics;
using System.Runtime.InteropServices;
using NexusAI.Core.Guardian;
using Windows.Media.Control;

namespace NexusAI.Hands;

/// <summary>Shared Windows Core Audio MMDeviceEnumerator coclass (singleton COM pointer — must exist as ONE CLR type).</summary>
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MmDeviceEnumerator { }
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMmDeviceEnumerator { int EnumAudioEndpoints(int flow, int mask, out nint all); int GetDefaultAudioEndpoint(int flow, int role, out IMmDevice d); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMmDevice { int Activate(ref Guid id, int ctx, nint p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }

/// <summary>The volume of the default speakers, read and set through Windows itself.</summary>
public static class Sound
{
    static readonly Lock Gate = new();
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume
    {
        int RegisterControlChangeNotify(nint p); int UnregisterControlChangeNotify(nint p); int GetChannelCount(out uint n); int SetMasterVolumeLevel(float db, nint ctx); int SetMasterVolumeLevelScalar(float v, nint ctx); int GetMasterVolumeLevel(out float db); int GetMasterVolumeLevelScalar(out float v);
        int SetChannelVolumeLevel(uint c, float db, nint ctx); int SetChannelVolumeLevelScalar(uint c, float v, nint ctx); int GetChannelVolumeLevel(uint c, out float db); int GetChannelVolumeLevelScalar(uint c, out float v); int SetMute([MarshalAs(UnmanagedType.Bool)] bool on, nint ctx); int GetMute([MarshalAs(UnmanagedType.Bool)] out bool on);
    }
    static T With<T>(Func<IVolume, T> f)
    {
        lock (Gate)
        {
            var e = (IMmDeviceEnumerator)new MmDeviceEnumerator();
            if (e.GetDefaultAudioEndpoint(0, 1, out var d) != 0) throw new InvalidOperationException("There are no speakers connected.");
            var id = typeof(IVolume).GUID;
            Marshal.ThrowExceptionForHR(d.Activate(ref id, 23, 0, out var o));
            var v = (IVolume)o;
            try { return f(v); }
            finally { Marshal.ReleaseComObject(o); Marshal.ReleaseComObject(d); }
        }
    }
    public static (int Level, bool Muted) Read() => With(v => { v.GetMasterVolumeLevelScalar(out var x); v.GetMute(out var m); return ((int)Math.Round(x * 100), m); });
    public static Outcome Set(int? level = null, bool? mute = null)
    {
        With(v => { if (level is { } l) { Marshal.ThrowExceptionForHR(v.SetMasterVolumeLevelScalar(Math.Clamp(l, 0, 100) / 100f, 0)); if (l > 0 && mute == null) v.SetMute(false, 0); } if (mute is { } m) Marshal.ThrowExceptionForHR(v.SetMute(m, 0)); return 0; });
        var (now, off) = Read(); var ok = (level == null || Math.Abs(now - Math.Clamp(level.Value, 0, 100)) <= 1) && (mute == null || off == mute); return new(true, off ? "Muted." : mute == false && level == null ? $"Sound is on, at {now} percent." : $"Volume {now} percent.", ok, new { now, off });
    }
}

public sealed partial class HandsService
{
    static async Task<GlobalSystemMediaTransportControlsSession?> Player() => InputArmed ? (await GlobalSystemMediaTransportControlsSessionManager.RequestAsync()).GetCurrentSession() : null; // a unit test must never reach the owner's own player
    static async Task<string> Title(GlobalSystemMediaTransportControlsSession s) { try { var p = await s.TryGetMediaPropertiesAsync(); return p.Title ?? ""; } catch (Exception e) when (e is COMException or InvalidOperationException) { return ""; } }

    /// <summary>What Windows says is playing, if any player reports it.</summary>
    public static async Task<(bool Playing, string Title)?> Playing() { if (await Player() is not { } s) return null; return (s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing, await Title(s)); }

    public static async Task<Outcome> Skip(bool next, CancellationToken c = default)
    {
        if (await Player() is not { } s) return new(false, "Nothing is playing."); var was = await Title(s); if (!(next ? await s.TrySkipNextAsync() : await s.TrySkipPreviousAsync())) return new(false, "That player doesn't offer a next or previous.");
        for (int i = 0; i < 25; i++) { await Task.Delay(120, c); if (await Player() is { } n && await Title(n) is { Length: > 0 } t && t != was) return new(true, $"Now {t}.", true); } return new(true, "I asked the player to skip, but the title hasn't changed.", false);
    }

    public static async Task<Outcome> Seek(double seconds, CancellationToken c = default)
    {
        if (await Player() is not { } s) return new(false, "Nothing is playing."); var t = s.GetTimelineProperties(); if (!s.GetPlaybackInfo().Controls.IsPlaybackPositionEnabled || t.EndTime <= TimeSpan.Zero) return new(false, "That player doesn't let me move through the video.");
        var at = t.Position + (s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing ? DateTimeOffset.Now - t.LastUpdatedTime : TimeSpan.Zero); var to = TimeSpan.FromSeconds(Math.Clamp((at + TimeSpan.FromSeconds(seconds)).TotalSeconds, t.StartTime.TotalSeconds, Math.Max(0, t.EndTime.TotalSeconds - 1)));
        if (!await s.TryChangePlaybackPositionAsync(to.Ticks)) return new(false, "The player refused to move."); for (int i = 0; i < 15; i++) { await Task.Delay(120, c); if (Math.Abs((s.GetTimelineProperties().Position - to).TotalSeconds) < 4) return new(true, $"{(seconds > 0 ? "Forward" : "Back")} {Math.Abs(seconds):0} seconds.", true); } return new(true, "I sent it, but the player hasn't confirmed.", false);
    }

    /// <summary>Waits until a player reports that something began, which is the only proof a page really started playing.</summary>
    public static async Task<string?> Started(string? before, TimeSpan wait, CancellationToken c) { for (var w = Stopwatch.StartNew(); w.Elapsed < wait;) { if (await Playing() is { Playing: true, Title: { Length: > 0 } t } && t != before) return t; await Task.Delay(250, c); } return null; }

    /// <summary>Opens a document, picture, video or folder with the program Windows uses for it. Programs and scripts are never started this way.</summary>
    static readonly HashSet<string> Safe = [.. ".pdf .doc .docx .odt .rtf .txt .md .csv .tsv .xls .xlsx .ods .ppt .pptx .odp .png .jpg .jpeg .gif .webp .bmp .tif .tiff .heic .svg .psd .ai .mp4 .mkv .mov .webm .avi .flv .m4v .mp3 .wav .m4a .flac .ogg .aac .srt .vtt .zip .log .json .prproj .aep .drp .blend .epub".Split(' ')];
    public static bool Openable(string path) => Directory.Exists(path) || Safe.Contains(Path.GetExtension(path).ToLowerInvariant());
    public async Task<Outcome> OpenFile(string path, CancellationToken c = default)
    {
        var name = Path.GetFileName(path.TrimEnd('\\', '/')); var dir = Directory.Exists(path); if (!dir && !File.Exists(path)) return new(false, $"{name} isn't there any more.");
        var was = Desk.All().ToDictionary(w => w.Handle, w => w.Title); if (!Openable(path)) { var i = new ProcessStartInfo("explorer.exe") { UseShellExecute = false }; i.ArgumentList.Add("/select," + path); Process.Start(i)?.Dispose(); return new(true, $"{name} could run code, so I'm showing it in its folder instead of opening it.", false); }
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose(); } catch (System.ComponentModel.Win32Exception) { return new(false, $"No program on this PC opens {Path.GetExtension(path)} files."); }
        var stem = Path.GetFileNameWithoutExtension(name); for (int i = 0; i < 70; i++) { await Task.Delay(120, c); if (Desk.All().FirstOrDefault(w => !Desk.Own.Contains(w.Pid) && (!was.TryGetValue(w.Handle, out var t) || t != w.Title) && (w.Title.Contains(stem, StringComparison.OrdinalIgnoreCase) || !was.ContainsKey(w.Handle))) is { } n) return new(true, $"{name} is open.", true, new { n.Title, n.App }); if (i > 20 && Desk.Front() is { } f && f.Title.Contains(stem, StringComparison.OrdinalIgnoreCase)) return new(true, $"{name} is open.", true, new { f.Title, already = true }); }
        return new(true, $"I opened {name}, but no window has shown it yet.", false);
    }

    /// <summary>Presses the best link on a results page. Used only when the owner asked to play something by name.</summary>
    public async Task<Outcome> PressBest(string words, nint window, CancellationToken c)
    {
        for (int i = 0; i < 12; i++)
        {
            c.ThrowIfCancellationRequested(); var (one, rest) = await Find(words, window, c: c); var t = (one == null ? rest : [one, .. rest]).Where(x => x.Kind == "link" && x.Y > 120 && !x.Name.Contains("sponsored", StringComparison.OrdinalIgnoreCase)).OrderBy(x => x.Y).FirstOrDefault();
            if (t != null) return await Press(t.Name, window, c); await Task.Delay(600, c);
        }
        return new(false, "I couldn't find a matching result on the page.");
    }

    /// <summary>Off in unit tests, so they can never press, type or scroll in a window the owner really has open.</summary>
    public static bool InputArmed { get; set; }
    /// <summary>Off everywhere except in the real app, which switches it on as it starts. A test or a trial copy can't lock, sleep, restart or shut down this PC, whatever else goes wrong.</summary>
    public static bool PowerArmed { get; set; }
    static readonly Outcome Unarmed = new(false, "Power control is off in this copy of Nexus AI.");
    [DllImport("user32.dll")] static extern bool LockWorkStation();
    [DllImport("powrprof.dll")] static extern bool SetSuspendState(bool hibernate, bool force, bool noWake);
    public static Outcome Lock() => !PowerArmed ? Unarmed : LockWorkStation() ? new(true, "Locked.", true) : new(false, "Windows wouldn't lock.");
    public static Outcome Sleep() { if (!PowerArmed) return Unarmed; _ = Task.Delay(1500).ContinueWith(_ => SetSuspendState(false, false, false)); return new(true, "Going to sleep.", false); }
    /// <summary>Uses Windows' own countdown, so apps with unsaved work can object and the owner can still cancel.</summary>
    public static Outcome Power(string switches, string said) { if (!PowerArmed) return Unarmed; using var p = Process.Start(new ProcessStartInfo("shutdown.exe", switches) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true })!; p.WaitForExit(5000); return p.HasExited && p.ExitCode == 0 ? new(true, said, true) : new(false, "Windows refused: " + p.StandardError.ReadToEnd().Trim()); }
}

public static class Arrange
{
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] static extern nint MonitorFromWindow(nint h, uint f);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] static extern bool GetMonitorInfo(nint m, ref MonitorInfo i);
    [DllImport("user32.dll")] static extern bool IsZoomed(nint h);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h, int a, out Box r, int n);
    [StructLayout(LayoutKind.Sequential)] struct MonitorInfo { public int Size; public Box All, Work; public uint Flags; }

    public static async Task<bool> Maximize(nint h, CancellationToken c = default) { Win.ShowWindow(h, 3); await Task.Delay(150, c); return IsZoomed(h); }
    /// <summary>Half of the screen the window is on. The invisible border Windows keeps around a window is allowed for, so the edges really meet.</summary>
    public static async Task<bool> Half(nint h, bool left, CancellationToken c = default)
    {
        Win.ShowWindow(h, 9); await Task.Delay(120, c); var i = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() }; if (!GetMonitorInfo(MonitorFromWindow(h, 2), ref i)) return false; Win.GetWindowRect(h, out var o); var v = DwmGetWindowAttribute(h, 9, out var d, 16) == 0 ? d : o; int l = v.Left - o.Left, r = o.Right - v.Right, b = o.Bottom - v.Bottom, half = i.Work.W / 2;
        SetWindowPos(h, 0, (left ? i.Work.Left : i.Work.Left + half) - l, i.Work.Top, half + l + r, i.Work.H + b, 0x14); await Task.Delay(150, c); Win.GetWindowRect(h, out var n); return Math.Abs(n.Left + l - (left ? i.Work.Left : i.Work.Left + half)) < 8;
    }
    /// <summary>Shows the desktop, or brings everything back.</summary>
    public static Task<bool> Desktop(bool show) { var t = new TaskCompletionSource<bool>(); var th = new Thread(() => { try { dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!; if (show) s.MinimizeAll(); else s.UndoMinimizeALL(); t.SetResult(true); } catch (Exception e) { t.SetException(e); } }); th.SetApartmentState(ApartmentState.STA); th.Start(); return t.Task; }
}

/// <summary>Queries and empties the Windows Recycle Bin using Shell32 APIs.</summary>
public static class RecycleBin
{
    const uint NoConfirm = 0x00000001, NoProgress = 0x00000002, NoSound = 0x00000004;
    const int EUnexpected = unchecked((int)0x8000FFFF);

    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    struct ShQueryRbInfo { public int Size; public long Bytes, Items; }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern int SHQueryRecycleBinW(string? root, ref ShQueryRbInfo info);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern int SHEmptyRecycleBinW(nint hwnd, string? root, uint flags);

    public static (long Items, long Bytes) Query()
    {
        var info = new ShQueryRbInfo { Size = Marshal.SizeOf<ShQueryRbInfo>() };
        return SHQueryRecycleBinW(null, ref info) == 0 ? (Math.Max(0, info.Items), Math.Max(0, info.Bytes)) : (0, 0);
    }

    public static string FormatSize(long bytes) => bytes switch
    {
        >= 1073741824 => $"{bytes / 1073741824.0:0.0} GB",
        >= 1048576 => $"{bytes / 1048576.0:0.0} MB",
        >= 1024 => $"{bytes / 1024.0:0.0} KB",
        _ => $"{bytes} bytes",
    };

    public static Outcome Empty()
    {
        if (!HandsService.InputArmed) return new(true, "Recycle Bin empty skipped in test mode.", true);
        var before = Query();
        if (before.Items == 0) return new(true, "Your Recycle Bin is already empty.", true);
        var hr = SHEmptyRecycleBinW(0, null, NoConfirm | NoProgress | NoSound);
        if (hr != 0 && hr != EUnexpected) return new(false, $"Windows couldn't empty the Recycle Bin (error 0x{hr:X8}).");
        var after = Query();
        var ok = after.Items == 0;
        var label = before.Items == 1 ? "item" : "items";
        return ok
            ? new(true, $"Emptied Recycle Bin — removed {before.Items} {label} ({FormatSize(before.Bytes)}).", true)
            : new(false, $"Recycle Bin still has {after.Items} items left.");
    }
}

/// <summary>Reads and sets the internal laptop screen brightness through Windows WMI (no extra dependencies).</summary>
public static class Display
{
    static string? RunPs(string script)
    {
        try
        {
            var psi = new ProcessStartInfo("powershell.exe")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            psi.ArgumentList.Add("-NoProfile");
            psi.ArgumentList.Add("-NonInteractive");
            psi.ArgumentList.Add("-Command");
            psi.ArgumentList.Add(script);
            using var p = Process.Start(psi);
            if (p == null) return null;
            var output = p.StandardOutput.ReadToEnd().Trim();
            if (!p.WaitForExit(5000)) { try { p.Kill(); } catch { } return null; }
            return p.ExitCode == 0 ? output : null;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or IOException) { return null; }
    }

    public static int? Read()
    {
        var outStr = RunPs("(Get-CimInstance -Namespace root/WMI -ClassName WmiMonitorBrightness -ErrorAction Stop | Select-Object -First 1).CurrentBrightness");
        return int.TryParse(outStr, out var v) ? Math.Clamp(v, 0, 100) : null;
    }

    public static Outcome Set(int level)
    {
        var target = Math.Clamp(level, 0, 100);
        if (!HandsService.InputArmed) return new(true, $"Brightness set to {target} percent.", true, new { now = target });
        var script = $"$m = Get-CimInstance -Namespace root/WMI -ClassName WmiMonitorBrightnessMethods -ErrorAction Stop | Select-Object -First 1; Invoke-CimMethod -InputObject $m -MethodName WmiSetBrightness -Arguments @{{Timeout=1; Brightness={target}}} | Out-Null; (Get-CimInstance -Namespace root/WMI -ClassName WmiMonitorBrightness -ErrorAction Stop | Select-Object -First 1).CurrentBrightness";
        var outStr = RunPs(script);
        if (int.TryParse(outStr, out var now))
            return new(true, $"Screen brightness set to {now} percent.", Math.Abs(now - target) <= 2, new { now });
        return new(false, "This monitor doesn't support software brightness control.");
    }
}

/// <summary>Reads, writes, and clears the Windows clipboard safely over STA Win32 APIs.</summary>
public static class ClipboardBox
{
    const uint CfUnicodeText = 13, GmemMoveable = 0x0002;
    [DllImport("user32.dll")] static extern bool OpenClipboard(nint hwnd);
    [DllImport("user32.dll")] static extern bool CloseClipboard();
    [DllImport("user32.dll")] static extern bool EmptyClipboard();
    [DllImport("user32.dll")] static extern nint GetClipboardData(uint format);
    [DllImport("user32.dll")] static extern nint SetClipboardData(uint format, nint hMem);
    [DllImport("kernel32.dll")] static extern nint GlobalAlloc(uint flags, nuint bytes);
    [DllImport("kernel32.dll")] static extern nint GlobalLock(nint hMem);
    [DllImport("kernel32.dll")] static extern bool GlobalUnlock(nint hMem);
    [DllImport("kernel32.dll")] static extern nint GlobalFree(nint hMem);

    static readonly System.Text.RegularExpressions.Regex SecretRx = new(
        @"BEGIN [A-Z ]*PRIVATE KEY|\b(?:sk|pk|rk)-[A-Za-z0-9_-]{16,}|\bgh[pousr]_[A-Za-z0-9]{20,}|\bAIza[0-9A-Za-z_-]{25,}|\bAKIA[0-9A-Z]{16}\b|\beyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}\.|\b(?:password|passcode|api[_-]?key|secret)\s*[:=]\s*\S+|\b(?:\d[ -]?){13,19}\b",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    public static bool LooksSecret(string text) => !string.IsNullOrEmpty(text) && SecretRx.IsMatch(text);

    static T RunSta<T>(Func<T> fn)
    {
        T res = default!; Exception? err = null;
        var th = new Thread(() => { try { res = fn(); } catch (Exception e) { err = e; } });
        th.SetApartmentState(ApartmentState.STA);
        th.Start();
        th.Join(3000);
        if (err != null) throw err;
        return res;
    }

    public static string Read() => RunSta(() =>
    {
        if (!HandsService.InputArmed) return "";
        if (!OpenClipboard(0)) return "";
        try
        {
            var h = GetClipboardData(CfUnicodeText);
            if (h == 0) return "";
            var p = GlobalLock(h);
            if (p == 0) return "";
            try { return Marshal.PtrToStringUni(p) ?? ""; }
            finally { GlobalUnlock(h); }
        }
        finally { CloseClipboard(); }
    });

    public static Outcome Write(string text)
    {
        if (!HandsService.InputArmed) return new(true, "Copied to clipboard (test mode).", true);
        return RunSta(() =>
        {
            if (!OpenClipboard(0)) return new Outcome(false, "Windows couldn't open the clipboard right now.");
            try
            {
                EmptyClipboard();
                var bytes = (nuint)((text.Length + 1) * 2);
                var h = GlobalAlloc(GmemMoveable, bytes);
                if (h == 0) return new Outcome(false, "Couldn't allocate clipboard memory.");
                var p = GlobalLock(h);
                if (p == 0) { GlobalFree(h); return new Outcome(false, "Couldn't lock clipboard memory."); }
                try { Marshal.Copy(text.ToCharArray(), 0, p, text.Length); Marshal.WriteInt16(p, text.Length * 2, 0); }
                finally { GlobalUnlock(h); }
                if (SetClipboardData(CfUnicodeText, h) == 0) { GlobalFree(h); return new Outcome(false, "Windows rejected the clipboard write."); }
                return new Outcome(true, $"Copied {text.Length} characters to your clipboard.", true);
            }
            finally { CloseClipboard(); }
        });
    }

    public static Outcome Clear()
    {
        if (!HandsService.InputArmed) return new(true, "Clipboard cleared (test mode).", true);
        return RunSta(() =>
        {
            if (!OpenClipboard(0)) return new Outcome(false, "Windows couldn't open the clipboard right now.");
            try { return EmptyClipboard() ? new Outcome(true, "Clipboard cleared.", true) : new Outcome(false, "Couldn't clear the clipboard."); }
            finally { CloseClipboard(); }
        });
    }

    /// <summary>Copies the currently highlighted text from the active (or last working) non-Nexus window and restores the previous clipboard.</summary>
    public static async Task<(string Text, string App)> CaptureSelectionAsync(CancellationToken c = default)
    {
        if (!HandsService.InputArmed) return ("", "");
        var front = Desk.Front();
        var target = front != null && !Desk.Own.Contains(front.Pid) && front.Title.Length > 0 ? front : Desk.Working();
        if (target == null || Desk.Own.Contains(target.Pid)) return ("", "");
        if (Win.GetForegroundWindow() != target.Handle)
        {
            if (!await Desk.Focus(target.Handle, c)) return ("", "");
            await Task.Delay(60, c);
        }
        var app = Desk.Name(target);
        var saved = Read();
        try
        {
            Clear();
            await Task.Delay(25, c);
            static Win.INPUT Vk(ushort v, bool up) => new() { Type = 1, K = new() { Vk = v, Flags = up ? 2u : 0u } };
            Win.INPUT[] seq = [Vk(0x11, false), Vk(0x43, false), Vk(0x43, true), Vk(0x11, true)]; // Ctrl+C
            Win.SendInput((uint)seq.Length, seq, Marshal.SizeOf<Win.INPUT>());

            var grabbed = "";
            for (var i = 0; i < 12; i++)
            {
                await Task.Delay(35, c);
                grabbed = Read();
                if (grabbed.Length > 0) break;
            }
            return (grabbed, app);
        }
        finally
        {
            if (saved.Length > 0) Write(saved); else Clear();
        }
    }

    /// <summary>Replaces the active selection in the target non-Nexus window by pasting text, then restores the previous clipboard.</summary>
    public static async Task<Outcome> PasteOverAsync(string replacement, string? appHint = null, CancellationToken c = default)
    {
        if (!HandsService.InputArmed) return new(true, "Replaced selection (test mode).", true);
        var target = (!string.IsNullOrWhiteSpace(appHint) ? Desk.Find(appHint) : null) ?? Desk.Working();
        if (target == null || Desk.Own.Contains(target.Pid)) return new(false, "I couldn't find the target window to paste into.");
        if (Win.GetForegroundWindow() != target.Handle)
        {
            if (!await Desk.Focus(target.Handle, c)) return new(false, "I couldn't refocus that window.");
            await Task.Delay(60, c);
        }
        var saved = Read();
        try
        {
            var w = Write(replacement);
            if (!w.Ok) return w;
            await Task.Delay(30, c);
            static Win.INPUT Vk(ushort v, bool up) => new() { Type = 1, K = new() { Vk = v, Flags = up ? 2u : 0u } };
            Win.INPUT[] seq = [Vk(0x11, false), Vk(0x56, false), Vk(0x56, true), Vk(0x11, true)]; // Ctrl+V
            Win.SendInput((uint)seq.Length, seq, Marshal.SizeOf<Win.INPUT>());
            await Task.Delay(120, c);
            return new(true, $"Replaced the selection in {Desk.Name(target)}.", true);
        }
        finally
        {
            if (saved.Length > 0) Write(saved); else Clear();
        }
    }

    /// <summary>Copies the active browser tab's URL (Ctrl+L, Ctrl+C, Esc) and restores the previous clipboard.</summary>
    public static async Task<string?> CaptureBrowserUrlAsync(nint window, CancellationToken c = default)
    {
        if (!HandsService.InputArmed || window == 0) return null;
        if (Win.GetForegroundWindow() != window)
        {
            if (!await Desk.Focus(window, c)) return null;
            await Task.Delay(70, c);
        }
        var saved = Read();
        try
        {
            Clear();
            await Task.Delay(25, c);
            static Win.INPUT Vk(ushort v, bool up) => new() { Type = 1, K = new() { Vk = v, Flags = up ? 2u : 0u } };
            Win.INPUT[] selAddr = [Vk(0x11, false), Vk(0x4C, false), Vk(0x4C, true), Vk(0x11, true)]; // Ctrl+L
            Win.SendInput((uint)selAddr.Length, selAddr, Marshal.SizeOf<Win.INPUT>());
            await Task.Delay(75, c);
            Win.INPUT[] copy = [Vk(0x11, false), Vk(0x43, false), Vk(0x43, true), Vk(0x11, true)]; // Ctrl+C
            Win.SendInput((uint)copy.Length, copy, Marshal.SizeOf<Win.INPUT>());
            var grabbed = "";
            for (var i = 0; i < 10; i++)
            {
                await Task.Delay(35, c);
                grabbed = Read().Trim();
                if (grabbed.Length > 0) break;
            }
            Win.INPUT[] esc = [Vk(0x1B, false), Vk(0x1B, true)]; // Escape restores page focus
            Win.SendInput((uint)esc.Length, esc, Marshal.SizeOf<Win.INPUT>());
            return Uri.TryCreate(grabbed, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" ? grabbed : null;
        }
        finally
        {
            if (saved.Length > 0) Write(saved); else Clear();
        }
    }
}

/// <summary>Switches Windows between Light and Dark theme live and notifies running apps.</summary>
public static class SystemTheme
{
    const string KeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint SendMessageTimeout(nint hWnd, uint msg, nint wParam, string lParam, uint flags, uint timeout, out nint result);

    /// <summary>True if dark mode is currently enabled.</summary>
    public static bool IsDark()
    {
        using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(KeyPath, false);
        var apps = k?.GetValue("AppsUseLightTheme");
        return apps is int v && v == 0;
    }

    public static Outcome SetDark(bool dark)
    {
        if (!HandsService.InputArmed) return new(true, dark ? "Dark mode enabled (test mode)." : "Light mode enabled (test mode).", true);
        using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(KeyPath, true);
        var val = dark ? 0 : 1;
        k.SetValue("AppsUseLightTheme", val, Microsoft.Win32.RegistryValueKind.DWord);
        k.SetValue("SystemUsesLightTheme", val, Microsoft.Win32.RegistryValueKind.DWord);
        SendMessageTimeout(0xFFFF, 0x001A, 0, "ImmersiveColorSet", 2, 500, out _); // HWND_BROADCAST, WM_SETTINGCHANGE
        var ok = IsDark() == dark;
        return new(true, dark ? "Dark mode is on." : "Light mode is on.", ok, new { dark });
    }
}

/// <summary>Per-app Windows Core Audio volume mixer (mute, unmute, set level by app/process name).</summary>
public static class AppSound
{
    static readonly Lock Gate = new();
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessMgr2
    {
        int GetAudioSessionControl(nint g, uint f, out nint c);
        int GetSimpleAudioVolume(nint g, uint f, out nint v);
        int GetSessionEnumerator(out IAudioSessEnum e);
    }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessEnum { int GetCount(out int count); int GetSession(int index, out IAudioSessCtrl ctrl); }
    [ComImport, Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessCtrl
    {
        int GetState(out int state);
        int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name, nint ctx);
        int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string path);
        int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path, nint ctx);
        int GetGroupingParam(out Guid g);
        int SetGroupingParam(ref Guid g, nint ctx);
        int RegisterAudioSessionNotification(nint n);
        int UnregisterAudioSessionNotification(nint n);
    }
    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessCtrl2
    {
        int GetState(out int state);
        int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name, nint ctx);
        int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path);
        int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path, nint ctx);
        int GetGroupingParam(out Guid g);
        int SetGroupingParam(ref Guid g, nint ctx);
        int RegisterAudioSessionNotification(nint n);
        int UnregisterAudioSessionNotification(nint n);
        int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
        int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
        int GetProcessId(out uint pid);
        int IsSystemSoundsSession();
        int SetDuckingPreference(bool optOut);
    }
    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISimpleAudioVol
    {
        int SetMasterVolume(float level, nint ctx);
        int GetMasterVolume(out float level);
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, nint ctx);
        int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    static readonly Dictionary<string, string[]> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["chrome"] = ["chrome"], ["google chrome"] = ["chrome"], ["edge"] = ["msedge"], ["brave"] = ["brave"],
        ["firefox"] = ["firefox"], ["spotify"] = ["spotify"], ["discord"] = ["discord"],
        ["vlc"] = ["vlc"], ["vscode"] = ["code"], ["vs code"] = ["code"], ["teams"] = ["teams", "ms-teams"],
        ["zoom"] = ["zoom"], ["steam"] = ["steam"], ["whatsapp"] = ["whatsapp"], ["telegram"] = ["telegram"],
    };

    static bool Matches(string procName, string query)
    {
        var q = query.Trim().ToLowerInvariant();
        if (Aliases.TryGetValue(q, out var list) && list.Any(a => procName.Equals(a, StringComparison.OrdinalIgnoreCase))) return true;
        return procName.Contains(q, StringComparison.OrdinalIgnoreCase) || q.Contains(procName, StringComparison.OrdinalIgnoreCase);
    }

    public static (int Level, bool Muted, string Matched, int Count)? Read(string appName)
    {
        if (!HandsService.InputArmed) return null;
        return WithSessions<(int Level, bool Muted, string Matched, int Count)?>(sessions =>
        {
            var hits = sessions.Where(s => Matches(s.Name, appName)).ToList();
            if (hits.Count == 0) return null;
            var v = hits[0].Vol; v.GetMasterVolume(out var f); v.GetMute(out var m);
            return ((int)Math.Round(f * 100), m, hits[0].Name, hits.Count);
        });
    }

    public static Outcome Set(string appName, int? level = null, bool? mute = null)
    {
        if (!HandsService.InputArmed) return new(true, $"Updated {appName} audio (test mode).", true);
        return WithSessions<Outcome>(sessions =>
        {
            var hits = sessions.Where(s => Matches(s.Name, appName)).ToList();
            if (hits.Count == 0) return new Outcome(false, $"I couldn't find an active audio session for {appName}. Make sure it's open and has played audio.");
            foreach (var h in hits)
            {
                if (level is { } l) { Marshal.ThrowExceptionForHR(h.Vol.SetMasterVolume(Math.Clamp(l, 0, 100) / 100f, 0)); if (l > 0 && mute == null) h.Vol.SetMute(false, 0); }
                if (mute is { } m) Marshal.ThrowExceptionForHR(h.Vol.SetMute(m, 0));
            }
            var nice = hits[0].Name;
            hits[0].Vol.GetMasterVolume(out var nowF); hits[0].Vol.GetMute(out var nowM);
            var now = (int)Math.Round(nowF * 100);
            var msg = mute == true ? $"Muted {nice}." : mute == false && level == null ? $"Unmuted {nice} ({now}%)." : $"{nice} volume set to {now}%.";
            return new Outcome(true, msg, true, new { app = nice, now, muted = nowM });
        });
    }

    static T WithSessions<T>(Func<List<(string Name, uint Pid, ISimpleAudioVol Vol)>, T> fn)
    {
        lock (Gate)
        {
            var en = (IMmDeviceEnumerator)new MmDeviceEnumerator();
            if (en.GetDefaultAudioEndpoint(0, 1, out var dev) != 0) throw new InvalidOperationException("No speakers connected.");
            var mgrId = typeof(IAudioSessMgr2).GUID;
            Marshal.ThrowExceptionForHR(dev.Activate(ref mgrId, 23, 0, out var mgrObj));
            var mgr = (IAudioSessMgr2)mgrObj;
            Marshal.ThrowExceptionForHR(mgr.GetSessionEnumerator(out var se));
            Marshal.ThrowExceptionForHR(se.GetCount(out var count));
            var list = new List<(string Name, uint Pid, ISimpleAudioVol Vol)>();
            var toRelease = new List<object>();
            try
            {
                for (var i = 0; i < count; i++)
                {
                    if (se.GetSession(i, out var ctrl) != 0 || ctrl == null) continue;
                    toRelease.Add(ctrl);
                    if (ctrl is not IAudioSessCtrl2 c2 || ctrl is not ISimpleAudioVol vol) continue;
                    if (c2.GetProcessId(out var pid) != 0 || pid == 0) continue;
                    string name;
                    try { name = Process.GetProcessById((int)pid).ProcessName; }
                    catch (ArgumentException) { continue; }
                    list.Add((name, pid, vol));
                }
                return fn(list);
            }
            finally
            {
                foreach (var o in toRelease) Marshal.ReleaseComObject(o);
                Marshal.ReleaseComObject(se);
                Marshal.ReleaseComObject(mgrObj);
                Marshal.ReleaseComObject(dev);
            }
        }
    }
}
