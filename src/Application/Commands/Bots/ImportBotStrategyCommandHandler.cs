using System.Text.Json;
using Application.Bots;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Domain.Exceptions;

namespace Application.Commands.Bots;

public readonly record struct ImportBotStrategyCommand(int BotId, string Symbol, JsonElement Parameters);

/// <param name="Ignored">Names in the file that were left out: the bot has no such parameter, or each user sets it for themselves.</param>
public sealed record ImportResult(int Imported, IReadOnlyList<string> Ignored);

/// <summary>Takes the strategy's values of one symbol from the <c>Parameters</c> object of a settings file (<c>.cbotset</c>), replacing what was there.</summary>
public sealed class ImportBotStrategyCommandHandler(IBotRepository repository, AuditTrail audit) : ICommandHandler<ImportBotStrategyCommand, ImportResult>
{
    public async Task<ImportResult> HandleAsync(ImportBotStrategyCommand request, CancellationToken cancellationToken)
    {
        if (request.Parameters.ValueKind != JsonValueKind.Object)
            throw new ConfigurationValidationException("The file has no list of parameters.");

        var bot = await BotAudit.FindAsync(repository, request.BotId, cancellationToken);
        var known = bot.Parameters.Select(p => p.Name).Except(bot.PersonalParameters).ToHashSet(StringComparer.Ordinal);

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var ignored = new List<string>();
        foreach (var property in request.Parameters.EnumerateObject())
        {
            if (!known.Contains(property.Name))
                ignored.Add(property.Name);
            else
                values[property.Name] = property.Value.ValueKind switch
                {
                    JsonValueKind.String => property.Value.GetString()!,
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    JsonValueKind.Number => property.Value.GetRawText(),
                    _ => throw new ConfigurationValidationException($"{property.Name}: not a simple value."),
                };
        }

        var before = (await repository.GetStrategySettings(bot.Id, cancellationToken)).SingleOrDefault(s => s.Symbol == request.Symbol)?.Values;
        await repository.SaveStrategySettings(bot.Id, request.Symbol, values, cancellationToken);

        if (BotAudit.Changes(before ?? new Dictionary<string, string>(), values) is { } changes)
            await audit.RecordAsync(before is null ? AuditAction.Added : AuditAction.Updated, AuditEntityTypes.TradingBot, bot.Id,
                $"{bot.Name} / {request.Symbol} / strategy, from a file", changes, cancellationToken);

        return new ImportResult(values.Count, ignored);
    }
}
