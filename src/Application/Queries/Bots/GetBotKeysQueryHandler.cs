using Application.Bots;
using Application.Dtos.Bots;
using Application.Interfaces;

namespace Application.Queries.Bots;

public readonly record struct GetBotKeysQuery;

public sealed class GetBotKeysQueryHandler(IBotRepository repository) : ICommandHandler<GetBotKeysQuery, IReadOnlyList<BotKeySummary>>
{
    public async Task<IReadOnlyList<BotKeySummary>> HandleAsync(GetBotKeysQuery request, CancellationToken cancellationToken)
        => [.. (await repository.GetApiKeys(cancellationToken)).Select(k => new BotKeySummary(k.Id, k.Name, k.CreateDate, k.RevokedAt))];
}
