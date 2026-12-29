namespace Domain.Entities;

public enum BotStateEnum
{
    Stopped = 0,
    Running = 1,
    Failed = 2,
}

/// <summary>What the program that runs a bot last said about one user's bot on one symbol.</summary>
public class BotStatus
{
    public const int MaxDetailLength = 256;

    public int Id { get; set; }
    public int TradingBotId { get; set; }
    public Guid UserId { get; set; }
    public string Symbol { get; set; } = string.Empty;

    /// <summary>Which of the user's rows of this symbol the report is about (see <see cref="BotUserSettings.IsLive"/>).</summary>
    public bool IsLive { get; set; }

    public BotStateEnum State { get; set; }

    /// <summary>A short line for the admin, for example why it failed. Never a secret.</summary>
    public string? Detail { get; set; }

    /// <summary>Whether the broker says the account is a live one; <c>null</c> when not known.</summary>
    public bool? IsLiveAccount { get; set; }

    public decimal? Balance { get; set; }

    /// <summary>The version of the assignment the bot runs with; differs from the current one while a change waits to be applied.</summary>
    public string? AppliedVersion { get; set; }

    /// <summary>UTC.</summary>
    public DateTime ReportedAt { get; set; }
}
