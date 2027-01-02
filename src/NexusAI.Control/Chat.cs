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

        var root = new Grid { Width = Math.Min(860, Math.Max(480, _scroll.ActualWidth - 40)), Height = Math.Max(420, _scroll.ActualHeight - 16), AllowDrop = true, Background = Brushes.Transparent };
        root.RowDefinitions.Add(new() { Height = GridLength.Auto }); // header + search
        root.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) }); // messages
        root.RowDefinitions.Add(new() { Height = GridLength.Auto }); // attachment chip + study actions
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

        // Forward declarations so the empty state & drag-drop can open/attach PDFs
        Action<string>? attachFilePath = null;
        Action<string>? openFileDialog = null;

        async Task LoadTurns(string query = "", bool scrollEnd = true)
        {
            var rows = await Call("turns", new { query, limit = loadedLimit });
            var count = rows.GetArrayLength();
            msgList.Children.Clear();
            if (count == 0)
            {
                savedNote.Text = query.Length == 0 ? "Auto-saved locally" : "0 matches · auto-saved locally";
                if (query.Length > 0)
                {
                    msgList.Children.Add(Text($"No messages match “{query}”.", 16, Mist).Gap(t: 24));
                    return;
                }
                var emptyCard = new Border
                {
                    Background = nexusBg, BorderBrush = borderCol, BorderThickness = new(1), CornerRadius = new(12),
                    Padding = new(24, 22, 24, 22), Margin = new(0, 20, 0, 12), MaxWidth = 560,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Child = Stack(
                        Text("Study Assistant & Chat", 18, Ice, FontWeights.SemiBold),
                        Text("Upload a college assignment, syllabus, notes, or exam paper PDF — or drag and drop it anywhere in this chat.", 14.5, Mist).Gap(t: 6, b: 14),
                        Do("Upload Study PDF", () => { openFileDialog?.Invoke("pdf"); return Task.CompletedTask; }, Signal, 15)
                    ),
                };
                msgList.Children.Add(emptyCard);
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

        // --- Attached study PDF / file card + quick exam-prep actions ---
        var chipPanel = new StackPanel { Margin = new(0, 8, 0, 4), Visibility = Visibility.Collapsed };
        var chipText = Text("", 13.5, Signal, FontWeights.SemiBold);
        var chipSub = Text("", 12, Mist);
        var chipRemove = Do("Remove", () => { _attachedPath = null; chipPanel.Visibility = Visibility.Collapsed; return Task.CompletedTask; }, Mist, 13);
        chipRemove.Margin = new(14, 0, 0, 0);
        chipRemove.VerticalAlignment = VerticalAlignment.Center;

        var studyActions = new WrapPanel { Margin = new(0, 8, 0, 0) };
        var chipInfo = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(chipRemove, Dock.Right);
        chipInfo.Children.Add(chipRemove);
        chipInfo.Children.Add(Stack(chipText, chipSub));

        var chip = new Border
        {
            Background = chipBg, BorderBrush = Signal, BorderThickness = new(1), CornerRadius = new(10),
            Padding = new(14, 9, 14, 9),
            Child = Stack(chipInfo, studyActions),
        };
        chipPanel.Children.Add(chip);
        Grid.SetRow(chipPanel, 2);
        root.Children.Add(chipPanel);

        // --- Composer row ---
        var composer = new Grid { Margin = new(0, 8, 0, 0) };
        composer.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        composer.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) });
        composer.ColumnDefinitions.Add(new() { Width = GridLength.Auto });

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
        static bool IsCodeExt(string path) => Path.GetExtension(path).ToLowerInvariant() is ".py" or ".cs" or ".js" or ".mjs" or ".cjs" or ".ts" or ".jsx" or ".tsx" or ".java" or ".c" or ".cpp" or ".h" or ".hpp" or ".go" or ".rs" or ".php" or ".rb" or ".kt" or ".swift" or ".html" or ".css" or ".scss" or ".sql" or ".json" or ".xml" or ".xaml" or ".csproj" or ".yaml" or ".yml" or ".sh" or ".ps1";
        static string FormatBytes(long b) => b >= 1_048_576 ? $"{b / 1_048_576.0:0.0} MB" : b >= 1024 ? $"{b / 1024.0:0} KB" : $"{b} B";

        async Task Send(string? presetPrompt = null)
        {
            var raw = input.Text.Trim();
            var attached = _attachedPath;
            if (presetPrompt == null && raw.Length == 0 && attached == null) return;
            var isCode = attached != null && IsCodeExt(attached);
            var prompt = presetPrompt ?? (attached == null
                ? raw
                : raw.Length == 0
                    ? isCode
                        ? $"Read \"{attached}\" with code_read, run code_check, find any bugs or issues with exact line numbers, and explain how to fix them."
                        : $"Read \"{attached}\" with pdf_read (paginate with from_page if longer) and teach me the key topics and questions step by step like a personal teacher."
                    : isCode
                        ? $"Check the code file \"{attached}\" (use code_read and code_check) and help me with: {raw}"
                        : $"Read \"{attached}\" with pdf_read (paginate with from_page if longer) and help me with: {raw}");
            if (presetPrompt == null) input.Clear();
            _attachedPath = null;
            chipPanel.Visibility = Visibility.Collapsed;
            if (sendBtn != null) sendBtn.IsEnabled = false;
            Say?.Invoke(attached != null ? $"Reading {Path.GetFileName(attached)}…" : "Nexus AI is thinking…");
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

        Button StudyChip(string label, Func<Task> action)
        {
            var b = Do(label, action, Ice, 12.5);
            b.Margin = new(0, 0, 10, 4);
            var wrap = b;
            return wrap;
        }

        attachFilePath = filePath =>
        {
            try
            {
                _attachedPath = EnsureReadableStudyFile(filePath);
                var fi = new FileInfo(_attachedPath);
                var isCode = IsCodeExt(_attachedPath);
                var isPdf = Path.GetExtension(_attachedPath).Equals(".pdf", StringComparison.OrdinalIgnoreCase);
                chipText.Text = $"{(isPdf ? "PDF" : isCode ? "Code" : "Notes")} ready: {fi.Name}  ({FormatBytes(fi.Length)})";
                chipSub.Text = isCode
                    ? "Ask a question below, or click Send to check for bugs."
                    : "Choose a quick college/exam action below, or type your own question:";
                studyActions.Children.Clear();
                if (!isCode)
                {
                    var p = _attachedPath;
                    studyActions.Children.Add(StudyChip("[ Solve assignment ]", () => Send($"Read \"{p}\" with pdf_read (paginate with from_page if longer). Solve this college assignment step by step, clearly explaining why each step works.")));
                    studyActions.Children.Add(StudyChip("[ Exam summary ]", () => Send($"Read \"{p}\" with pdf_read (paginate with from_page if longer). Make an exam-ready summary with key definitions, formulas, expected 2/5/10-mark answers, and easy memory tricks.")));
                    studyActions.Children.Add(StudyChip("[ Quiz me ]", () => Send($"Read \"{p}\" with pdf_read and quiz me like a friendly tutor — ask ONE exam-style question at a time, wait for my answer, give feedback, and save any weak topic with memory_save.")));
                    studyActions.Children.Add(StudyChip("[ Important Q&A ]", () => Send($"Read \"{p}\" with pdf_read (paginate with from_page if longer) and list the most likely exam questions with clear model answers.")));
                    studyActions.Children.Add(StudyChip("[ Explain in Hinglish ]", () => Send($"Read \"{p}\" with pdf_read (paginate with from_page if longer) and explain the concepts and key exam points step by step in easy Hinglish.")));
                }
                else
                {
                    var p = _attachedPath;
                    studyActions.Children.Add(StudyChip("[ Find bugs ]", () => Send($"Read \"{p}\" with code_read, run code_check, and explain every bug with exact line numbers and fixes.")));
                    studyActions.Children.Add(StudyChip("[ Explain code ]", () => Send($"Read \"{p}\" with code_read and explain how it works step by step in simple terms.")));
                }
                chipPanel.Visibility = Visibility.Visible;
                Say?.Invoke($"Attached {fi.Name} — pick an exam/assignment action or ask a question.");
            }
            catch (Exception ex) { Say?.Invoke($"Couldn't attach file: {ex.Message}"); }
        };

        openFileDialog = mode =>
        {
            var pdfFirst = mode == "pdf";
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = pdfFirst ? "Upload a college assignment, notes, or exam paper PDF" : "Attach a study PDF, notes, or code file",
                Filter = pdfFirst
                    ? "Study PDFs & notes (*.pdf;*.txt;*.md;*.csv)|*.pdf;*.txt;*.md;*.csv|Code files (*.py;*.cs;*.js;*.ts;*.java;*.c;*.cpp;*.html;*.css;*.sql;*.json)|*.py;*.cs;*.js;*.ts;*.java;*.c;*.cpp;*.html;*.css;*.sql;*.json|All files (*.*)|*.*"
                    : "Study & code files (*.pdf;*.txt;*.md;*.csv;*.py;*.cs;*.js;*.ts;*.jsx;*.tsx;*.java;*.c;*.cpp;*.h;*.html;*.css;*.sql;*.json;*.xml;*.yaml;*.yml;*.ps1;*.sh;*.go;*.rs)|*.pdf;*.txt;*.md;*.csv;*.py;*.cs;*.js;*.ts;*.jsx;*.tsx;*.java;*.c;*.cpp;*.h;*.html;*.css;*.sql;*.json;*.xml;*.yaml;*.yml;*.ps1;*.sh;*.go;*.rs|All files (*.*)|*.*",
            };
            if (dlg.ShowDialog(this) == true) attachFilePath?.Invoke(dlg.FileName);
        };

        // Drag-and-drop PDF / study file support anywhere over the chat view
        var dropOverlay = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(225, 0x0D, 0x18, 0x22)),
            BorderBrush = Signal, BorderThickness = new(2), CornerRadius = new(12),
            Visibility = Visibility.Collapsed, IsHitTestVisible = false,
            Child = Stack(
                Text("Drop your PDF or study file here", 20, Signal, FontWeights.SemiBold),
                Text("Ready for college assignments, summaries, quizzes & exam prep", 14, Mist).Gap(t: 4)
            )
        };
        dropOverlay.Child.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        dropOverlay.Child.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        Grid.SetRowSpan(dropOverlay, 4);
        Panel.SetZIndex(dropOverlay, 99);
        root.Children.Add(dropOverlay);

        root.DragOver += (_, e) =>
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Copy;
                dropOverlay.Visibility = Visibility.Visible;
            }
            else e.Effects = DragDropEffects.None;
            e.Handled = true;
        };
        root.DragLeave += (_, _) => dropOverlay.Visibility = Visibility.Collapsed;
        root.Drop += (_, e) =>
        {
            dropOverlay.Visibility = Visibility.Collapsed;
            if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0 && File.Exists(files[0]))
                attachFilePath?.Invoke(files[0]);
            e.Handled = true;
        };

        var attachGroup = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new(0, 0, 12, 0) };
        var uploadDocBtn = Do("\u21EA Upload", () => { openFileDialog?.Invoke("all"); return Task.CompletedTask; }, Signal, 14.5);
        ToolTipService.SetToolTip(uploadDocBtn, "Upload any document, PDF, notes, or code file");
        AutomationProperties.SetName(uploadDocBtn, "Upload document");
        attachGroup.Children.Add(uploadDocBtn);
        Grid.SetColumn(attachGroup, 0);
        composer.Children.Add(attachGroup);

        sendBtn = Do("Send", () => Send(), Signal, 16);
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
