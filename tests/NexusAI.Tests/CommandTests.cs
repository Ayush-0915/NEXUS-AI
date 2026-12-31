using NexusAI.Core.Mind;
using Xunit;

namespace NexusAI.Tests;

/// <summary>Everyday sentences, most of them the owner's own from the V2 directive, and what each must become without a model.</summary>
public class CommandTests
{
    public static TheoryData<string, string> Said => new()
    {
        { "Jarvis, stop.", "stop" }, { "Wait, stop.", "stop" }, { "Cancel everything.", "stop" },
        { "wait", "mic.mute" }, { "wait a second", "mic.mute" }, { "wait a minute", "mic.mute" }, { "hold on", "mic.mute" }, { "mute mic", "mic.mute" }, { "mute your mic", "mic.mute" }, { "mute my microphone", "mic.mute" }, { "pause listening", "mic.mute" }, { "thoda ruko", "mic.mute" }, { "ek second", "mic.mute" }, { "माइक म्यूट करो", "mic.mute" }, { "थोड़ा रुको", "mic.mute" },
        { "Jarvis, close that window.", "panels" }, { "close chrome", "window" }, { "minimize chrome", "window" }, { "maximise this window", "window" }, { "chrome band karo", "window" }, { "put chrome on the left", "window" }, { "show the desktop", "window" },
        { "Jarvis, turn the volume down.", "volume" }, { "volume up", "volume" }, { "set the volume to 40", "volume" }, { "slow the volume of my system", "volume" }, { "lower the system volume", "volume" }, { "awaaz kam karo", "volume" }, { "आवाज़ कम करो", "volume" }, { "mute the sound", "volume" },
        { "Jarvis, continue what you were doing.", "continue" }, { "continue", "continue" }, { "carry on", "continue" },
        { "Jarvis, show me today's schedule.", "agenda" }, { "Tell me what work I have to finish today.", "agenda" }, { "aaj kya karna hai", "agenda" },
        { "Pause it for a second.", "media.pause" }, { "pause", "media.pause" }, { "play it", "media.pause" }, { "video roko", "media.pause" }, { "next song", "media.skip" }, { "previous track", "media.skip" }, { "skip 30 seconds", "media.skip" }, { "go back 10 seconds", "media.skip" },
        { "Jarvis, open YouTube and play the latest video from MKBHD.", "youtube" }, { "play Kesariya on youtube", "youtube" }, { "MKBHD ka latest video chalao", "youtube" }, { "play the latest video from Technical Guruji", "youtube" },
        { "open my latest recording", "file.open" }, { "open my downloads folder", "file.open" }, { "open the file budget 2026", "file.open" }, { "find the file budget 2026", "file.find" }, { "No, I meant yesterday's recording.", "file.open" },
        { "prepare my editing workspace", "workspace" }, { "Jarvis, open my previous project.", "workspace" },
        { "remind me in 20 minutes to check the render", "remind" }, { "set a timer for 10 minutes", "remind" }, { "20 minute baad yaad dilana render check karna", "remind" }, { "remind me to call the editor tomorrow at 5 pm", "remind" },
        { "remind me to finish the script", "task.add" },
        { "scroll down", "scroll" }, { "neeche scroll karo", "scroll" }, { "press enter", "keys" }, { "press ctrl s", "keys" }, { "new tab", "keys" }, { "close this tab", "keys" }, { "go back", "keys" }, { "press the export button", "click" },
        { "what's the weather in Pune", "weather" }, { "aaj mausam kaisa hai", "weather" }, { "what is 18 percent of 45000", "sum" }, { "what is 12 * 34", "sum" },
        { "lock the computer", "power" }, { "shut down the pc", "power" }, { "take a screenshot", "screenshot" },
        { "empty my recycle bin", "recycle.empty" }, { "empty the recycle bin", "recycle.empty" }, { "clear recycle bin", "recycle.empty" }, { "clean the trash", "recycle.empty" }, { "recycle bin khali karo", "recycle.empty" }, { "recycle bin saaf kar do", "recycle.empty" }, { "रीसायकल बिन खाली करो", "recycle.empty" },
        { "check my github streak", "github.streak" }, { "go on my github and check my github streak", "github.streak" }, { "what is my github streak", "github.streak" }, { "github streak", "github.streak" }, { "mera github streak batao", "github.streak" },
        { "set brightness to 60", "brightness" }, { "dim the screen", "brightness" }, { "brightness up", "brightness" }, { "it's too bright", "brightness" }, { "what's the brightness", "brightness" }, { "brightness kam karo", "brightness" }, { "ब्राइटनेस बढ़ाओ", "brightness" },
        { "read my clipboard", "clipboard" }, { "what's on my clipboard", "clipboard" }, { "clear my clipboard", "clipboard" }, { "save my clipboard as a note", "clipboard" }, { "clipboard mein kya hai", "clipboard" }, { "clipboard saaf karo", "clipboard" }, { "क्लिपबोर्ड में क्या है", "clipboard" },
        { "explain this", "selection" }, { "summarize this", "selection" }, { "fix this", "selection" }, { "check this for bugs", "selection" }, { "find the bug in this", "selection" }, { "translate this to hindi", "selection" }, { "make this professional", "selection" }, { "define this", "selection" }, { "ise samjhao", "selection" }, { "ise hindi mein translate karo", "selection" }, { "इसे समझाओ", "selection" },
        { "study mode", "focus.mode" }, { "start coding mode", "focus.mode" }, { "focus mode for 25 minutes", "focus.mode" }, { "chill mode", "focus.mode" }, { "exit focus mode", "focus.mode" }, { "normal mode", "focus.mode" }, { "padhai mode on", "focus.mode" }, { "पढ़ाई मोड", "focus.mode" },
        { "copy that", "followup" }, { "save that answer", "followup" }, { "repeat that", "followup" }, { "say that in hindi", "followup" }, { "hindi mein bolo", "followup" }, { "ise copy karo", "followup" }, { "इसे सेव करो", "followup" },
        { "15 km in miles", "convert" }, { "convert 72 F to C", "convert" }, { "2.5 gb to mb", "convert" }, { "5 feet in cm", "convert" },
        { "time in London", "world.time" }, { "what time is it in Tokyo", "world.time" }, { "Dubai mein kya time hai", "world.time" },
        { "50 USD in INR", "currency" }, { "convert 100 EUR to INR", "currency" }, { "25 dollars to rupees", "currency" }, { "500 INR in USD", "currency" },
        { "mute Chrome", "app.volume" }, { "unmute Spotify", "app.volume" }, { "set Spotify volume to 25", "app.volume" }, { "turn Chrome volume down", "app.volume" }, { "chrome mute karo", "app.volume" },
        { "turn on dark mode", "sys.toggle" }, { "light mode", "sys.toggle" }, { "turn off dark mode", "sys.toggle" }, { "open bluetooth settings", "sys.toggle" }, { "night light", "sys.toggle" },
        { "fix this and replace", "selection" }, { "translate this to hindi and replace", "selection" },
        { "what's the error on my screen", "screen.error" }, { "explain the error on my screen", "screen.error" }, { "fix this error", "screen.error" }, { "screen par kya error hai", "screen.error" }, { "स्क्रीन पर क्या एरर है", "screen.error" },
        { "summarize this page", "page.summarize" }, { "summarize this article", "page.summarize" }, { "ye page summarize karo", "page.summarize" }, { "is page ko summarize karo", "page.summarize" },
        { "find my screenshot with error code", "shot.find" }, { "search screenshots for github", "shot.find" }, { "github wala screenshot dhundo", "shot.find" },
        { "open chrome", "app.open" }, { "who was Mahatma Gandhi", "knowledge" }, { "what is a transformer", "knowledge" },
    };

    [Theory, MemberData(nameof(Said))]
    public void A_sentence_becomes_its_command(string said, string want) => Assert.Equal(want, Router.Read(said)?.Name ?? "(needs the model)");

    /// <summary>Written after the patterns and not used to shape the first version. "(model)" means it must be left to the thinking model.</summary>
    [Theory]
    [InlineData("could you explain why my video got less views", "(model)")] [InlineData("play", "media.pause")] [InlineData("it is far too loud in here for a call", "volume")] [InlineData("it's too quiet", "volume")] [InlineData("is it too loud to record vocals at night", "(model)")] [InlineData("मेरे चैनल के लिए अगला वीडियो किस विषय पर होना चाहिए, एक लाइन में बताओ", "(model)")] [InlineData("agla video kis topic par banau", "(model)")] [InlineData("अगला वीडियो कौन सा है", "next.video")] [InlineData("what is love", "knowledge")] [InlineData("open the pod bay doors and make me a sandwich", "(model)")]
    [InlineData("remind me to record a 10 minute video", "task.add")] [InlineData("remind me to buy milk and eggs", "task.add")] [InlineData("2026-12-18", "(model)")] [InlineData("12/25", "(model)")] [InlineData("3 + 4 * 2", "sum")] [InlineData("45,000 ka 18 percent", "sum")] [InlineData("what is a 4 x 4 engine", "knowledge")]
    [InlineData("actually, my editor's name is Meera", "correct")] [InlineData("no", "(model)")] [InlineData("no, the second one", "refer")] [InlineData("Actually, open the other video.", "refer")] [InlineData("doosra wala kholo", "refer")]
    [InlineData("sab band karo", "panels")] [InlineData("close everything", "panels")] [InlineData("close the system window", "panels")] [InlineData("close premiere pro", "window")] [InlineData("switch to eco mode", "profile")] [InlineData("switch to chrome", "window")]
    [InlineData("wait, how tall?", "(model)")] [InlineData("wait, open chrome", "app.open")]
    [InlineData("don't empty my recycle bin", "(model)")] [InlineData("what is a recycle bin", "knowledge")]
    [InlineData("how do I increase screen brightness", "(model)")] [InlineData("it's too bright to record vocals", "(model)")]
    [InlineData("what is a clipboard", "knowledge")] [InlineData("don't clear my clipboard", "(model)")]
    [InlineData("don't explain this", "(model)")] [InlineData("how do I explain this", "(model)")] [InlineData("explain black holes", "knowledge")]
    [InlineData("what is study mode", "knowledge")]
    [InlineData("what is an error", "knowledge")] [InlineData("how do I summarize this page", "(model)")]
    [InlineData("crop the video to the first minute", "(model)")] [InlineData("stop the render when it reaches 50 percent", "(model)")] [InlineData("my video should not go up on Friday", "(model)")] [InlineData("the sound in my last video was bad", "(model)")]
    [InlineData("how do I increase the volume of my microphone in OBS", "(model)")] [InlineData("should I lock the edit today", "(model)")] [InlineData("write a script about shutting down the pc", "(model)")] [InlineData("delete my old recordings", "(model)")]
    [InlineData("volume thoda kam karo", "volume")] [InlineData("वॉल्यूम बढ़ाओ", "volume")] [InlineData("गाना चलाओ", "media.pause")] [InlineData("क्रोम बंद करो", "window")] [InlineData("तुम क्या कर सकते हो", "help")] [InlineData("unmute", "quiet.off")] [InlineData("recording mode", "quiet.on")]
    [InlineData("cancel the timer", "remind.list")] [InlineData("wake me up at 6 am", "remind")] [InlineData("half an hour timer", "remind")] [InlineData("10 minute ka break", "(model)")] [InlineData("give me a 10 minute break", "break")]
    [InlineData("find my script file", "file.find")] [InlineData("budget wali file dhundo", "file.find")] [InlineData("find the latest recording", "find.recording")] [InlineData("who is the president of India", "knowledge")] [InlineData("cancel the shutdown", "power")]
    public void Other_ways_of_saying_things(string said, string want) => Assert.Equal(want, Router.Read(said)?.Name ?? "(model)");

    [Theory]
    [InlineData("Pause it for a second. Tell me what work I have to finish today.", "Pause it for a second|Tell me what work I have to finish today")]
    [InlineData("Jarvis, prepare my editing workspace and open my latest recording.", "prepare my editing workspace|open my latest recording")]
    [InlineData("open chrome, open notepad and turn the volume down", "open chrome|open notepad|turn the volume down")]
    [InlineData("open obs then remind me to buy milk and eggs", "open obs|remind me to buy milk and eggs")]
    [InlineData("chrome kholo aur volume kam karo", "chrome kholo|volume kam karo")]
    [InlineData("dim the screen and check my github streak", "dim the screen|check my github streak")]
    [InlineData("set brightness to 40 and empty my recycle bin", "set brightness to 40|empty my recycle bin")]
    [InlineData("remind me to buy milk and eggs", null)] [InlineData("open chrome and write me a poem", null)] [InlineData("search for salt and pepper", null)] [InlineData("open YouTube and play the latest video from MKBHD", null)] [InlineData("what is a cat and what is a dog", null)] [InlineData("open chrome", null)]
    public void Two_wishes_are_taken_apart_only_when_every_part_is_understood(string said, string? want) => Assert.Equal(want, Router.Several(said) is { } p ? string.Join("|", p) : null);

    [Theory]
    [InlineData("give me information about RTX 5060 in visual style", "RTX 5060")] [InlineData("explain black holes visually", "black holes")] [InlineData("show me the Taj Mahal in a visual way", "Taj Mahal")] [InlineData("RTX 5060 ke baare mein visual style mein batao", "RTX 5060")]
    [InlineData("RTX 5060 की जानकारी विजुअल स्टाइल में दे", "RTX 5060")] [InlineData("मुझे ताज महल के बारे में विज़ुअल स्टाइल में बताओ", "ताज महल")] [InlineData("Jarvis, tell me about Virat Kohli in visual style", "Virat Kohli")]
    [InlineData("add visual effects to my task list", null)] [InlineData("open visual studio code", null)] [InlineData("who was Mahatma Gandhi", null)] [InlineData("remind me to improve the visuals tomorrow", null)]
    public void Asking_for_something_visual_opens_the_explainer(string said, string? topic) { var i = Router.Read(said); if (topic == null) Assert.NotEqual("explain", i?.Name); else { Assert.Equal("explain", i?.Name); Assert.Equal(topic.Normalize(), i!["topic"]); } }

    [Fact]
    public void The_details_are_heard_too()
    {
        static string? S(string t, string n) => Router.Read(t)?[n];
        Assert.Equal("MKBHD", S("Jarvis, open YouTube and play the latest video from MKBHD.", "channel")); Assert.Equal("my favorite channel", S("Jarvis, open YouTube and play the latest video from my favorite channel.", "channel")); Assert.Equal("Technical Guruji", S("Technical Guruji ka latest video chalao", "channel"));
        Assert.Equal("40", S("set the volume to 40", "set")); Assert.Equal("down", S("turn the volume down", "dir")); Assert.Equal("yesterday", S("No, I meant yesterday's recording.", "when")); Assert.Equal("1", S("No, I meant yesterday's recording.", "fix")); Assert.Equal("chrome", S("put chrome on the left side", "app")); Assert.Equal("left", S("put chrome on the left side", "op"));
        Assert.Equal("budget 2026", S("open the file budget 2026", "name")); Assert.Equal("Pune", S("what's the weather in Pune today", "place")); Assert.Equal("other", S("Actually, open the other video.", "n")); Assert.Equal("10", S("go back 10 seconds", "n")); Assert.NotNull(S("go back 10 seconds", "back")); Assert.NotNull(S("next song", "next")); Assert.Null(S("previous song", "next"));
        Assert.Equal("Pune", S("main Pune mein rehta hoon", "place")); Assert.Equal("ctrl s", S("press ctrl s", "combo"));
    }

    [Theory] [InlineData("18 percent of 45000", 8100)] [InlineData("what is 12 * 34", 408)] [InlineData("2 + 3 * (4 - 1)", 11)] [InlineData("calculate 100 divided by 8", 12.5)] [InlineData("-3 + 5", 2)] [InlineData("2 ^ 10", 1024)] [InlineData("square root of 144", 12)] [InlineData("1,20,000 / 12 =", 10000)]
    public void Sums_are_exact(string said, double want) => Assert.Equal(want, Sums.Read(said)!.Value.Value, 9);

    [Theory] [InlineData("in 20 minutes to check the render", 1200, "to check the render")] [InlineData("1 hour and 30 minutes", 5400, "")] [InlineData("half an hour", 1800, "")] [InlineData("an hour and a half", 5400, "")] [InlineData("20 minute baad", 1200, "")] [InlineData("aadhe ghante baad", 1800, "")] [InlineData("90 seconds", 90, "")]
    public void Lengths_of_time_are_understood(string said, double seconds, string left) { var f = Spans.Find(said)!.Value; Assert.Equal(seconds, f.Span.TotalSeconds); Assert.Equal(left, f.Left); }

    [Theory]
    [InlineData("15 km in miles", "15 km = 9.32 miles")]
    [InlineData("convert 72 F to C", "72 °F = 22.22 °C")]
    [InlineData("2.5 gb to mb", "2.5 GB = 2,560 MB")]
    [InlineData("10 kg in lbs", "10 kg = 22.05 lbs")]
    public void Units_convert_offline(string said, string want) => Assert.Equal(want, Units.Read(said)!.Value.Result);

    [Fact]
    public void World_time_looks_up_offline()
    {
        var now = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
        var tokyo = WorldTime.Lookup("Tokyo", now);
        Assert.NotNull(tokyo);
        Assert.Equal("Tokyo", tokyo!.Value.City);
        Assert.Equal(21, tokyo.Value.Local.Hour);
    }
}
