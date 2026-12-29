using Application.Bots;
using Application.Dtos.Bots;
using Application.Interfaces;
using Domain.Exceptions;
using Domain.Services;

namespace Application.Queries.Bots;

public readonly record struct GetBotAssignmentsQuery(string BotName);

/// <summary>
/// What the program that runs a bot should be running. Rows that are switched off are told too, so that it stops them. A row of a user who is
/// disabled or gone is told as switched off: an account that may not sign in may not trade either.
/// </summary>
public sealed class GetBotAssignmentsQueryHandler(IBotRepository repository, IUserAdministration users)
    : ICommandHandler<GetBotAssignmentsQuery, IReadOnlyList<BotAssignment>>
{
    public async Task<IReadOnlyList<BotAssignment>> HandleAsync(GetBotAssignmentsQuery request, CancellationToken cancellationToken)
    {
        var bot = (await repository.GetBots(cancellationToken)).SingleOrDefault(b => b.Name == request.BotName)
            ?? throw new ConfigurationNotFoundException("The bot does not exist.");

        var accounts = (await users.ListAsync(cancellationToken)).ToDictionary(u => u.Id);
        var strategies = (await repository.GetStrategySettings(bot.Id, cancellationToken)).ToDictionary(s => s.Symbol, s => s.Values);

        return
        [
            .. (await repository.GetUserSettings(bot.Id, cancellationToken))
                .Where(row => row.AccountNumber is not null)
                .Select(row =>
                {
                    var user = accounts.GetValueOrDefault(row.UserId);
                    var parameters = BotSettingRules.Merge(bot, strategies.GetValueOrDefault(row.Symbol) ?? new Dictionary<string, string>(), row.Values);
                    return new BotAssignment(
                        row.UserId, user?.UserName ?? "?", row.Symbol, row.IsLive, row.IsEnabled && user is { IsDisabled: false }, row.AccountNumber!.Value,
                        parameters, BotAssignments.Version(row.AccountNumber, parameters), row.MinBalance);
                })
        ];
    }
}
