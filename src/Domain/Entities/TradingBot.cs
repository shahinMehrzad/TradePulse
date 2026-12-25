namespace Domain.Entities;

/// <summary>
/// A trading program that lives apart from this repository and is set up from the panel. Nothing about what it does is known here: it tells the
/// panel which parameters it has (<see cref="Parameters"/>), the admins give them values, and the program that runs it reads them back.
/// </summary>
public class TradingBot
{
    public const int MaxNameLength = 64;

    public int Id { get; set; }

    /// <summary>Unique, and it does not change: the settings belong to it.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The list the bot last reported, in its own order. A new version of the bot may add and remove entries.</summary>
    public IReadOnlyList<BotParameter> Parameters { get; set; } = [];

    /// <summary>
    /// The names of the parameters each user sets for themselves (size of a trade, risk). Every other parameter is part of the strategy, with one
    /// value for all users. Chosen by an admin: the bot does not say which is which.
    /// </summary>
    public IReadOnlyList<string> PersonalParameters { get; set; } = [];

    /// <summary>UTC. Stored as <c>timestamp</c> (no zone) like every other time column.</summary>
    public DateTime CreateDate { get; set; }

    public static bool IsValidName(string? name) =>
        name is { Length: >= 1 and <= MaxNameLength } && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-');
}
