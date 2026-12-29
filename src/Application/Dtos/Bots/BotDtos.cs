using Domain.Entities;

namespace Application.Dtos.Bots;

/// <summary>One bot as the panel shows it: its parameters, the strategy's values per symbol, and every user's own settings and last report.</summary>
public sealed record BotOverview(
    int Id, string Name, IReadOnlyList<BotParameter> Parameters, IReadOnlyList<string> PersonalParameters,
    IReadOnlyList<BotSymbolStrategy> Strategies, IReadOnlyList<BotUserRow> Users);

public sealed record BotSymbolStrategy(string Symbol, IReadOnlyDictionary<string, string> Values, DateTime UpdatedAt);

/// <param name="CurrentVersion">The version of what the bot should run with now; a report with another <c>AppliedVersion</c> means a change is waiting.</param>
public sealed record BotUserRow(
    Guid UserId, string UserName, string Symbol, bool IsLive, bool IsEnabled, long? AccountNumber, IReadOnlyDictionary<string, string> Values,
    string CurrentVersion, BotReport? Report, bool IsMine, decimal? MinBalance = null);

public sealed record BotReport(string State, string? Detail, bool? IsLiveAccount, decimal? Balance, string? AppliedVersion, DateTime ReportedAt);

/// <summary>What the program that runs a bot is told about one user's bot on one symbol.</summary>
/// <param name="Version">Changes when the account or any parameter does.</param>
public sealed record BotAssignment(
    Guid UserId, string UserName, string Symbol, bool IsLive, bool IsEnabled, long AccountNumber, IReadOnlyDictionary<string, string> Parameters,
    string Version, decimal? MinBalance = null);

public sealed record BotKeySummary(int Id, string Name, DateTime CreateDate, DateTime? RevokedAt);

/// <summary>A key that was just made. <see cref="Key"/> is shown this once and cannot be read again.</summary>
public sealed record CreatedBotKey(int Id, string Key);
