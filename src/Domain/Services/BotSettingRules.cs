using System.Globalization;
using Domain.Entities;

namespace Domain.Services;

/// <summary>What the values of a bot's parameters may be, and which of them reach the bot.</summary>
public static class BotSettingRules
{
    public const int MaxValueLength = 256;

    public static bool IsValidSymbol(string? symbol) =>
        symbol is { Length: >= 2 and <= 20 } && symbol.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c));

    /// <summary>What is wrong with a value, in words fit to show to an admin; <c>null</c> when it is fine.</summary>
    public static string? FindProblem(BotParameter parameter, string value)
    {
        if (value.Length > MaxValueLength)
            return $"{parameter.Name}: a value is at most {MaxValueLength} characters.";

        if (parameter.Choices is { Count: > 0 } choices)
            return choices.Any(c => c.Value == value) ? null : $"{parameter.Name}: one of {string.Join(", ", choices.Select(c => c.Label))}.";

        double number;
        switch (parameter.Type)
        {
            case "Boolean":
                return bool.TryParse(value, out _) ? null : $"{parameter.Name}: true or false.";
            case "Integer":
                if (!long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var whole))
                    return $"{parameter.Name}: a whole number.";
                number = whole;
                break;
            case "Double":
                if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number) || !double.IsFinite(number))
                    return $"{parameter.Name}: a number, with a point for decimals.";
                break;
            default:
                return null;
        }

        if (number < parameter.MinValue)
            return string.Create(CultureInfo.InvariantCulture, $"{parameter.Name}: at least {parameter.MinValue}.");

        return number > parameter.MaxValue ? string.Create(CultureInfo.InvariantCulture, $"{parameter.Name}: at most {parameter.MaxValue}.") : null;
    }

    /// <summary>
    /// The first thing wrong with a set of values that is about to be saved: a name the bot does not have, a name that belongs to the other level
    /// (<paramref name="personal"/> says which level is being saved), or a value its parameter does not accept.
    /// </summary>
    public static string? FindProblem(TradingBot bot, IReadOnlyDictionary<string, string> values, bool personal)
    {
        var parameters = bot.Parameters.ToDictionary(p => p.Name, StringComparer.Ordinal);
        foreach (var (name, value) in values)
        {
            if (!parameters.TryGetValue(name, out var parameter))
                return $"{name}: the bot has no such parameter.";

            if (bot.PersonalParameters.Contains(name, StringComparer.Ordinal) != personal)
                return personal ? $"{name}: this is a setting of the strategy, not a personal one." : $"{name}: each user sets this for themselves.";

            if (FindProblem(parameter, value) is { } problem)
                return problem;
        }

        return null;
    }

    /// <summary>
    /// What the bot is given for one user: the strategy's values and the user's own personal ones. Stored values of parameters the bot no longer
    /// has, or that have since moved to the other level, are left out (the bot refuses a name it does not know).
    /// </summary>
    public static IReadOnlyDictionary<string, string> Merge(TradingBot bot, IReadOnlyDictionary<string, string> strategy, IReadOnlyDictionary<string, string> personal)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var parameter in bot.Parameters)
        {
            var source = bot.PersonalParameters.Contains(parameter.Name, StringComparer.Ordinal) ? personal : strategy;
            if (source.TryGetValue(parameter.Name, out var value))
                result[parameter.Name] = value;
        }

        return result;
    }
}
