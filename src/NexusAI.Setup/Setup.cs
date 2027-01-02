// The installer and the uninstaller. One file, compiled with the C# compiler that is part of Windows (C# 5, .NET Framework 4.8),
// so it runs on any Windows 10 or 11 PC without anything else. The installer carries the program as a zip inside itself.
// It needs no administrator rights: everything goes to the user's own account, and it removes only files it wrote itself.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Nexus AI Setup")]
[assembly: AssemblyProduct("Nexus AI")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

static class Setup
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Nexus AI"; const string List = "installed.txt";
    public static string Version { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); } }
    public static string Home { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NexusAI"); } }
    static string Menu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Nexus AI.lnk"); } }
    static string Desk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Nexus AI.lnk"); } }
    static string Boot { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Nexus AI.lnk"); } }

    [DllImport("ntdll.dll")] static extern int RtlGetVersion(ref OS v);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct OS { public int Size, Major, Minor, Build, Platform; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Pack; }
    static int Build() { var v = new OS(); v.Size = Marshal.SizeOf(v); return RtlGetVersion(ref v) == 0 ? v.Build : 0; }
    static Stream Payload() { return Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"); }

    // Nexus AI-Setup.exe                        the normal window
    // Nexus AI-Setup.exe /S [/D=folder] [/N]    without a window; /N leaves shortcuts and Windows' list of apps alone
    // Uninstall.exe [/S] [/ALL]               /ALL also deletes the memory, keys and downloaded models
    [STAThread] static int Main(string[] a)
    {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        var silent = a.Contains("/S"); var plain = a.Contains("/N"); var at = a.Where(x => x.StartsWith("/D=")).Select(x => x.Substring(3)).FirstOrDefault(); bool remove; using (var p = Payload()) remove = p == null;
        try
        {
            if (remove)
            {
                var here = a.Where(x => x.StartsWith("/FROM=")).Select(x => x.Substring(6)).FirstOrDefault();
                // A program can't delete itself while it runs, so a copy in the temporary folder does the work.
                if (here == null)
                {
                    here = Path.GetDirectoryName(Application.ExecutablePath); if (!File.Exists(Path.Combine(here, List))) throw new InvalidOperationException("This isn't an installed copy of Nexus AI.");
                    var copy = Path.Combine(Path.GetTempPath(), "Nexus AI-Uninstall-" + Guid.NewGuid().ToString("n").Substring(0, 8) + ".exe"); File.Copy(Application.ExecutablePath, copy);
                    Process.Start(new ProcessStartInfo(copy, "\"/FROM=" + here + "\" " + string.Join(" ", a)) { UseShellExecute = false, WorkingDirectory = Path.GetTempPath() }); return 0; // and this one ends at once, or its own file could not go
                }
                if (silent) { Remove(here, a.Contains("/ALL"), plain); return 0; } Application.Run(new Window(true, here)); return 0;
            }
            if (!Environment.Is64BitOperatingSystem || Build() < 19041) throw new InvalidOperationException("Nexus AI needs 64-bit Windows 11, or Windows 10 version 2004 or newer.");
            if (silent) { Install(at ?? Default(), !plain, !plain, false, delegate { }); return 0; } Application.Run(new Window(false, at ?? Default())); return 0;
        }
        catch (Exception e) { if (silent) { Console.Error.WriteLine(e.Message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "Nexus AI-setup-error.txt"), e.ToString()); } else MessageBox.Show(e.Message, "Nexus AI", MessageBoxButtons.OK, MessageBoxIcon.Warning); return 1; }
    }

    public static string Default()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(Key)) { var was = k == null ? null : k.GetValue("InstallLocation") as string; if (!string.IsNullOrEmpty(was) && File.Exists(Path.Combine(was, List))) return was; }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Nexus AI");
    }
    /// <summary>Never mixes itself into a folder that already holds someone else's files.</summary>
    public static string Proper(string dir)
    {
        dir = Path.GetFullPath(dir.Trim()); if (File.Exists(Path.Combine(dir, List)) || !Directory.Exists(dir) || !Directory.EnumerateFileSystemEntries(dir).Any()) return dir;
        var own = Path.Combine(dir, "Nexus AI"); if (File.Exists(Path.Combine(own, List)) || !Directory.Exists(own) || !Directory.EnumerateFileSystemEntries(own).Any()) return own; throw new InvalidOperationException("That folder already has other files in it. Choose an empty one.");
    }

    /// <summary>Asks a running copy to close, and only then ends what is left of it. Only programs from this very folder are touched.</summary>
    static void Quit(string dir)
    {
        var cli = Path.Combine(dir, "app", "nexus-cli.exe"); Func<List<Process>> mine = () => Process.GetProcesses().Where(p => { try { return p.MainModule.FileName.StartsWith(dir.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase) && p.Id != Process.GetCurrentProcess().Id; } catch { return false; } }).ToList();
        if (mine().Count == 0) return; if (File.Exists(cli)) try { using (var q = Process.Start(new ProcessStartInfo(cli, "quit") { UseShellExecute = false, CreateNoWindow = true })) q.WaitForExit(6000); } catch (System.ComponentModel.Win32Exception) { }
        for (int i = 0; i < 25 && mine().Count > 0; i++) Thread.Sleep(200); foreach (var p in mine()) try { p.Kill(); p.WaitForExit(4000); } catch (Exception e) { if (!(e is InvalidOperationException || e is System.ComponentModel.Win32Exception)) throw; }
    }

    public static void Install(string dir, bool menu, bool desktop, bool startup, Action<int> step)
    {
        dir = Proper(dir); var need = 0L; using (var s = Payload()) using (var z = new ZipArchive(s)) need = z.Entries.Sum(e => e.Length);
        var drive = new DriveInfo(Path.GetPathRoot(dir)); if (drive.AvailableFreeSpace < need + 200000000) throw new InvalidOperationException("There isn't enough room on " + drive.Name + " Nexus AI needs about " + (need / 1000000 + 200) + " MB.");
        var list = Path.Combine(dir, List); var before = File.Exists(list) ? File.ReadAllLines(list) : new string[0]; if (before.Length > 0) Quit(dir); Directory.CreateDirectory(dir); var root = dir.TrimEnd('\\') + "\\"; var now = new List<string>(); var done = 0L;
        // Written before the files, so that even an interrupted installation can be removed completely.
        using (var s = Payload()) using (var z = new ZipArchive(s))
        {
            foreach (var e in z.Entries) if (e.Name.Length > 0) now.Add(e.FullName.Replace('/', '\\')); File.WriteAllLines(list, before.Union(now).ToArray());
            foreach (var e in z.Entries)
            {
                if (e.Name.Length == 0) continue; var to = Path.GetFullPath(Path.Combine(dir, e.FullName.Replace('/', '\\'))); if (!to.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The installer is damaged. Download it again.");
                Directory.CreateDirectory(Path.GetDirectoryName(to)); e.ExtractToFile(to, true); done += e.Length; step((int)(done * 100 / need));
            }
        }
        foreach (var old in before.Except(now, StringComparer.OrdinalIgnoreCase)) Delete(root, old); File.WriteAllLines(list, now.ToArray()); var exe = Path.Combine(dir, "app", "NexusAISpatial.exe");
        if (!menu) return; Link(Menu, exe, ""); if (desktop) Link(Desk, exe, ""); if (startup) Link(Boot, exe, "--quiet-start --rest");
        using (var k = Registry.CurrentUser.CreateSubKey(Key))
        {
            var un = Path.Combine(dir, "Uninstall.exe"); k.SetValue("DisplayName", "Nexus AI"); k.SetValue("DisplayVersion", Version); k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", dir); k.SetValue("UninstallString", "\"" + un + "\""); k.SetValue("QuietUninstallString", "\"" + un + "\" /S"); k.SetValue("EstimatedSize", (int)(need / 1024), RegistryValueKind.DWord); k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
    }

    static void Link(string at, string exe, string args)
    {
        var t = Type.GetTypeFromProgID("WScript.Shell"); var shell = Activator.CreateInstance(t); var l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { at }); Action<string, string> set = (n, v) => l.GetType().InvokeMember(n, BindingFlags.SetProperty, null, l, new object[] { v });
        set("TargetPath", exe); set("Arguments", args); set("WorkingDirectory", Path.GetDirectoryName(exe)); set("Description", "Nexus AI"); l.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
    }
    /// <summary>A shortcut is ours only if it leads into this folder.</summary>
    static void Unlink(string at, string dir)
    {
        if (!File.Exists(at)) return; var t = Type.GetTypeFromProgID("WScript.Shell"); var shell = Activator.CreateInstance(t); var l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { at }); var to = l.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, l, null) as string ?? "";
        if (to.StartsWith(dir.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) File.Delete(at);
    }

    static void Delete(string root, string f)
    {
        var p = Path.GetFullPath(Path.Combine(root, f)); if (!p.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return; for (int i = 0; File.Exists(p); i++) try { File.SetAttributes(p, FileAttributes.Normal); File.Delete(p); } catch (Exception e) { if (i > 15 || !(e is IOException || e is UnauthorizedAccessException)) throw; Thread.Sleep(200); }
        for (var d = Path.GetDirectoryName(p); d.Length >= root.Length && Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any(); d = Path.GetDirectoryName(d)) Directory.Delete(d);
    }

    public static void Remove(string dir, bool all, bool plain)
    {
        var list = Path.Combine(dir, List); if (!File.Exists(list)) throw new InvalidOperationException("This isn't an installed copy of Nexus AI."); var root = Path.GetFullPath(dir).TrimEnd('\\') + "\\"; Quit(dir);
        foreach (var f in File.ReadAllLines(list).Where(x => x.Length > 0)) Delete(root, f); foreach (var log in new[] { "app\\spatial.log", "app\\shell.log" }) Delete(root, log); Delete(root, List); if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
        if (!plain) { Unlink(Menu, dir); Unlink(Desk, dir); Unlink(Boot, dir); Registry.CurrentUser.DeleteSubKeyTree(Key, false); }
        if (all && !plain) foreach (var d in new[] { "data", "models" }) { var p = Path.Combine(Home, d); if (Directory.Exists(p)) Directory.Delete(p, true); }
    }
}

sealed class Window : Form
{
    static readonly Color Ground = Color.FromArgb(10, 14, 20);
    static readonly Color Surface = Color.FromArgb(17, 23, 32);
    static readonly Color InputBg = Color.FromArgb(21, 28, 39);
    static readonly Color Hairline = Color.FromArgb(36, 46, 61);
    static readonly Color BorderSoft = Color.FromArgb(58, 72, 92);
    static readonly Color Ice = Color.FromArgb(241, 246, 251);
    static readonly Color Mist = Color.FromArgb(156, 168, 182);
    static readonly Color Dim = Color.FromArgb(118, 132, 148);
    static readonly Color Blue = Color.FromArgb(56, 189, 248);
    static readonly Color BlueHover = Color.FromArgb(102, 206, 252);
    static readonly Color Good = Color.FromArgb(92, 214, 152);
    static readonly Color Amber = Color.FromArgb(245, 184, 92);
    static readonly Color Track = Color.FromArgb(28, 37, 50);

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);

    readonly float _scale;
    readonly Label _say, _pct;
    readonly Button _go, _cancel, _change;
    readonly TextBox _dir;
    readonly CheckBox _a, _b, _c;
    readonly Panel _bar, _fill;
    readonly bool _remove;
    bool _busy, _done, _dirFocus;
    string _at;

    int Px(int n) { return (int)Math.Round(n * _scale); }

    public Window(bool remove, string dir)
    {
        _remove = remove;
        _at = dir;
        using (var g = CreateGraphics()) _scale = g.DpiX > 0 ? g.DpiX / 96f : 1f;

        Text = remove ? "Uninstall Nexus AI" : "Nexus AI Setup";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = true;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Ground;
        ForeColor = Ice;
        Font = new Font("Segoe UI", 9.5f);
        DoubleBuffered = true;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ClientSize = new Size(Px(620), Px(remove ? 360 : 456));

        var accent = new Panel { Dock = DockStyle.Top, Height = Math.Max(3, Px(3)), BackColor = remove ? Amber : Blue };

        // Header band
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = Px(94),
            BackColor = Surface,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(Px(32), Px(20), Px(32), Px(20)),
            Margin = Padding.Empty
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(58)));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var logo = new PictureBox
        {
            Size = new Size(Px(44), Px(44)),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent,
            Anchor = AnchorStyles.Left,
            Margin = Padding.Empty
        };
        if (Icon != null)
        {
            try { logo.Image = new Icon(Icon, new Size(64, 64)).ToBitmap(); }
            catch { logo.Image = Icon.ToBitmap(); }
        }
        header.Controls.Add(logo, 0, 0);

        var titleStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        titleStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        titleStack.RowStyles.Add(new RowStyle(SizeType.Percent, 58f));
        titleStack.RowStyles.Add(new RowStyle(SizeType.Percent, 42f));
        titleStack.Controls.Add(new Label
        {
            Text = "Nexus AI",
            Font = new Font("Segoe UI", 18.5f, FontStyle.Bold),
            ForeColor = Ice,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft,
            UseMnemonic = false,
            Margin = Padding.Empty
        }, 0, 0);
        titleStack.Controls.Add(new Label
        {
            Text = remove ? "Uninstall from this PC" : "Version " + Setup.Version + "  \u00B7  Personal AI assistant for Windows",
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Mist,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.TopLeft,
            UseMnemonic = false,
            Margin = new Padding(0, Px(2), 0, 0)
        }, 0, 1);
        header.Controls.Add(titleStack, 1, 0);

        var headerLine = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Hairline };

        // Footer bar (docked Bottom so header/footer stay locked flush)
        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = Px(68),
            BackColor = Surface,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(Px(32), Px(14), Px(32), Px(14)),
            Margin = Padding.Empty
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        footer.Controls.Add(new Label
        {
            Text = remove ? "Your personal files are untouched." : "No admin rights needed  \u00B7  Per-user install",
            Font = new Font("Segoe UI", 8.75f),
            ForeColor = Dim,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false,
            Margin = Padding.Empty
        }, 0, 0);

        var actions = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Anchor = AnchorStyles.Right,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _cancel = MakeButton("Cancel", Px(92), Px(38), false);
        _cancel.Margin = new Padding(0, 0, Px(10), 0);
        _cancel.Click += delegate { if (!_busy) Close(); };
        _go = MakeButton(remove ? "Remove" : "Install", Px(126), Px(38), true);
        _go.Margin = Padding.Empty;
        _go.Click += async delegate { await Go(); };
        actions.Controls.Add(_cancel);
        actions.Controls.Add(_go);
        footer.Controls.Add(actions, 1, 0);

        var footerLine = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Hairline };

        // Main content area (exact uniform 32px left/right margins)
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = Ground,
            ColumnCount = 1,
            Padding = new Padding(Px(32), Px(24), Px(32), Px(18)),
            Margin = Padding.Empty
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        if (!remove)
        {
            body.RowCount = 5;
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(24))); // label
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(46))); // path + Change button
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(108))); // checkboxes
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(16))); // progress bar
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100f)); // status row

            body.Controls.Add(new Label
            {
                Text = "Install location",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Mist,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomLeft,
                Margin = new Padding(0, 0, 0, Px(4)),
                UseMnemonic = false
            }, 0, 0);

            var pathRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(112)));
            pathRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var dirBox = new Panel
            {
                Height = Px(38),
                Dock = DockStyle.None,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                BackColor = InputBg,
                Padding = new Padding(Px(11), 0, Px(11), 0),
                Margin = new Padding(0, 0, Px(10), 0)
            };
            var dirWrap = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 1,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = Color.Transparent
            };
            dirWrap.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            dirWrap.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _dir = new TextBox
            {
                Text = dir,
                Dock = DockStyle.None,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                BackColor = InputBg,
                ForeColor = Ice,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.75f),
                Margin = Padding.Empty,
                AccessibleName = "Install location"
            };
            _dir.GotFocus += delegate { _dirFocus = true; dirBox.Invalidate(); };
            _dir.LostFocus += delegate { _dirFocus = false; dirBox.Invalidate(); };
            dirWrap.Controls.Add(_dir, 0, 0);
            dirBox.Controls.Add(dirWrap);
            dirBox.Paint += (s, e) =>
            {
                using (var pen = new Pen(_dirFocus ? Blue : BorderSoft, 1f))
                    e.Graphics.DrawRectangle(pen, 0, 0, dirBox.Width - 1, dirBox.Height - 1);
            };
            pathRow.Controls.Add(dirBox, 0, 0);

            _change = MakeButton("Change\u2026", Px(102), Px(38), false);
            _change.Anchor = AnchorStyles.Right;
            _change.Margin = Padding.Empty;
            _change.Click += delegate
            {
                using (var d = new FolderBrowserDialog { Description = "Choose where to install Nexus AI:" })
                {
                    if (d.ShowDialog(this) == DialogResult.OK)
                    {
                        try { _dir.Text = Setup.Proper(d.SelectedPath); _say.ForeColor = Mist; _say.Text = "Ready to install."; }
                        catch (Exception ex) { _say.ForeColor = Amber; _say.Text = ex.Message; }
                    }
                }
            };
            pathRow.Controls.Add(_change, 1, 0);
            body.Controls.Add(pathRow, 0, 1);

            var opts = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(0, Px(14), 0, Px(6)),
                Margin = Padding.Empty
            };
            opts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            opts.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            opts.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
            opts.RowStyles.Add(new RowStyle(SizeType.Percent, 33.34f));

            _a = MakeCheck("Create a desktop shortcut", true);
            _b = MakeCheck("Start automatically with Windows", false);
            _c = MakeCheck("Launch Nexus AI when finished", true);
            opts.Controls.Add(_a, 0, 0);
            opts.Controls.Add(_b, 0, 1);
            opts.Controls.Add(_c, 0, 2);
            body.Controls.Add(opts, 0, 2);
        }
        else
        {
            body.RowCount = 4;
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(46))); // description
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(42))); // checkbox
            body.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(16))); // progress bar
            body.RowStyles.Add(new RowStyle(SizeType.Percent, 100f)); // status

            body.Controls.Add(new Label
            {
                Text = "This will remove the Nexus AI application and its shortcuts from this PC.\nAny files or projects you created yourself are kept safe.",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Mist,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopLeft,
                UseMnemonic = false,
                Margin = Padding.Empty
            }, 0, 0);

            _a = MakeCheck("Also delete my memory, saved API keys and downloaded models", false);
            body.Controls.Add(_a, 0, 1);
        }

        // Progress bar row
        var barHost = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, Px(6), 0, Px(4)) };
        _bar = new Panel { Dock = DockStyle.Top, Height = Math.Max(6, Px(6)), BackColor = Track };
        _fill = new Panel { Left = 0, Top = 0, Width = 0, Height = Math.Max(6, Px(6)), BackColor = remove ? Amber : Blue };
        _bar.Controls.Add(_fill);
        barHost.Controls.Add(_bar);

        // Status + percentage row
        var statusRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, Px(4), 0, 0),
            Padding = Padding.Empty
        };
        statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        statusRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _say = new Label
        {
            Text = remove ? "Click Remove to uninstall Nexus AI." : "Ready to install. After setup, paste one free AI key or choose an offline model.",
            Font = new Font("Segoe UI", 9.25f),
            ForeColor = Mist,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.TopLeft,
            UseMnemonic = false,
            Margin = Padding.Empty
        };
        _pct = new Label
        {
            Text = "",
            Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
            ForeColor = Blue,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Margin = new Padding(Px(12), 0, 0, 0),
            UseMnemonic = false
        };
        statusRow.Controls.Add(_say, 0, 0);
        statusRow.Controls.Add(_pct, 1, 0);

        int barRow = remove ? 2 : 3;
        body.Controls.Add(barHost, 0, barRow);
        body.Controls.Add(statusRow, 0, barRow + 1);

        // WinForms dock z-order: Fill first, then lines, then header/footer, then top accent
        Controls.Add(body);
        Controls.Add(headerLine);
        Controls.Add(header);
        Controls.Add(footerLine);
        Controls.Add(footer);
        Controls.Add(accent);

        AcceptButton = _go;
        CancelButton = _cancel;
        Shown += delegate { ActiveControl = _go; if (_dir != null) _dir.SelectionLength = 0; };
        HandleCreated += delegate
        {
            int on = 1, groundBgr = 0x00140E0A;
            DwmSetWindowAttribute(Handle, 20, ref on, 4);
            DwmSetWindowAttribute(Handle, 35, ref groundBgr, 4);
        };
        FormClosing += (s, e) => { if (_busy) e.Cancel = true; };
    }

    CheckBox MakeCheck(string text, bool on)
    {
        return new CheckBox
        {
            Text = text,
            Checked = on,
            Dock = DockStyle.Fill,
            CheckAlign = ContentAlignment.MiddleLeft,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Ice,
            BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 9.75f),
            UseMnemonic = false,
            Margin = Padding.Empty,
            Padding = new Padding(Px(2), 0, 0, 0)
        };
    }

    Button MakeButton(string text, int w, int h, bool primary)
    {
        var baseBg = primary ? (_remove ? Amber : Blue) : Surface;
        var hoverBg = primary ? (_remove ? Color.FromArgb(250, 204, 128) : BlueHover) : Color.FromArgb(28, 37, 50);
        var b = new Button
        {
            Text = text,
            Width = w,
            Height = h,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, primary ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = primary ? Ground : Ice,
            BackColor = baseBg,
            Cursor = Cursors.Hand,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleCenter,
            TabStop = true
        };
        b.FlatAppearance.BorderSize = primary ? 0 : 1;
        b.FlatAppearance.BorderColor = BorderSoft;
        b.FlatAppearance.MouseOverBackColor = hoverBg;
        b.FlatAppearance.MouseDownBackColor = primary ? baseBg : Color.FromArgb(36, 46, 61);
        return b;
    }

    void SetInputsEnabled(bool on)
    {
        if (_dir != null) _dir.Enabled = on;
        if (_change != null) _change.Enabled = on;
        if (_a != null) _a.Enabled = on;
        if (_b != null) _b.Enabled = on;
        if (_c != null) _c.Enabled = on;
        _cancel.Enabled = on;
        _go.Enabled = on;
    }

    async Task Go()
    {
        if (_done) { Close(); return; }
        _busy = true;
        SetInputsEnabled(false);
        _fill.BackColor = _remove ? Amber : Blue;
        _fill.Width = 0;
        _say.ForeColor = Mist;
        _say.Text = _remove ? "Removing Nexus AI\u2026" : "Installing Nexus AI\u2026";
        _pct.ForeColor = _remove ? Amber : Blue;
        _pct.Text = _remove ? "" : "0%";
        Exception bad = null;
        try
        {
            if (_remove)
            {
                var all = _a.Checked;
                await Task.Run(() => Setup.Remove(_at, all, false));
                _fill.Width = _bar.Width;
                _fill.BackColor = Good;
                _say.ForeColor = Good;
                _say.Text = all ? "Nexus AI and all of its data have been removed." : "Nexus AI is removed. Your data is still in " + Setup.Home;
            }
            else
            {
                _at = Setup.Proper(_dir.Text);
                _dir.Text = _at;
                bool desk = _a.Checked, boot = _b.Checked;
                var last = -1;
                Action<int> step = n =>
                {
                    if (n == last) return;
                    last = n;
                    BeginInvoke((Action)(() =>
                    {
                        _fill.Width = _bar.Width * Math.Min(100, Math.Max(0, n)) / 100;
                        _pct.Text = n + "%";
                    }));
                };
                await Task.Run(() => Setup.Install(_at, true, desk, boot, step));
                _fill.Width = _bar.Width;
                _fill.BackColor = Good;
                _pct.ForeColor = Good;
                _pct.Text = "100%";
                _say.ForeColor = Good;
                _say.Text = "Installed successfully! Find Nexus AI in your Start menu.";
                if (_c.Checked)
                    Process.Start(new ProcessStartInfo(Path.Combine(_at, "app", "NexusAISpatial.exe")) { UseShellExecute = false, WorkingDirectory = Path.Combine(_at, "app") });
            }
            _done = true;
            _cancel.Visible = false;
            _go.Text = "Close";
            _go.BackColor = Good;
            _go.FlatAppearance.MouseOverBackColor = Color.FromArgb(124, 228, 174);
            _go.Enabled = true;
        }
        catch (Exception e) { bad = e; }
        if (bad != null)
        {
            _say.ForeColor = Amber;
            _say.Text = bad.Message;
            _pct.Text = "";
            SetInputsEnabled(true);
        }
        _busy = false;
    }
}
