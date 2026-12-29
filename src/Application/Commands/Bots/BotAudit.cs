using Application.Bots;
using Domain.Entities;
using Domain.Exceptions;

namespace Application.Commands.Bots;

internal static class BotAudit
{
    public static async Task<TradingBot> FindAsync(IBotRepository repository, int botId, CancellationToken cancellationToken)
        => (await repository.GetBots(cancellationToken)).SingleOrDefault(b => b.Id == botId)
           ?? throw new ConfigurationNotFoundException("The bot does not exist.");

    public static string Personal(string bot, string symbol, bool live) => $"{bot} / {symbol} / personal / {(live ? "live" : "demo")}";

    /// <summary>What is different between two sets of values, or <c>null</c> when nothing is. "default" stands for a value that is not set.</summary>
    public static string? Changes(IReadOnlyDictionary<string, string> before, IReadOnlyDictionary<string, string> after)
    {
        var changes = before.Keys.Union(after.Keys, StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .Select(name => (name, old: before.GetValueOrDefault(name, "default"), now: after.GetValueOrDefault(name, "default")))
            .Where(c => c.old != c.now)
            .Select(c => $"{c.name} {c.old} -> {c.now}");

        return string.Join("; ", changes) is { Length: > 0 } joined ? joined : null;
    }
}
