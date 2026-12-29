using Application.Bots;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Domain.Exceptions;

namespace Application.Commands.Bots;

public readonly record struct PublishBotParametersCommand(string BotName, IReadOnlyList<BotParameter> Parameters);

public readonly record struct ReportBotStatusCommand(
    string BotName, Guid UserId, string Symbol, bool IsLive, BotStateEnum State, string? Detail, bool? IsLiveAccount, decimal? Balance, string? AppliedVersion);

public sealed class PublishBotParametersCommandHandler(IBotRepository repository, AuditTrail audit) : ICommandHandler<PublishBotParametersCommand, int>
{
    public async Task<int> HandleAsync(PublishBotParametersCommand request, CancellationToken cancellationToken)
    {
        var before = (await repository.GetBots(cancellationToken)).SingleOrDefault(b => b.Name == request.BotName);
        var id = await repository.SaveParameters(request.BotName, request.Parameters, cancellationToken);

        // The bot reports its list at every start: only a change is worth a line.
        var old = before?.Parameters.Select(p => p.Name).ToList() ?? [];
        var now = request.Parameters.Select(p => p.Name).ToList();
        if (before is null || !old.ToHashSet().SetEquals(now))
            await audit.RecordAsync(before is null ? AuditAction.Added : AuditAction.Updated, AuditEntityTypes.TradingBot, id, $"{request.BotName} / parameters",
                before is null ? $"{now.Count} parameters" : $"added: {string.Join(", ", now.Except(old))}; removed: {string.Join(", ", old.Except(now))}",
                cancellationToken);

        return id;
    }
}

public sealed class ReportBotStatusCommandHandler(IBotRepository repository) : ICommandHandler<ReportBotStatusCommand, bool>
{
    public async Task<bool> HandleAsync(ReportBotStatusCommand request, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.State))
            throw new ConfigurationValidationException("Unknown state.");

        var bot = (await repository.GetBots(cancellationToken)).SingleOrDefault(b => b.Name == request.BotName)
            ?? throw new ConfigurationNotFoundException("The bot does not exist.");

        await repository.SaveStatus(new BotStatus
        {
            TradingBotId = bot.Id, UserId = request.UserId, Symbol = request.Symbol, IsLive = request.IsLive, State = request.State, Detail = request.Detail,
            IsLiveAccount = request.IsLiveAccount, Balance = request.Balance, AppliedVersion = request.AppliedVersion is { Length: <= 64 } v ? v : null,
        }, cancellationToken);
        return true;
    }
}
