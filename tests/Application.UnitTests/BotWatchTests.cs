using Application.Bots;
using Application.Dtos.Bots;
using Microsoft.Extensions.Time.Testing;

namespace Application.UnitTests;

public class BotWatchTests
{
    private static readonly Guid User = Guid.NewGuid();

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    private BotReport Report(string state, string? detail = null, TimeSpan age = default)
        => new(state, detail, false, 10m, "v", DateTime.SpecifyKind(_time.GetUtcNow().UtcDateTime - age, DateTimeKind.Unspecified));

    private static IReadOnlyList<BotOverview> Bots(BotReport? report, bool enabled = true, bool live = true) =>
    [
        new(1, "flow", [], [], [], [new BotUserRow(User, "tester", "XAUUSD", live, enabled, 1, new Dictionary<string, string>(), "v", report, false)]),
    ];

    [Fact]
    public void AFailureIsSaidOnceAndItsEndOnlyWhenTheBotStaysUp()
    {
        var watch = new BotWatch(_time);

        var alert = Assert.Single(watch.Look(Bots(Report("Failed", "Crashed"))));
        Assert.Equal(("Bot failed: LIVE XAUUSD (tester, flow)", "Crashed"), (alert.Title, alert.Body));
        Assert.Empty(watch.Look(Bots(Report("Failed", "Crashed"))));

        // Up for a moment, down again: no news either way.
        Assert.Empty(watch.Look(Bots(Report("Running"))));
        Assert.Empty(watch.Look(Bots(Report("Failed", "Crashed"))));

        Assert.Empty(watch.Look(Bots(Report("Running"))));
        _time.Advance(BotWatch.RecoveryHolds);
        Assert.StartsWith("Bot works again", Assert.Single(watch.Look(Bots(Report("Running")))).Title);
    }

    [Fact]
    public void AWarningOfARunningBotIsSaidOnce()
    {
        var watch = new BotWatch(_time);

        var alert = Assert.Single(watch.Look(Bots(Report("Running", "Warning: no calendar"))));

        Assert.Equal("no calendar", alert.Body);
        Assert.Empty(watch.Look(Bots(Report("Running", "Warning: no calendar"))));
        Assert.Empty(watch.Look(Bots(Report("Running", "News today"))));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SilenceIsSaidOnlyWhenItLasts(bool neverReported)
    {
        var watch = new BotWatch(_time);
        BotReport? Silent() => neverReported ? null : Report("Running", age: BotWatch.Silence + TimeSpan.FromSeconds(1));

        Assert.Empty(watch.Look(Bots(Silent(), live: false)));
        _time.Advance(BotWatch.SilenceHolds);

        Assert.StartsWith("No news from the bot: demo XAUUSD", Assert.Single(watch.Look(Bots(Silent(), live: false))).Title);
        Assert.Empty(watch.Look(Bots(Silent(), live: false)));
    }

    [Fact]
    public void ABotThatIsSwitchedOffIsNobodysWorry()
    {
        var watch = new BotWatch(_time);
        watch.Look(Bots(Report("Failed")));

        Assert.Empty(watch.Look(Bots(Report("Failed"), enabled: false)));
        Assert.Single(watch.Look(Bots(Report("Failed"))));
    }
}
