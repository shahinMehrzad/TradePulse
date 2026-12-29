using Application.Bots;
using Domain.Entities;
using Domain.Exceptions;
using Domain.Services;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Infrastructure.Repositories;

public class BotRepository(ConfigDbContext context, TimeProvider time) : IBotRepository
{
    public async Task<IReadOnlyList<TradingBot>> GetBots(CancellationToken cancellationToken)
        => await context.TradingBots.AsNoTracking().OrderBy(b => b.Name).ToListAsync(cancellationToken);

    public async Task<int> SaveParameters(string name, IReadOnlyList<BotParameter> parameters, CancellationToken cancellationToken)
    {
        if (!TradingBot.IsValidName(name))
            throw new ConfigurationValidationException($"The name of a bot is 1 to {TradingBot.MaxNameLength} letters, digits, _ or -.");

        if (parameters.Any(p => string.IsNullOrWhiteSpace(p.Name) || string.IsNullOrWhiteSpace(p.Type))
            || parameters.DistinctBy(p => p.Name, StringComparer.Ordinal).Count() != parameters.Count)
            throw new ConfigurationValidationException("Every parameter needs a type and a name of its own.");

        var bot = await context.TradingBots.SingleOrDefaultAsync(b => b.Name == name, cancellationToken);
        if (bot is null)
            context.TradingBots.Add(bot = new TradingBot { Name = name });

        bot.Parameters = [.. parameters];
        await SaveAsync("A bot with this name was added at the same moment.", cancellationToken);

        return bot.Id;
    }

    public async Task SetPersonalParameters(int botId, IReadOnlyList<string> names, CancellationToken cancellationToken)
    {
        var bot = await context.TradingBots.SingleOrDefaultAsync(b => b.Id == botId, cancellationToken)
            ?? throw new ConfigurationNotFoundException("The bot does not exist.");

        if (names.FirstOrDefault(n => bot.Parameters.All(p => p.Name != n) && !bot.PersonalParameters.Contains(n)) is { } unknown)
            throw new ConfigurationValidationException($"{unknown}: the bot has no such parameter.");

        bot.PersonalParameters = [.. names.Distinct(StringComparer.Ordinal)];
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BotStrategySettings>> GetStrategySettings(int botId, CancellationToken cancellationToken)
        => await context.BotStrategySettings.AsNoTracking().Where(s => s.TradingBotId == botId).OrderBy(s => s.Symbol).ToListAsync(cancellationToken);

    public async Task SaveStrategySettings(int botId, string symbol, IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken)
    {
        var bot = await FindBotAsync(botId, symbol, cancellationToken);
        if (BotSettingRules.FindProblem(bot, values, personal: false) is { } problem)
            throw new ConfigurationValidationException(problem);

        var row = await context.BotStrategySettings.SingleOrDefaultAsync(s => s.TradingBotId == botId && s.Symbol == symbol, cancellationToken);
        if (row is null)
            context.BotStrategySettings.Add(row = new BotStrategySettings { TradingBotId = botId, Symbol = symbol });

        row.Values = new Dictionary<string, string>(values, StringComparer.Ordinal);
        row.UpdatedAt = Now();
        await SaveAsync("These settings were saved at the same moment by somebody else.", cancellationToken);
    }

    public async Task<IReadOnlyList<BotUserSettings>> GetUserSettings(int botId, CancellationToken cancellationToken)
        => await context.BotUserSettings.AsNoTracking().Where(s => s.TradingBotId == botId).OrderBy(s => s.Symbol).ThenBy(s => s.UserId).ThenBy(s => s.IsLive).ToListAsync(cancellationToken);

    public async Task SaveUserSettings(BotUserSettings settings, CancellationToken cancellationToken)
    {
        var bot = await FindBotAsync(settings.TradingBotId, settings.Symbol, cancellationToken);
        if (BotSettingRules.FindProblem(bot, settings.Values, personal: true) is { } problem)
            throw new ConfigurationValidationException(problem);

        if (settings.AccountNumber is <= 0)
            throw new ConfigurationValidationException("An account number is a positive number.");

        if (settings.MinBalance is <= 0)
            throw new ConfigurationValidationException("The balance at which the bot stops is a positive amount, or empty.");

        if (settings.IsEnabled && settings.AccountNumber is null)
            throw new ConfigurationValidationException("A bot can be switched on only with an account number.");

        // Two users trading one account would undo each other's limits.
        if (settings.AccountNumber is { } account
            && await context.BotUserSettings.AnyAsync(s => s.AccountNumber == account && s.UserId != settings.UserId, cancellationToken))
            throw new ConfigurationConflictException("Another user has this account number.");

        // An account is either a demo or a live one, so the same number in both rows is a mistake, and a costly one.
        if (settings.AccountNumber is { } number
            && await context.BotUserSettings.AnyAsync(s => s.AccountNumber == number && s.IsLive != settings.IsLive, cancellationToken))
            throw new ConfigurationValidationException(
                $"This account number is used for {(settings.IsLive ? "demo" : "live")} settings: demo and live need accounts of their own.");

        var row = await context.BotUserSettings.SingleOrDefaultAsync(
            s => s.TradingBotId == settings.TradingBotId && s.UserId == settings.UserId && s.Symbol == settings.Symbol && s.IsLive == settings.IsLive,
            cancellationToken);
        if (row is null)
            context.BotUserSettings.Add(row = new BotUserSettings
            {
                TradingBotId = settings.TradingBotId, UserId = settings.UserId, Symbol = settings.Symbol, IsLive = settings.IsLive,
            });

        row.IsEnabled = settings.IsEnabled;
        row.AccountNumber = settings.AccountNumber;
        row.MinBalance = settings.MinBalance;
        row.Values = new Dictionary<string, string>(settings.Values, StringComparer.Ordinal);
        row.UpdatedAt = Now();
        await SaveAsync("These settings were saved at the same moment from somewhere else.", cancellationToken);
    }

    public async Task SwitchOff(int userSettingsId, CancellationToken cancellationToken)
    {
        var row = await context.BotUserSettings.SingleOrDefaultAsync(s => s.Id == userSettingsId, cancellationToken)
            ?? throw new ConfigurationNotFoundException("There are no settings for this symbol.");

        row.IsEnabled = false;
        row.UpdatedAt = Now();
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BotStatus>> GetStatuses(int botId, CancellationToken cancellationToken)
        => await context.BotStatuses.AsNoTracking().Where(s => s.TradingBotId == botId).OrderBy(s => s.Symbol).ThenBy(s => s.UserId).ToListAsync(cancellationToken);

    public async Task SaveStatus(BotStatus status, CancellationToken cancellationToken)
    {
        await FindBotAsync(status.TradingBotId, status.Symbol, cancellationToken);

        var row = await context.BotStatuses.SingleOrDefaultAsync(
            s => s.TradingBotId == status.TradingBotId && s.UserId == status.UserId && s.Symbol == status.Symbol && s.IsLive == status.IsLive,
            cancellationToken);
        if (row is null)
            context.BotStatuses.Add(row = new BotStatus
            {
                TradingBotId = status.TradingBotId, UserId = status.UserId, Symbol = status.Symbol, IsLive = status.IsLive,
            });

        row.State = status.State;
        row.Detail = status.Detail is { Length: > BotStatus.MaxDetailLength } detail ? detail[..BotStatus.MaxDetailLength] : status.Detail;
        row.IsLiveAccount = status.IsLiveAccount;
        row.Balance = status.Balance;
        row.AppliedVersion = status.AppliedVersion;
        row.ReportedAt = Now();
        await SaveAsync("This report arrived twice at the same moment.", cancellationToken);
    }

    public async Task<IReadOnlyList<BotApiKey>> GetApiKeys(CancellationToken cancellationToken)
        => await context.BotApiKeys.AsNoTracking().OrderBy(k => k.Id).ToListAsync(cancellationToken);

    public async Task<int> AddApiKey(string name, string keyHash, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > BotApiKey.MaxNameLength)
            throw new ConfigurationValidationException($"A key needs a name of at most {BotApiKey.MaxNameLength} characters.");

        var key = new BotApiKey { Name = name.Trim(), KeyHash = keyHash };
        context.BotApiKeys.Add(key);
        await SaveAsync("This key exists already.", cancellationToken);

        return key.Id;
    }

    public async Task<BotApiKey?> FindActiveApiKey(string keyHash, CancellationToken cancellationToken)
        => await context.BotApiKeys.AsNoTracking().SingleOrDefaultAsync(k => k.KeyHash == keyHash && k.RevokedAt == null, cancellationToken);

    public async Task RevokeApiKey(int id, CancellationToken cancellationToken)
    {
        var key = await context.BotApiKeys.SingleOrDefaultAsync(k => k.Id == id, cancellationToken)
            ?? throw new ConfigurationNotFoundException("The key does not exist.");

        key.RevokedAt ??= Now();
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task<TradingBot> FindBotAsync(int botId, string symbol, CancellationToken cancellationToken)
    {
        if (!BotSettingRules.IsValidSymbol(symbol))
            throw new ConfigurationValidationException("A symbol is 2 to 20 capital letters and digits, like XAUUSD.");

        return await context.TradingBots.AsNoTracking().SingleOrDefaultAsync(b => b.Id == botId, cancellationToken)
            ?? throw new ConfigurationNotFoundException("The bot does not exist.");
    }

    private DateTime Now() => DateTime.SpecifyKind(time.GetUtcNow().UtcDateTime, DateTimeKind.Unspecified);

    private async Task SaveAsync(string conflict, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // The unique index is the real guard; a check before saving can lose a race.
            throw new ConfigurationConflictException(conflict, ex);
        }
    }
}
