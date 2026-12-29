using Dapper;
using Domain.Entities;
using Domain.Exceptions;
using Infrastructure.Persistence;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Infrastructure.IntegrationTests;

/// <summary>The trading bots and their settings, on a real Postgres with the real migrations.</summary>
[Collection(PostgresCollection.Name)]
public class BotRepositoryTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly Guid First = Guid.NewGuid();
    private static readonly Guid Second = Guid.NewGuid();

    private static readonly BotParameter[] Parameters = [new("Size", "Double", "1", MinValue: 0.5), new("Count", "Integer", "3")];

    private async Task<Func<BotRepository>> NewDatabaseAsync()
    {
        var database = $"bots_{Guid.NewGuid():N}";
        await using var admin = new NpgsqlConnection(postgres.ConnectionString);
        await admin.ExecuteAsync($"CREATE DATABASE {database}");

        var connectionString = new NpgsqlConnectionStringBuilder(postgres.ConnectionString) { Database = database }.ConnectionString;
        var options = new DbContextOptionsBuilder<ConfigDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "config"))
            .Options;

        await using var context = new ConfigDbContext(options);
        await context.Database.MigrateAsync(Ct);

        // A context per repository, as a request has: nothing is answered from what an earlier call tracked.
        return () => new BotRepository(new ConfigDbContext(options), TimeProvider.System);
    }

    private static async Task<int> NewBotAsync(Func<BotRepository> repository)
    {
        var id = await repository().SaveParameters("bot", Parameters, Ct);
        await repository().SetPersonalParameters(id, ["Size"], Ct);
        return id;
    }

    private static BotUserSettings Row(int botId, Guid user, long? account, bool enabled = true, string size = "2") => new()
    {
        TradingBotId = botId, UserId = user, Symbol = "XAUUSD", AccountNumber = account, IsEnabled = enabled,
        Values = new Dictionary<string, string> { ["Size"] = size },
    };

    [Fact]
    public async Task ANewVersionOfABotReplacesItsParametersAndKeepsTheChoiceOfPersonalOnes()
    {
        var repository = await NewDatabaseAsync();
        var id = await NewBotAsync(repository);

        var again = await repository().SaveParameters("bot", [.. Parameters, new BotParameter("Extra", "Boolean")], Ct);

        var bot = Assert.Single(await repository().GetBots(Ct));
        Assert.Equal(id, again);
        Assert.Equal(["Size", "Count", "Extra"], bot.Parameters.Select(p => p.Name));
        Assert.Equal(Parameters[0], bot.Parameters[0]);
        Assert.Equal(["Size"], bot.PersonalParameters);
    }

    [Fact]
    public async Task AParameterListWithTheSameNameTwiceIsRefused()
    {
        var repository = await NewDatabaseAsync();

        await Assert.ThrowsAsync<ConfigurationValidationException>(() => repository().SaveParameters("bot", [Parameters[0], Parameters[0]], Ct));
    }

    [Fact]
    public async Task StrategySettingsAreOneRowPerSymbolAndAreReplaced()
    {
        var repository = await NewDatabaseAsync();
        var id = await NewBotAsync(repository);

        await repository().SaveStrategySettings(id, "XAUUSD", new Dictionary<string, string> { ["Count"] = "4" }, Ct);
        await repository().SaveStrategySettings(id, "XAUUSD", new Dictionary<string, string> { ["Count"] = "5" }, Ct);

        Assert.Equal("5", Assert.Single(await repository().GetStrategySettings(id, Ct)).Values["Count"]);
        await Assert.ThrowsAsync<ConfigurationValidationException>(
            () => repository().SaveStrategySettings(id, "XAUUSD", new Dictionary<string, string> { ["Size"] = "2" }, Ct));
    }

    [Fact]
    public async Task EachUserHasTheirOwnRowAndNobodyTakesAnothersAccount()
    {
        var repository = await NewDatabaseAsync();
        var id = await NewBotAsync(repository);

        await repository().SaveUserSettings(Row(id, First, 111), Ct);
        await repository().SaveUserSettings(Row(id, Second, 222, size: "3"), Ct);
        await repository().SaveUserSettings(Row(id, First, 111, enabled: false), Ct);

        var rows = await repository().GetUserSettings(id, Ct);
        Assert.Equal(2, rows.Count);
        Assert.False(rows.Single(r => r.UserId == First).IsEnabled);
        Assert.Equal("3", rows.Single(r => r.UserId == Second).Values["Size"]);
        await Assert.ThrowsAsync<ConfigurationConflictException>(() => repository().SaveUserSettings(Row(id, Second, 111), Ct));

        // Demo and live are two rows of one user and symbol, each with an account of its own.
        var live = Row(id, First, 333, size: "4");
        live.IsLive = true;
        live.MinBalance = 100.5m;
        await repository().SaveUserSettings(live, Ct);
        live.AccountNumber = 111;
        await Assert.ThrowsAsync<ConfigurationValidationException>(() => repository().SaveUserSettings(live, Ct));

        var mine = (await repository().GetUserSettings(id, Ct)).Where(r => r.UserId == First).ToList();
        Assert.Equal(100.5m, mine.Single(r => r.IsLive).MinBalance);
        Assert.Equal([(false, 111L), (true, 333L)], mine.Select(r => (r.IsLive, r.AccountNumber!.Value)));
    }

    [Fact]
    public async Task ABotIsNotSwitchedOnWithoutAnAccountOrWithABadValue()
    {
        var repository = await NewDatabaseAsync();
        var id = await NewBotAsync(repository);

        await Assert.ThrowsAsync<ConfigurationValidationException>(() => repository().SaveUserSettings(Row(id, First, null), Ct));
        await Assert.ThrowsAsync<ConfigurationValidationException>(() => repository().SaveUserSettings(Row(id, First, 111, size: "0.1"), Ct));
        await Assert.ThrowsAsync<ConfigurationNotFoundException>(() => repository().SaveUserSettings(Row(id + 1, First, 111), Ct));
        Assert.Empty(await repository().GetUserSettings(id, Ct));
    }

    [Fact]
    public async Task ARevokedKeyIsNotFoundAnyMore()
    {
        var repository = await NewDatabaseAsync();
        var hash = new string('a', 64);
        var id = await repository().AddApiKey("server", hash, Ct);

        Assert.Equal(id, (await repository().FindActiveApiKey(hash, Ct))?.Id);
        await repository().RevokeApiKey(id, Ct);

        Assert.Null(await repository().FindActiveApiKey(hash, Ct));
        Assert.NotNull(Assert.Single(await repository().GetApiKeys(Ct)).RevokedAt);
    }
}
