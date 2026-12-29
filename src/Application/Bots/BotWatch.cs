using Application.Dtos.Bots;
using Application.Notifications;

namespace Application.Bots;

/// <summary>
/// Looks at what the bots that are switched on last said, and names what an admin should hear about: a bot that failed or warns, one nobody has heard
/// from (the program that runs them, or its machine, is gone), and later that it works again. One message per trouble, however long it lasts.
/// Holds what it has said in memory only: after a restart a trouble that is still there is said once more.
/// </summary>
public sealed class BotWatch(TimeProvider time)
{
    /// <summary>The runner reports every few seconds; silence for this long is not a slow round any more.</summary>
    public static readonly TimeSpan Silence = TimeSpan.FromMinutes(3);

    /// <summary>A bot that was just switched on has not reported yet, so silence has to last before it is said.</summary>
    public static readonly TimeSpan SilenceHolds = TimeSpan.FromMinutes(1);

    /// <summary>A bot that keeps crashing runs for a moment in between: only one that stays up is said to work again.</summary>
    public static readonly TimeSpan RecoveryHolds = TimeSpan.FromMinutes(2);

    /// <summary>A report of a running bot that starts with this says something an admin should hear.</summary>
    public const string WarningPrefix = "Warning: ";

    private sealed class Seen
    {
        public DateTimeOffset? TroubleSince { get; set; }
        public DateTimeOffset? GoodSince { get; set; }
        public bool Told { get; set; }
        public bool Warned { get; set; }
    }

    private readonly Dictionary<(int, Guid, string, bool), Seen> _rows = [];

    public IReadOnlyList<Alert> Look(IReadOnlyList<BotOverview> bots)
    {
        var now = time.GetUtcNow();
        var alerts = new List<Alert>();
        var on = new HashSet<(int, Guid, string, bool)>();

        foreach (var bot in bots)
        {
            foreach (var row in bot.Users.Where(u => u.IsEnabled))
            {
                var key = (bot.Id, row.UserId, row.Symbol, row.IsLive);
                on.Add(key);
                if (!_rows.TryGetValue(key, out var seen))
                    _rows[key] = seen = new Seen();

                var name = $"{(row.IsLive ? "LIVE" : "demo")} {row.Symbol} ({row.UserName}, {bot.Name})";
                var silent = row.Report is null || now.UtcDateTime - DateTime.SpecifyKind(row.Report.ReportedAt, DateTimeKind.Utc) > Silence;
                var failed = !silent && row.Report!.State == "Failed";

                if (silent || failed)
                {
                    seen.GoodSince = null;
                    seen.TroubleSince ??= now;
                    if (!seen.Told && (failed || now - seen.TroubleSince >= SilenceHolds))
                    {
                        seen.Told = true;
                        alerts.Add(failed
                            ? new Alert($"Bot failed: {name}", row.Report!.Detail ?? "No reason was given.")
                            : new Alert($"No news from the bot: {name}", "It is switched on but does not report. Check the server."));
                    }
                }
                else if (row.Report!.State == "Running")
                {
                    seen.TroubleSince = null;
                    seen.GoodSince ??= now;
                    var warning = row.Report.Detail?.StartsWith(WarningPrefix, StringComparison.Ordinal) == true;
                    if (warning && !seen.Warned)
                        alerts.Add(new Alert($"Bot warning: {name}", row.Report.Detail![WarningPrefix.Length..]));
                    seen.Warned = warning;
                    if (seen.Told && now - seen.GoodSince >= RecoveryHolds)
                    {
                        seen.Told = false;
                        alerts.Add(new Alert($"Bot works again: {name}", "It is running."));
                    }
                }
            }
        }

        // A bot that was switched off is forgotten: switching it on again starts afresh.
        foreach (var key in _rows.Keys.Where(k => !on.Contains(k)).ToList())
            _rows.Remove(key);

        return alerts;
    }
}
