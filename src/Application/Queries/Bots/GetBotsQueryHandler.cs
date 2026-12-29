using Application.Bots;
using Application.Dtos.Bots;
using Application.Interfaces;
using Domain.Services;

namespace Application.Queries.Bots;

public readonly record struct GetBotsQuery(Guid CurrentUserId);

public sealed class GetBotsQueryHandler(IBotRepository repository, IUserAdministration users) : ICommandHandler<GetBotsQuery, IReadOnlyList<BotOverview>>
{
    public async Task<IReadOnlyList<BotOverview>> HandleAsync(GetBotsQuery request, CancellationToken cancellationToken)
    {
        var bots = await repository.GetBots(cancellationToken);
        if (bots.Count == 0)
            return [];

        var names = (await users.ListAsync(cancellationToken)).ToDictionary(u => u.Id, u => u.UserName);
        var result = new List<BotOverview>(bots.Count);
        foreach (var bot in bots)
        {
            var strategies = await repository.GetStrategySettings(bot.Id, cancellationToken);
            var reports = (await repository.GetStatuses(bot.Id, cancellationToken)).ToDictionary(s => (s.UserId, s.Symbol, s.IsLive));
            var rows = (await repository.GetUserSettings(bot.Id, cancellationToken)).Select(row =>
            {
                var strategy = strategies.FirstOrDefault(s => s.Symbol == row.Symbol)?.Values ?? new Dictionary<string, string>();
                var report = reports.GetValueOrDefault((row.UserId, row.Symbol, row.IsLive));
                return new BotUserRow(
                    row.UserId, names.GetValueOrDefault(row.UserId, "?"), row.Symbol, row.IsLive, row.IsEnabled, row.AccountNumber, row.Values,
                    BotAssignments.Version(row.AccountNumber, BotSettingRules.Merge(bot, strategy, row.Values)),
                    report is null ? null : new BotReport(report.State.ToString(), report.Detail, report.IsLiveAccount, report.Balance, report.AppliedVersion, report.ReportedAt),
                    row.UserId == request.CurrentUserId, row.MinBalance);
            });

            result.Add(new BotOverview(
                bot.Id, bot.Name, bot.Parameters, bot.PersonalParameters,
                [.. strategies.Select(s => new BotSymbolStrategy(s.Symbol, s.Values, s.UpdatedAt))], [.. rows]));
        }

        return result;
    }
}
