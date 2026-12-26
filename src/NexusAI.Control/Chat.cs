using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using NexusAI.Core;
using static NexusAI.Control.Kit;

namespace NexusAI.Control;

sealed partial class Window_
{
    string? _attachedPath;
    bool _chatSpeak = true;

    static string EnsureReadableStudyFile(string sourcePath)
    {
        var full = Path.GetFullPath(sourcePath);
        var userFolders = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
            Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
        }.Where(d => !string.IsNullOrWhiteSpace(d));

        if (userFolders.Any(r => full.StartsWith(Path.TrimEndingDirectorySeparator(Path.GetFullPath(r)) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)))
            return full;

        var destDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Nexus Study");
        Directory.CreateDirectory(destDir);
        var dest = Path.Combine(destDir, Path.GetFileName(full));
        if (!string.Equals(full, dest, StringComparison.OrdinalIgnoreCase))
            File.Copy(full, dest, overwrite: true);
        return dest;
    }

    async Task Chat()
    {
        Brush ownerBg = new SolidColorBrush(Color.FromRgb(0x1C, 0x26, 0x35)); ownerBg.Freeze();
        Brush nexusBg = new SolidColorBrush(Color.FromRgb(0x14, 0x18, 0x20)); nexusBg.Freeze();
        Brush chipBg = new SolidColorBrush(Color.FromRgb(0x16, 0x2A, 0x33)); chipBg.Freeze();
        Brush borderCol = new SolidColorBrush(Color.FromRgb(0x2B, 0x34, 0x40)); borderCol.Freeze();

        var root = new Grid { Width = Math.Min(860, Math.Max(480, _scroll.ActualWidth - 40)), Height = Math.Max(420, _scroll.ActualHeight - 16) };
        root.RowDefinitions.Add(new() { Height = GridLength.Auto }); // header + search
        root.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) }); // messages
        root.RowDefinitions.Add(new() { Height = GridLength.Auto }); // attachment chip
        root.RowDefinitions.Add(new() { Height = GridLength.Auto }); // composer

        _scroll.SizeChanged += (_, e) =>
        {
            if (_at != "Chat") return;
            root.Width = Math.Min(860, Math.Max(480, e.NewSize.Width - 40));
            root.Height = Math.Max(420, e.NewSize.Height - 16);
        };

        // --- Header row ---
        var header = new DockPanel { Margin = new(0, 0, 0, 12), LastChildFill = false };
        var titleBlock = new StackPanel { Orientation = Orientation.Vertical };
        var title = Text("Chat & Study Files", 24, Ice, FontWeights.SemiBold);
        var savedNote = Text("Auto-saved locally", 12, Faint);
        titleBlock.Children.Add(title);
        titleBlock.Children.Add(savedNote);
        DockPanel.SetDock(titleBlock, Dock.Left);
        header.Children.Add(titleBlock);

        var searchBox = new TextBox
        {
            Width = 180, Height = 30, FontSize = 14, Foreground = Ice, Background = nexusBg,
            BorderBrush = borderCol, BorderThickness = new(1), Padding = new(8, 4, 8, 4),
            VerticalContentAlignment = VerticalAlignment.Center, CaretBrush = Signal, FontFamily = Anek,
            Margin = new(10, 0, 0, 0),
        };
        AutomationProperties.SetName(searchBox, "Search conversation");

        var msgList = new StackPanel { Margin = new(0, 4, 8, 12) };
        var msgScroll = new ScrollViewer
        {
            Content = msgList, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new(0, 0, 6, 0),
        };
        msgScroll.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), Thin);

        var loadedLimit = 200;
        UIElement MakeBubble(JsonElement r)
        {
            var who = r.Str("who") ?? "owner";
            var isOwner = who == "owner";
            var text = r.Str("text") ?? "";
            var session = r.Str("session") ?? "";
            var stamp = When(r, "at");
            var meta = Text($"{(isOwner ? "You" : "Nexus AI")} · {stamp}{(session.Length > 0 ? $" · {session}" : "")}", 12, isOwner ? Signal : Faint);
            meta.HorizontalAlignment = isOwner ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            meta.Margin = new(4, 0, 4, 3);

            var body = new TextBox
            {
                Text = text, IsReadOnly = true, TextWrapping = TextWrapping.Wrap,
                BorderThickness = new(0), Background = Brushes.Transparent,
                Foreground = Ice, FontSize = 15, FontFamily = Anek, Padding = new(0),
                IsTabStop = false,
            };
            var bubble = new Border
            {
                Background = isOwner ? ownerBg : nexusBg,
                BorderBrush = isOwner ? Signal : borderCol,
                BorderThickness = new(1),
                CornerRadius = new(10),
                Padding = new(14, 10, 14, 10),
                MaxWidth = 620,
                HorizontalAlignment = isOwner ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                Child = body,
            };
            var item = new StackPanel
            {
                Margin = new(isOwner ? 60 : 0, 0, isOwner ? 0 : 60, 12),
                HorizontalAlignment = isOwner ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            };
            item.Children.Add(meta);
            item.Children.Add(bubble);
            return item;
        }

        async Task LoadTurns(string query = "", bool scrollEnd = true)
        {
            var rows = await Call("turns", new { query, limit = loadedLimit });
            var count = rows.GetArrayLength();
            msgList.Children.Clear();
            if (count == 0)
            {
                savedNote.Text = query.Length == 0 ? "Auto-saved locally" : "0 matches · auto-saved locally";
                msgList.Children.Add(Text(query.Length == 0 ? "No conversations yet. Ask anything or attach a college PDF below." : $"No messages match “{query}”.", 16, Mist).Gap(t: 24));
                return;
            }
            if (count >= loadedLimit && loadedLimit < 2000)
            {
                var older = Do("Load older messages", async () =>
                {
                    loadedLimit = Math.Min(2000, loadedLimit + 300);
                    await LoadTurns(searchBox.Text.Trim(), false);
                }, Signal, 13.5);
                older.HorizontalAlignment = HorizontalAlignment.Center;
                older.Margin = new(0, 0, 0, 12);
                msgList.Children.Add(older);
            }
            foreach (var r in rows.EnumerateArray()) msgList.Children.Add(MakeBubble(r));
            savedNote.Text = $"{count} shown · auto-saved in local history";
            if (scrollEnd) _ = Dispatcher.BeginInvoke(() => msgScroll.ScrollToEnd());
        }

        async Task ExportChat()
        {
            var query = searchBox.Text.Trim();
            var defaultDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Nexus Study");
            Directory.CreateDirectory(defaultDir);
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Save Nexus AI chat history",
                InitialDirectory = defaultDir,
                FileName = $"Nexus-Chat-{DateTime.Now:yyyy-MM-dd-HHmm}.md",
                Filter = "Markdown (*.md)|*.md|Text file (*.txt)|*.txt",
            };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var all = new List<JsonElement>();
                long before = long.MaxValue;
                while (true)
                {
                    var page = await Call("turns", new { query, limit = 1000, before });
                    var n = page.GetArrayLength();
                    if (n == 0) break;
                    var batch = page.EnumerateArray().Select(x => x.Clone()).ToList();
                    all.InsertRange(0, batch);
                    if (n < 1000) break;
                    var oldest = batch[0].Num("id");
                    if (oldest == null || (long)oldest >= before) break;
                    before = (long)oldest;
                }
                var md = dlg.FileName.EndsWith(".md", StringComparison.OrdinalIgnoreCase);
                var sb = new System.Text.StringBuilder();
                sb.AppendLine(md ? "# Nexus AI Chat History" : "NEXUS AI CHAT HISTORY");
                if (query.Length > 0) sb.AppendLine(md ? $"_Filter: {query}_" : $"Filter: {query}");
                sb.AppendLine(md ? $"_Exported: {DateTime.Now:yyyy-MM-dd HH:mm} ({all.Count} messages)_" : $"Exported: {DateTime.Now:yyyy-MM-dd HH:mm} ({all.Count} messages)");
                sb.AppendLine();
                foreach (var r in all)
                {
                    var speaker = (r.Str("who") ?? "owner") == "owner" ? "You" : "Nexus AI";
                    var session = r.Str("session") ?? "";
                    var stamp = When(r, "at");
                    var text = r.Str("text") ?? "";
                    if (md) sb.AppendLine($"**{speaker}** · {stamp}{(session.Length > 0 ? $" · {session}" : "")}  \n{text}\n");
                    else sb.AppendLine($"[{stamp}] {speaker}{(session.Length > 0 ? $" ({session})" : "")}:\n{text}\n");
                }
                await File.WriteAllTextAsync(dlg.FileName, sb.ToString(), System.Text.Encoding.UTF8);
                Say?.Invoke($"Saved {all.Count} messages to {Path.GetFileName(dlg.FileName)}.");
            }
            catch (Exception ex) { Say?.Invoke($"Couldn't save chat history: {ex.Message}"); }
        }

        var controls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        Button? speakToggle = null;
        speakToggle = Do(_chatSpeak ? "Voice: On" : "Voice: Off", () =>
        {
            _chatSpeak = !_chatSpeak;
            if (speakToggle != null) ((TextBlock)speakToggle.Content).Text = _chatSpeak ? "Voice: On" : "Voice: Off";
            return Task.CompletedTask;
        }, Mist, 14);
        speakToggle.Margin = new(0, 0, 12, 0);
        var saveBtn = Do("Save chat", ExportChat, Signal, 14);
        saveBtn.Margin = new(0, 0, 10, 0);
        var refreshBtn = Do("Refresh", () => LoadTurns(searchBox.Text.Trim()), Signal, 14);
        refreshBtn.Margin = new(0, 0, 8, 0);
        searchBox.KeyDown += async (_, e) => { if (e.Key == Key.Enter) { loadedLimit = 200; await LoadTurns(searchBox.Text.Trim(), false); } };
        controls.Children.Add(speakToggle);
        controls.Children.Add(saveBtn);
        controls.Children.Add(refreshBtn);
        controls.Children.Add(searchBox);
        DockPanel.SetDock(controls, Dock.Right);
        header.Children.Add(controls);

        Grid.SetRow(header, 0);
        root.Children.Add(header);

        Grid.SetRow(msgScroll, 1);
        root.Children.Add(msgScroll);

        // --- Attached file chip ---
        var chipPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new(0, 8, 0, 4), Visibility = Visibility.Collapsed };
        var chipText = Text("", 13.5, Signal);
        var chipRemove = Do("Remove", () => { _attachedPath = null; chipPanel.Visibility = Visibility.Collapsed; return Task.CompletedTask; }, Mist, 13);
        chipRemove.Margin = new(12, 0, 0, 0);
        var chip = new Border
        {
            Background = chipBg, BorderBrush = Signal, BorderThickness = new(1), CornerRadius = new(8),
            Padding = new(12, 5, 12, 5),
            Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { chipText, chipRemove } },
        };
        chipPanel.Children.Add(chip);
        Grid.SetRow(chipPanel, 2);
        root.Children.Add(chipPanel);

        // --- Composer row ---
        var composer = new Grid { Margin = new(0, 8, 0, 0) };
        composer.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        composer.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        composer.ColumnDefinitions.Add(new() { Width = GridLength.Auto });

        var attachBtn = Do("Attach file", () =>
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Attach a PDF, notes, or code file for Nexus AI",
                Filter = "Study & code files (*.pdf;*.txt;*.md;*.csv;*.py;*.cs;*.js;*.ts;*.jsx;*.tsx;*.java;*.c;*.cpp;*.h;*.html;*.css;*.sql;*.json;*.xml;*.yaml;*.yml;*.ps1;*.sh;*.go;*.rs)|*.pdf;*.txt;*.md;*.csv;*.py;*.cs;*.js;*.ts;*.jsx;*.tsx;*.java;*.c;*.cpp;*.h;*.html;*.css;*.sql;*.json;*.xml;*.yaml;*.yml;*.ps1;*.sh;*.go;*.rs|All files (*.*)|*.*",
            };
            if (dlg.ShowDialog(this) != true) return Task.CompletedTask;
            try
            {
                _attachedPath = EnsureReadableStudyFile(dlg.FileName);
                chipText.Text = $"Attached: {Path.GetFileName(_attachedPath)}";
                chipPanel.Visibility = Visibility.Visible;
                Say?.Invoke($"Attached {Path.GetFileName(_attachedPath)} — ask a question or press Send.");
            }
            catch (Exception ex) { Say?.Invoke($"Couldn't attach file: {ex.Message}"); }
            return Task.CompletedTask;
        }, Signal, 15);
        attachBtn.VerticalAlignment = VerticalAlignment.Center;
        attachBtn.Margin = new(0, 0, 12, 0);
        Grid.SetColumn(attachBtn, 0);
        composer.Children.Add(attachBtn);

        var input = new TextBox
        {
            AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 42, MaxHeight = 110,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, FontSize = 15, FontFamily = Anek,
            Foreground = Ice, Background = nexusBg, BorderBrush = borderCol, BorderThickness = new(1),
            Padding = new(12, 8, 12, 8), CaretBrush = Signal,
        };
        AutomationProperties.SetName(input, "Message Nexus AI");
        Grid.SetColumn(input, 1);
        composer.Children.Add(input);

        Button? sendBtn = null;
        async Task Send()
        {
            var raw = input.Text.Trim();
            var attached = _attachedPath;
            if (raw.Length == 0 && attached == null) return;
            var isCode = attached != null && Path.GetExtension(attached).ToLowerInvariant() is ".py" or ".cs" or ".js" or ".mjs" or ".cjs" or ".ts" or ".jsx" or ".tsx" or ".java" or ".c" or ".cpp" or ".h" or ".hpp" or ".go" or ".rs" or ".php" or ".rb" or ".kt" or ".swift" or ".html" or ".css" or ".scss" or ".sql" or ".json" or ".xml" or ".xaml" or ".csproj" or ".yaml" or ".yml" or ".sh" or ".ps1";
            var prompt = attached == null
                ? raw
                : raw.Length == 0
                    ? isCode
                        ? $"Read \"{attached}\" with code_read, run code_check, find any bugs or issues with exact line numbers, and explain how to fix them."
                        : $"Read \"{attached}\" and teach me the key topics and questions step by step like a personal teacher."
                    : isCode
                        ? $"Check the code file \"{attached}\" (use code_read and code_check) and help me with: {raw}"
                        : $"Read \"{attached}\" and help me with: {raw}";
            input.Clear();
            _attachedPath = null;
            chipPanel.Visibility = Visibility.Collapsed;
            if (sendBtn != null) sendBtn.IsEnabled = false;
            Say?.Invoke("Nexus AI is thinking…");
            try
            {
                await Call("ask", new { text = prompt, via = "typed", speak = _chatSpeak });
                Say?.Invoke("");
                await LoadTurns(searchBox.Text.Trim());
            }
            catch (Exception ex)
            {
                Say?.Invoke($"Error: {ex.Message}");
            }
            finally
            {
                if (sendBtn != null) sendBtn.IsEnabled = true;
                input.Focus();
            }
        }

        sendBtn = Do("Send", Send, Signal, 16);
        sendBtn.VerticalAlignment = VerticalAlignment.Center;
        sendBtn.Margin = new(12, 0, 0, 0);
        Grid.SetColumn(sendBtn, 2);
        composer.Children.Add(sendBtn);

        input.KeyDown += async (_, e) =>
        {
            if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Shift) == 0)
            {
                e.Handled = true;
                await Send();
            }
        };

        Grid.SetRow(composer, 3);
        root.Children.Add(composer);

        Put(root);
        await LoadTurns();
        input.Focus();
    }
}
