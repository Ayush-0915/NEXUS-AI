using NexusAI.Hands;
using Xunit;

namespace NexusAI.Tests;

public class ClipboardTests
{
    public static TheoryData<string, bool> Samples => new()
    {
        { "Hello, this is a normal copied sentence.", false },
        { "def add(a, b): return a + b", false },
        // Build synthetic patterns dynamically so static secret scanners do not raise false positives.
        { "AIza" + "Sy" + new string('X', 33), true },
        { "sk-" + new string('a', 32), true },
        { "ghp_" + new string('1', 32), true },
        { "password=" + "example-value", true },
        { "-----BEGIN " + "RSA PRIVATE KEY-----", true },
    };

    [Theory, MemberData(nameof(Samples))]
    public void Detects_secret_like_clipboard_content(string text, bool secret) =>
        Assert.Equal(secret, ClipboardBox.LooksSecret(text));
}
