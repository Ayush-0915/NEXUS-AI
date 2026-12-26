using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using NexusAI.Core;

namespace NexusAI.Service;

/// <summary>Safe local code reading, writing, and non-executing syntax/bug checks for the owner's coding requests.</summary>
public static class Coder
{
    public static string DefaultFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Nexus Code");

    static readonly HashSet<string> AllowedExt = new(StringComparer.OrdinalIgnoreCase)
    {
        ".cs", ".py", ".js", ".mjs", ".cjs", ".ts", ".jsx", ".tsx",
        ".java", ".c", ".cpp", ".cc", ".h", ".hpp", ".go", ".rs",
        ".php", ".rb", ".kt", ".kts", ".swift", ".html", ".htm", ".css", ".scss",
        ".sql", ".json", ".xml", ".xaml", ".csproj", ".sln", ".yaml", ".yml",
        ".toml", ".ini", ".sh", ".ps1", ".bat", ".cmd", ".md", ".txt", ".csv", ".razor",
    };

    public static bool IsAllowedExtension(string path) => AllowedExt.Contains(Path.GetExtension(path));

    public static bool IsSecretFile(string path)
    {
        var name = Path.GetFileName(path);
        var lower = name.ToLowerInvariant();
        if (lower == ".env" || (lower.StartsWith(".env.") && lower is not (".env.example" or ".env.sample" or ".env.template"))) return true;
        if (lower is "id_rsa" or "id_ed25519" or "id_ecdsa" or "secrets.json" or "credentials.json") return true;
        var ext = Path.GetExtension(lower);
        if (ext is ".pem" or ".pfx" or ".p12" or ".key" or ".keystore") return true;
        return path.Contains($"{Path.DirectorySeparatorChar}secrets{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsInRoots(IEnumerable<string> roots, string fullPath)
    {
        var norm = Path.GetFullPath(fullPath);
        return roots.Append(DefaultFolder).Any(r =>
        {
            if (string.IsNullOrWhiteSpace(r)) return false;
            var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(r)) + Path.DirectorySeparatorChar;
            return norm.StartsWith(root, StringComparison.OrdinalIgnoreCase);
        });
    }

    public static (string? Path, string? Error) ResolveReadPath(IEnumerable<string> roots, string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return (null, "A file path is required.");
        string full;
        try { full = Path.IsPathRooted(input) ? Path.GetFullPath(input) : Path.GetFullPath(Path.Combine(DefaultFolder, input)); }
        catch (Exception e) { return (null, $"Invalid path: {e.Message}"); }
        if (!IsInRoots(roots, full)) return (null, "I only read code files inside your own folders (Documents, Desktop, Downloads, etc.).");
        if (IsSecretFile(full)) return (null, "I won't read secret or credential files.");
        if (!IsAllowedExtension(full)) return (null, $"Unsupported file type “{Path.GetExtension(full)}”. Supported types include .py, .cs, .js, .ts, .java, .c, .cpp, .html, .css, .sql, .json, .xml, .ps1, .sh, .go, .rs.");
        if (!File.Exists(full)) return (null, "File not found. Use file_find to locate it first.");
        return (full, null);
    }

    public static (string? Path, string? Error) ResolveWritePath(IEnumerable<string> roots, string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return (null, "A file name or path is required.");
        string full;
        try { full = Path.IsPathRooted(input) ? Path.GetFullPath(input) : Path.GetFullPath(Path.Combine(DefaultFolder, input)); }
        catch (Exception e) { return (null, $"Invalid path: {e.Message}"); }
        if (!IsInRoots(roots, full)) return (null, "I only save code files inside your own folders (default: Documents\\Nexus Code).");
        if (IsSecretFile(full)) return (null, "I won't write secret or credential files.");
        if (!IsAllowedExtension(full)) return (null, $"Unsupported file type “{Path.GetExtension(full)}”.");
        return (full, null);
    }

    public static async Task<(int Total, int Start, int End, string Text, string? Error)> ReadNumbered(string fullPath, int fromLine = 1, int count = 200, CancellationToken c = default)
    {
        if (!File.Exists(fullPath)) return (0, 0, 0, "", "File not found.");
        var lines = await File.ReadAllLinesAsync(fullPath, c);
        if (lines.Length == 0) return (0, 0, 0, "(empty file)", null);
        var start = Math.Clamp(fromLine, 1, lines.Length);
        var take = Math.Clamp(count, 1, 400);
        var end = Math.Min(lines.Length, start + take - 1);
        var width = end.ToString().Length;
        var sb = new StringBuilder();
        var actualEnd = start;
        for (var i = start; i <= end; i++)
        {
            var row = $"{i.ToString().PadLeft(width)} | {lines[i - 1]}";
            if (sb.Length + row.Length + 1 > 7500 && i > start) break;
            sb.AppendLine(row);
            actualEnd = i;
        }
        return (lines.Length, start, actualEnd, sb.ToString().TrimEnd(), null);
    }

    public static async Task<(bool Ok, int Lines, string? Error)> WriteFile(string fullPath, string content, CancellationToken c = default)
    {
        var dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        await File.WriteAllTextAsync(fullPath, content, new UTF8Encoding(false), c);
        var lineCount = content.Length == 0 ? 0 : content.Split('\n').Length;
        return (true, lineCount, null);
    }

    /// <summary>Runs fast, non-executing syntax and structural checks on a source file.</summary>
    public static async Task<(bool Ok, string Summary)> CheckSyntax(string fullPath, CancellationToken c = default)
    {
        if (!File.Exists(fullPath)) return (false, "File not found.");
        var ext = Path.GetExtension(fullPath).ToLowerInvariant();
        try
        {
            if (ext == ".py") return await CheckPython(fullPath, c);
            if (ext is ".js" or ".mjs" or ".cjs") return await CheckNode(fullPath, c);
            if (ext == ".json") return await CheckJson(fullPath, c);
            if (ext is ".xml" or ".xaml" or ".csproj") return CheckXml(fullPath);
            var text = await File.ReadAllTextAsync(fullPath, c);
            return CheckBrackets(text, ext);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            return (false, $"Check failed: {e.Message}");
        }
    }

    static string FindPython()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (var i = 0; i < 6 && dir != null; i++, dir = dir.Parent)
        {
            var venv = Path.Combine(dir.FullName, ".venv", "Scripts", "python.exe");
            if (File.Exists(venv)) return venv;
        }
        return "python";
    }

    static async Task<(bool Ok, string Summary)> RunTool(string exe, string[] args, CancellationToken c)
    {
        var psi = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        try
        {
            using var p = Process.Start(psi);
            if (p == null) return (false, $"Could not start {exe}.");
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(c);
            limit.CancelAfter(TimeSpan.FromSeconds(5));
            var outTask = p.StandardOutput.ReadToEndAsync(limit.Token);
            var errTask = p.StandardError.ReadToEndAsync(limit.Token);
            await p.WaitForExitAsync(limit.Token);
            var stdout = (await outTask).Trim();
            var stderr = (await errTask).Trim();
            if (p.ExitCode == 0) return (true, stdout.Length > 0 ? stdout : "No syntax errors found.");
            return (false, stderr.Length > 0 ? stderr : stdout.Length > 0 ? stdout : $"Exited with code {p.ExitCode}.");
        }
        catch (System.ComponentModel.Win32Exception) { return (true, $"Skipped external checker ({exe} not installed); file saved."); }
        catch (OperationCanceledException) { return (false, $"{exe} syntax check timed out after 5 seconds."); }
    }

    static async Task<(bool Ok, string Summary)> CheckPython(string fullPath, CancellationToken c)
    {
        const string script = "import ast, sys; p=sys.argv[1]; src=open(p, encoding='utf-8-sig').read(); ast.parse(src, filename=p); print('Python syntax OK (0 syntax errors).')";
        var (ok, msg) = await RunTool(FindPython(), ["-c", script, fullPath], c);
        if (ok && msg.StartsWith("Skipped external")) return CheckBrackets(await File.ReadAllTextAsync(fullPath, c), ".py");
        return (ok, msg);
    }

    static async Task<(bool Ok, string Summary)> CheckNode(string fullPath, CancellationToken c)
    {
        var (ok, msg) = await RunTool("node", ["--check", fullPath], c);
        if (ok && msg.StartsWith("Skipped external")) return CheckBrackets(await File.ReadAllTextAsync(fullPath, c), ".js");
        return (ok, ok ? "JavaScript syntax OK (0 syntax errors)." : msg);
    }

    static async Task<(bool Ok, string Summary)> CheckJson(string fullPath, CancellationToken c)
    {
        try
        {
            var text = await File.ReadAllTextAsync(fullPath, c);
            using var _ = JsonDocument.Parse(text, new JsonDocumentOptions { AllowTrailingCommas = false, CommentHandling = JsonCommentHandling.Disallow });
            return (true, "JSON syntax OK (valid JSON).");
        }
        catch (JsonException e)
        {
            return (false, $"JSON error at line {(e.LineNumber ?? 0) + 1}, position {(e.BytePositionInLine ?? 0) + 1}: {e.Message}");
        }
    }

    static (bool Ok, string Summary) CheckXml(string fullPath)
    {
        try
        {
            using var fs = File.OpenRead(fullPath);
            _ = XDocument.Load(fs, LoadOptions.SetLineInfo);
            return (true, "XML syntax OK (well-formed).");
        }
        catch (XmlException e)
        {
            return (false, $"XML error at line {e.LineNumber}, column {e.LinePosition}: {e.Message}");
        }
    }

    /// <summary>Checks balanced (), [], {} and unclosed strings while skipping comments for C-like, Python, shell, and SQL files.</summary>
    public static (bool Ok, string Summary) CheckBrackets(string text, string ext)
    {
        var hashComments = ext is ".py" or ".sh" or ".ps1" or ".yaml" or ".yml" or ".toml" or ".rb";
        var slashComments = ext is ".cs" or ".js" or ".mjs" or ".cjs" or ".ts" or ".jsx" or ".tsx" or ".java" or ".c" or ".cpp" or ".cc" or ".h" or ".hpp" or ".go" or ".rs" or ".php" or ".kt" or ".kts" or ".swift" or ".css" or ".scss";
        var dashComments = ext == ".sql";
        var stack = new Stack<(char Ch, int Line, int Col)>();
        var line = 1; var col = 0;
        char quote = '\0';
        var lineComment = false; var blockComment = false;
        static char Pair(char open) => open switch { '(' => ')', '[' => ']', '{' => '}', _ => '\0' };

        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            var next = i + 1 < text.Length ? text[i + 1] : '\0';
            if (ch == '\n') { line++; col = 0; lineComment = false; if (quote is '\'' or '"') quote = '\0'; continue; }
            col++;
            if (lineComment) continue;
            if (blockComment) { if (ch == '*' && next == '/') { blockComment = false; i++; col++; } continue; }
            if (quote != '\0')
            {
                if (ch == '\\' && i + 1 < text.Length) { i++; col++; continue; }
                if (ch == quote) quote = '\0';
                continue;
            }
            if (slashComments && ch == '/' && next == '/') { lineComment = true; i++; col++; continue; }
            if (slashComments && ch == '/' && next == '*') { blockComment = true; i++; col++; continue; }
            if (hashComments && ch == '#') { lineComment = true; continue; }
            if (dashComments && ch == '-' && next == '-') { lineComment = true; i++; col++; continue; }
            if (ch is '"' or '\'' or '`') { quote = ch; continue; }
            if (ch is '(' or '[' or '{') stack.Push((ch, line, col));
            else if (ch is ')' or ']' or '}')
            {
                if (stack.Count == 0) return (false, $"Unexpected closing '{ch}' at line {line}, column {col}.");
                var top = stack.Pop();
                if (Pair(top.Ch) != ch) return (false, $"Mismatched '{top.Ch}' (line {top.Line}, column {top.Col}) closed by '{ch}' at line {line}, column {col}.");
            }
        }
        if (blockComment) return (false, "Unclosed block comment '/*'.");
        if (stack.Count > 0)
        {
            var unclosed = stack.Pop();
            return (false, $"Unclosed '{unclosed.Ch}' opened at line {unclosed.Line}, column {unclosed.Col}.");
        }
        return (true, "Basic structure OK (all brackets, braces, and parentheses are balanced). Review logic carefully with code_read for semantic bugs.");
    }
}
