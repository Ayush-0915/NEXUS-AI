using NexusAI.Service;
using Xunit;

namespace NexusAI.Tests;

public sealed class CoderTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "nexus-coder-" + Guid.NewGuid().ToString("n"));

    public CoderTests() => Directory.CreateDirectory(_dir);
    public void Dispose() { try { Directory.Delete(_dir, true); } catch (IOException) { } }

    [Fact]
    public void Blocks_secrets_and_paths_outside_allowed_roots()
    {
        var env = Path.Combine(_dir, ".env");
        File.WriteAllText(env, "SECRET=123");
        Assert.NotNull(Coder.ResolveReadPath([_dir], env).Error);
        Assert.NotNull(Coder.ResolveWritePath([_dir], Path.Combine(_dir, "server.key")).Error);
        Assert.NotNull(Coder.ResolveReadPath([_dir], @"C:\Windows\System32\drivers\etc\hosts").Error);
        Assert.NotNull(Coder.ResolveWritePath([_dir], Path.Combine(_dir, "run.exe")).Error);
        var rel = Coder.ResolveWritePath([_dir], "hello.py");
        Assert.Null(rel.Error);
        Assert.StartsWith(Coder.DefaultFolder, rel.Path!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Writes_and_reads_numbered_lines_with_pagination()
    {
        var file = Path.Combine(_dir, "sample.py");
        var (ok, lines, err) = await Coder.WriteFile(file, "a = 1\nb = 2\nc = 3\nprint(a + b + c)\n");
        Assert.True(ok);
        Assert.Null(err);
        Assert.Equal(5, lines);

        var (total, start, end, text, rErr) = await Coder.ReadNumbered(file, 2, 2);
        Assert.Null(rErr);
        Assert.Equal(4, total);
        Assert.Equal(2, start);
        Assert.Equal(3, end);
        Assert.Equal("2 | b = 2\r\n3 | c = 3".Replace("\r\n", Environment.NewLine), text);
    }

    [Fact]
    public async Task Checks_python_syntax_without_executing_code()
    {
        var good = Path.Combine(_dir, "good.py");
        await Coder.WriteFile(good, "def add(x, y):\n    return x + y\n");
        var r1 = await Coder.CheckSyntax(good);
        Assert.True(r1.Ok);

        var bad = Path.Combine(_dir, "bad.py");
        await Coder.WriteFile(bad, "def broken(x\n    return x\n");
        var r2 = await Coder.CheckSyntax(bad);
        Assert.False(r2.Ok);
        Assert.Contains("SyntaxError", r2.Summary);
    }

    [Fact]
    public async Task Checks_json_and_xml_errors_with_line_numbers()
    {
        var badJson = Path.Combine(_dir, "bad.json");
        await Coder.WriteFile(badJson, "{\n  \"a\": 1,\n}");
        var j = await Coder.CheckSyntax(badJson);
        Assert.False(j.Ok);
        Assert.Contains("line", j.Summary, StringComparison.OrdinalIgnoreCase);

        var goodJson = Path.Combine(_dir, "good.json");
        await Coder.WriteFile(goodJson, "{\"a\": 1}");
        Assert.True((await Coder.CheckSyntax(goodJson)).Ok);

        var badXml = Path.Combine(_dir, "bad.xml");
        await Coder.WriteFile(badXml, "<root>\n  <a></root>");
        var x = await Coder.CheckSyntax(badXml);
        Assert.False(x.Ok);
        Assert.Contains("line", x.Summary, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Checks_bracket_balance_ignoring_comments_and_strings()
    {
        var okCode = "// ignore } ]\nstring s = \"{\";\nvoid Main() { Console.WriteLine(s); }";
        Assert.True(Coder.CheckBrackets(okCode, ".cs").Ok);

        var badCode = "void Main() {\n  if (true) {\n    Console.WriteLine(1);\n}\n";
        var res = Coder.CheckBrackets(badCode, ".cs");
        Assert.False(res.Ok);
        Assert.Contains("Unclosed", res.Summary);
    }
}
