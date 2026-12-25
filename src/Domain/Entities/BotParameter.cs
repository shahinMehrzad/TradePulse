namespace Domain.Entities;

/// <summary>
/// One parameter of a <see cref="TradingBot"/>, as the bot describes it. <see cref="Type"/> is the bot platform's own word: <c>Double</c>,
/// <c>Integer</c> and <c>Boolean</c> are checked, anything else is kept as text. Values are text in the invariant culture everywhere.
/// </summary>
public record BotParameter(string Name, string Type, string? DefaultValue = null, string? Title = null, string? Group = null, double? MinValue = null, double? MaxValue = null, string? Description = null, IReadOnlyList<BotChoice>? Choices = null);

/// <summary>One of the values a parameter can take: what the bot is given, and the word shown for it.</summary>
public record BotChoice(string Value, string Label);
