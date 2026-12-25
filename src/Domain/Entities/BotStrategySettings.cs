namespace Domain.Entities;

/// <summary>The values of the strategy parameters of one bot on one symbol, shared by every user. A parameter with no value here keeps the bot's own default.</summary>
public class BotStrategySettings
{
    public int Id { get; set; }
    public int TradingBotId { get; set; }

    /// <summary>The broker's name of the symbol, for example <c>XAUUSD</c>.</summary>
    public string Symbol { get; set; } = string.Empty;

    public IReadOnlyDictionary<string, string> Values { get; set; } = new Dictionary<string, string>();

    /// <summary>UTC.</summary>
    public DateTime UpdatedAt { get; set; }
}
