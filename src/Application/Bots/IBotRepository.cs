using Domain.Entities;

namespace Application.Bots;

/// <summary>The trading bots, their settings and their keys (<c>config.trading_bots</c> and the <c>config.bot_*</c> tables). Written and read by the API only.</summary>
public interface IBotRepository
{
    Task<IReadOnlyList<TradingBot>> GetBots(CancellationToken cancellationToken);

    /// <summary>
    /// Adds the bot, or replaces the parameter list of the bot with this name (what a new version of it reports). The personal parameters an admin
    /// chose stay, those the new list no longer has too: a parameter that comes back is personal again. Returns the id.
    /// </summary>
    Task<int> SaveParameters(string name, IReadOnlyList<BotParameter> parameters, CancellationToken cancellationToken);

    /// <summary>Throws <see cref="Domain.Exceptions.ConfigurationNotFoundException"/> when the bot does not exist.</summary>
    Task SetPersonalParameters(int botId, IReadOnlyList<string> names, CancellationToken cancellationToken);

    Task<IReadOnlyList<BotStrategySettings>> GetStrategySettings(int botId, CancellationToken cancellationToken);

    /// <summary>Replaces the values of one symbol. Throws <see cref="Domain.Exceptions.ConfigurationValidationException"/> for what <see cref="Domain.Services.BotSettingRules"/> refuses.</summary>
    Task SaveStrategySettings(int botId, string symbol, IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken);

    /// <summary>Every user's rows of one bot.</summary>
    Task<IReadOnlyList<BotUserSettings>> GetUserSettings(int botId, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces one user's row of one symbol. Throws <see cref="Domain.Exceptions.ConfigurationValidationException"/> for bad values or for switching
    /// on without an account number, <see cref="Domain.Exceptions.ConfigurationConflictException"/> when the account number is another user's.
    /// </summary>
    Task SaveUserSettings(BotUserSettings settings, CancellationToken cancellationToken);

    /// <summary>Switches one user row off, whatever its values are.</summary>
    Task SwitchOff(int userSettingsId, CancellationToken cancellationToken);

    Task<IReadOnlyList<BotStatus>> GetStatuses(int botId, CancellationToken cancellationToken);

    /// <summary>Replaces the last report about one user's bot on one symbol.</summary>
    Task SaveStatus(BotStatus status, CancellationToken cancellationToken);

    Task<IReadOnlyList<BotApiKey>> GetApiKeys(CancellationToken cancellationToken);

    Task<int> AddApiKey(string name, string keyHash, CancellationToken cancellationToken);

    /// <summary>The key with this hash that has not been revoked, or <c>null</c>.</summary>
    Task<BotApiKey?> FindActiveApiKey(string keyHash, CancellationToken cancellationToken);

    /// <summary>Throws <see cref="Domain.Exceptions.ConfigurationNotFoundException"/> when the key does not exist.</summary>
    Task RevokeApiKey(int id, CancellationToken cancellationToken);
}
