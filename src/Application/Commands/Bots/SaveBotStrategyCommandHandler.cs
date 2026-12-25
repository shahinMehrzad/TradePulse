using Application.Bots;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;

namespace Application.Commands.Bots;

public readonly record struct SaveBotStrategyCommand(int BotId, string Symbol, IReadOnlyDictionary<string, string> Values);

public sealed class SaveBotStrategyCommandHandler(IBotRepository repository, AuditTrail audit) : ICommandHandler<SaveBotStrategyCommand, bool>
{
    public async Task<bool> HandleAsync(SaveBotStrategyCommand request, CancellationToken cancellationToken)
    {
        var bot = await BotAudit.FindAsync(repository, request.BotId, cancellationToken);
        var before = (await repository.GetStrategySettings(bot.Id, cancellationToken)).SingleOrDefault(s => s.Symbol == request.Symbol)?.Values;

        await repository.SaveStrategySettings(bot.Id, request.Symbol, request.Values, cancellationToken);

        if (BotAudit.Changes(before ?? new Dictionary<string, string>(), request.Values) is { } changes)
            await audit.RecordAsync(before is null ? AuditAction.Added : AuditAction.Updated, AuditEntityTypes.TradingBot, bot.Id,
                $"{bot.Name} / {request.Symbol} / strategy", changes, cancellationToken);
        return true;
    }
}
