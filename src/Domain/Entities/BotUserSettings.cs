namespace Domain.Entities;

/// <summary>What one user chose for one bot on one symbol, apart for demo and for live: whether it runs for them, on which trading account, and their own values of the personal parameters.</summary>
public class BotUserSettings
{
    public int Id { get; set; }
    public int TradingBotId { get; set; }

    /// <summary>The panel user. No foreign key: the accounts live in another schema with its own migrations.</summary>
    public Guid UserId { get; set; }

    public string Symbol { get; set; } = string.Empty;

    /// <summary>Which of the user's two rows of this symbol this is: the one that trades real money, or the demo one.</summary>
    public bool IsLive { get; set; }

    public bool IsEnabled { get; set; }

    /// <summary>The trading account number at the broker (not a secret, and no password is ever stored here); <c>null</c> until the user gives it.</summary>
    public long? AccountNumber { get; set; }

    /// <summary>The account balance at which the bot stops for good, so that what is under it is never traded; <c>null</c>: no floor.</summary>
    public decimal? MinBalance { get; set; }

    public IReadOnlyDictionary<string, string> Values { get; set; } = new Dictionary<string, string>();

    /// <summary>UTC.</summary>
    public DateTime UpdatedAt { get; set; }
}
