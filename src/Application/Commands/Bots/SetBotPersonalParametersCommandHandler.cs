using Application.Bots;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;

namespace Application.Commands.Bots;

public readonly record struct SetBotPersonalParametersCommand(int BotId, IReadOnlyList<string> Names);

public sealed class SetBotPersonalParametersCommandHandler(IBotRepository repository, AuditTrail audit) : ICommandHandler<SetBotPersonalParametersCommand, bool>
{
    public async Task<bool> HandleAsync(SetBotPersonalParametersCommand request, CancellationToken cancellationToken)
    {
        var bot = await BotAudit.FindAsync(repository, request.BotId, cancellationToken);
        await repository.SetPersonalParameters(bot.Id, request.Names, cancellationToken);

        await audit.RecordAsync(AuditAction.Updated, AuditEntityTypes.TradingBot, bot.Id, $"{bot.Name} / personal parameters",
            $"{string.Join(", ", bot.PersonalParameters)} -> {string.Join(", ", request.Names)}", cancellationToken);
        return true;
    }
}
