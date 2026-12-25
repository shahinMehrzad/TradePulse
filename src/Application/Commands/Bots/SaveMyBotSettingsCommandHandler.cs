using Application.Bots;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Domain.Exceptions;

namespace Application.Commands.Bots;

public readonly record struct SaveMyBotSettingsCommand(
    int BotId, Guid UserId, string Symbol, bool IsEnabled, long? AccountNumber, IReadOnlyDictionary<string, string> Values);

/// <summary>Switching off is its own command, so that it never needs a fresh code and cannot fail over a value.</summary>
public readonly record struct SwitchOffMyBotCommand(int BotId, Guid UserId, string Symbol);

public sealed class SaveMyBotSettingsCommandHandler(IBotRepository repository, AuditTrail audit) : ICommandHandler<SaveMyBotSettingsCommand, bool>
{
    public async Task<bool> HandleAsync(SaveMyBotSettingsCommand request, CancellationToken cancellationToken)
    {
        var bot = await BotAudit.FindAsync(repository, request.BotId, cancellationToken);
        var before = (await repository.GetUserSettings(bot.Id, cancellationToken))
            .SingleOrDefault(s => s.UserId == request.UserId && s.Symbol == request.Symbol);

        var row = new BotUserSettings
        {
            TradingBotId = bot.Id, UserId = request.UserId, Symbol = request.Symbol, IsEnabled = request.IsEnabled,
            AccountNumber = request.AccountNumber, Values = request.Values,
        };
        await repository.SaveUserSettings(row, cancellationToken);

        if (BotAudit.Changes(Describe(before), Describe(row)) is { } changes)
            await audit.RecordAsync(before is null ? AuditAction.Added : AuditAction.Updated, AuditEntityTypes.TradingBot, bot.Id,
                $"{bot.Name} / {request.Symbol} / personal", changes, cancellationToken);
        return true;
    }

    private static Dictionary<string, string> Describe(BotUserSettings? row)
    {
        if (row is null)
            return [];

        var values = new Dictionary<string, string>(row.Values, StringComparer.Ordinal) { ["running"] = row.IsEnabled ? "on" : "off" };
        if (row.AccountNumber is { } account)
            values["account"] = account.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return values;
    }
}

public sealed class SwitchOffMyBotCommandHandler(IBotRepository repository, AuditTrail audit) : ICommandHandler<SwitchOffMyBotCommand, bool>
{
    public async Task<bool> HandleAsync(SwitchOffMyBotCommand request, CancellationToken cancellationToken)
    {
        var bot = await BotAudit.FindAsync(repository, request.BotId, cancellationToken);
        var row = (await repository.GetUserSettings(bot.Id, cancellationToken))
            .SingleOrDefault(s => s.UserId == request.UserId && s.Symbol == request.Symbol)
            ?? throw new ConfigurationNotFoundException("There are no settings for this symbol.");
        if (!row.IsEnabled)
            return true;

        await repository.SwitchOff(row.Id, cancellationToken);
        await audit.RecordAsync(AuditAction.Updated, AuditEntityTypes.TradingBot, bot.Id, $"{bot.Name} / {request.Symbol} / personal",
            "running on -> off", cancellationToken);
        return true;
    }
}
