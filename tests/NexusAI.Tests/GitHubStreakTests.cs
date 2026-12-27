using NexusAI.Service;
using Xunit;

namespace NexusAI.Tests;

public class GitHubStreakTests
{
    [Fact]
    public void Computes_active_streak_when_committed_today()
    {
        var today = new DateOnly(2026, 12, 27);
        var days = new List<(DateOnly, int)>
        {
            (new(2026, 12, 20), 0),
            (new(2026, 12, 21), 2),
            (new(2026, 12, 22), 5),
            (new(2026, 12, 23), 0),
            (new(2026, 12, 24), 1),
            (new(2026, 12, 25), 3),
            (new(2026, 12, 26), 18),
            (new(2026, 12, 27), 2),
        };
        var r = GitHub.ComputeStreak(days, today);
        Assert.Equal(4, r.Current);
        Assert.Equal(4, r.Longest);
        Assert.Equal(2, r.TodayCount);
        Assert.Equal(31, r.TotalYear);
        Assert.True(r.CommittedToday);
    }

    [Fact]
    public void Preserves_streak_from_yesterday_when_zero_today_and_tracks_longer_past_run()
    {
        var today = new DateOnly(2026, 12, 27);
        var days = new List<(DateOnly, int)>
        {
            (new(2026, 12, 10), 1),
            (new(2026, 12, 11), 2),
            (new(2026, 12, 12), 14),
            (new(2026, 12, 13), 1),
            (new(2026, 12, 14), 0),
            (new(2026, 12, 25), 4),
            (new(2026, 12, 26), 18),
            (new(2026, 12, 27), 0),
        };
        var r = GitHub.ComputeStreak(days, today);
        Assert.Equal(2, r.Current);
        Assert.Equal(4, r.Longest);
        Assert.Equal(0, r.TodayCount);
        Assert.False(r.CommittedToday);
    }

    [Fact]
    public void Breaks_streak_when_both_today_and_yesterday_are_zero()
    {
        var today = new DateOnly(2026, 12, 27);
        var days = new List<(DateOnly, int)>
        {
            (new(2026, 12, 24), 3),
            (new(2026, 12, 25), 2),
            (new(2026, 12, 26), 0),
            (new(2026, 12, 27), 0),
        };
        var r = GitHub.ComputeStreak(days, today);
        Assert.Equal(0, r.Current);
        Assert.Equal(2, r.Longest);
    }

    [Fact]
    public void Parses_real_github_contribution_html_and_tooltips()
    {
        const string html = """
            <td tabindex="0" id="contribution-day-component-6-49" data-date="2026-12-12" data-level="4" class="ContributionCalendar-day"></td>
            <tool-tip for="contribution-day-component-6-49">14 contributions on December 12th.</tool-tip>
            <td data-date="2026-12-19" id="contribution-day-component-6-50" data-level="1"></td>
            <tool-tip for="contribution-day-component-6-50">1 contribution on December 19th.</tool-tip>
            <td id="contribution-day-component-6-51" data-date="2026-12-26" data-level="0"></td>
            <tool-tip for="contribution-day-component-6-51">No contributions on December 26th.</tool-tip>
            """;
        var parsed = GitHub.ParseContributionsHtml(html);
        Assert.Equal(3, parsed.Count);
        Assert.Equal((new DateOnly(2026, 12, 12), 14), parsed[0]);
        Assert.Equal((new DateOnly(2026, 12, 19), 1), parsed[1]);
        Assert.Equal((new DateOnly(2026, 12, 26), 0), parsed[2]);
    }
}
