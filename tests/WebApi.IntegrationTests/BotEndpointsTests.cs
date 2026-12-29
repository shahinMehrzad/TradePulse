using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace WebApi.IntegrationTests;

/// <summary>The trading bots: what the admins set from the panel, and what the program that runs them reads with its key.</summary>
public class BotEndpointsTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private record Created(int Id, string Key);
    private record Overview(int Id, string Name, List<string> PersonalParameters, List<Row> Users);
    private record Row(string UserName, string Symbol, bool IsEnabled, long? AccountNumber, string CurrentVersion, Report? Report);
    private record Report(string State, string? AppliedVersion);
    private record Assignment(Guid UserId, string Symbol, bool IsEnabled, long AccountNumber, Dictionary<string, string> Parameters, string Version);
    private record Imported([property: System.Text.Json.Serialization.JsonPropertyName("imported")] int Count, List<string> Ignored);

    private sealed record Clients(HttpClient Admin, HttpClient Elevated);

    private async Task<Clients> SignInAsync()
    {
        var token = (await (await api.AdminLoginAsync(api.CreateClient(), Ct)).Content.ReadFromJsonAsync<ApiFixture.Tokens>(Ct))!.AccessToken;
        var admin = api.CreateClient();
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var elevated = api.CreateClient();
        elevated.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        elevated.DefaultRequestHeaders.Add("X-Elevation", await api.AdminElevationAsync(token, Ct));
        return new Clients(admin, elevated);
    }

    private HttpClient BotClient(string key)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", key);
        return client;
    }

    private static async Task<Created> NewKeyAsync(Clients clients)
        => (await (await clients.Elevated.PostAsJsonAsync("/api/admin/bots/keys", new { name = "server" }, Ct)).Content.ReadFromJsonAsync<Created>(Ct))!;

    private static object Parameters => new
    {
        parameters = new object[]
        {
            new { name = "Size", type = "Double", defaultValue = "1", minValue = 0.5 },
            new { name = "Hours", type = "Boolean", defaultValue = "true" },
            new { name = "Count", type = "Integer", defaultValue = "3" },
        }
    };

    [Fact]
    public async Task ABotIsSetUpInThePanelAndReadByItsRunner()
    {
        var clients = await SignInAsync();
        var bot = BotClient((await NewKeyAsync(clients)).Key);

        Assert.Equal(HttpStatusCode.NoContent, (await bot.PutAsJsonAsync("/api/bot/flow/parameters", Parameters, Ct)).StatusCode);
        var id = (await clients.Admin.GetFromJsonAsync<List<Overview>>("/api/admin/bots", Ct))!.Single(b => b.Name == "flow").Id;

        Assert.Equal(HttpStatusCode.NoContent,
            (await clients.Elevated.PutAsJsonAsync($"/api/admin/bots/{id}/personal-parameters", new { names = new[] { "Size" } }, Ct)).StatusCode);
        var import = await clients.Elevated.PostAsJsonAsync($"/api/admin/bots/{id}/strategy/XAUUSD/import",
            new { parameters = new Dictionary<string, object> { ["Hours"] = false, ["Count"] = 5, ["Size"] = 9, ["Unknown"] = 1 } }, Ct);
        var result = (await import.Content.ReadFromJsonAsync<Imported>(Ct))!;
        Assert.Equal(2, result.Count);
        Assert.Equal(["Size", "Unknown"], result.Ignored);

        Assert.Equal(HttpStatusCode.NoContent, (await clients.Elevated.PutAsJsonAsync($"/api/admin/bots/{id}/my/XAUUSD",
            new { enabled = true, accountNumber = 111, values = new Dictionary<string, string> { ["Size"] = "2" } }, Ct)).StatusCode);

        var assignment = Assert.Single((await bot.GetFromJsonAsync<List<Assignment>>("/api/bot/flow/assignments", Ct))!);
        Assert.True(assignment.IsEnabled);
        Assert.Equal(111, assignment.AccountNumber);
        Assert.Equal(new Dictionary<string, string> { ["Size"] = "2", ["Hours"] = "false", ["Count"] = "5" }, assignment.Parameters);

        Assert.Equal(HttpStatusCode.NoContent, (await bot.PutAsJsonAsync("/api/bot/flow/status",
            new { userId = assignment.UserId, symbol = "XAUUSD", state = 1, isLiveAccount = false, balance = 10.5, appliedVersion = assignment.Version }, Ct)).StatusCode);

        // Switching off needs no fresh code, and the runner is told at once.
        Assert.Equal(HttpStatusCode.NoContent, (await clients.Admin.PostAsync($"/api/admin/bots/{id}/my/XAUUSD/off", null, Ct)).StatusCode);
        Assert.False(Assert.Single((await bot.GetFromJsonAsync<List<Assignment>>("/api/bot/flow/assignments", Ct))!).IsEnabled);

        var row = Assert.Single((await clients.Admin.GetFromJsonAsync<List<Overview>>("/api/admin/bots", Ct))!.Single(b => b.Name == "flow").Users);
        Assert.Equal("Running", row.Report!.State);
        Assert.Equal(row.CurrentVersion, row.Report.AppliedVersion);
    }

    [Fact]
    public async Task DemoAndLiveAreSetUpAndStoppedApart()
    {
        var clients = await SignInAsync();
        var bot = BotClient((await NewKeyAsync(clients)).Key);
        await bot.PutAsJsonAsync("/api/bot/two/parameters", Parameters, Ct);
        var id = (await clients.Admin.GetFromJsonAsync<List<Overview>>("/api/admin/bots", Ct))!.Single(b => b.Name == "two").Id;

        foreach (var (query, account) in new[] { ("", 501), ("?live=true", 502) })
            Assert.Equal(HttpStatusCode.NoContent, (await clients.Elevated.PutAsJsonAsync($"/api/admin/bots/{id}/my/BTCUSD{query}",
                new { enabled = true, accountNumber = account, values = new { } }, Ct)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await clients.Admin.PostAsync($"/api/admin/bots/{id}/my/BTCUSD/off?live=true", null, Ct)).StatusCode);

        var assignments = await bot.GetFromJsonAsync<List<Slot>>("/api/bot/two/assignments", Ct);
        Assert.Equal([(false, true, 501L), (true, false, 502L)], assignments!.Select(a => (a.IsLive, a.IsEnabled, a.AccountNumber)));
    }

    private record Slot(bool IsLive, bool IsEnabled, long AccountNumber);

    [Fact]
    public async Task WhatChangesHowABotTradesNeedsAFreshCode()
    {
        var clients = await SignInAsync();

        foreach (var response in new[]
                 {
                     await clients.Admin.PostAsJsonAsync("/api/admin/bots/keys", new { name = "x" }, Ct),
                     await clients.Admin.PutAsJsonAsync("/api/admin/bots/1/strategy/XAUUSD", new { values = new { } }, Ct),
                     await clients.Admin.PostAsJsonAsync("/api/admin/bots/1/strategy/XAUUSD/import", new { parameters = new { } }, Ct),
                     await clients.Admin.PutAsJsonAsync("/api/admin/bots/1/my/XAUUSD", new { enabled = true, values = new { } }, Ct),
                     await clients.Admin.PutAsJsonAsync("/api/admin/bots/1/personal-parameters", new { names = Array.Empty<string>() }, Ct),
                     await clients.Admin.DeleteAsync("/api/admin/bots/keys/1", Ct),
                 })
        {
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal("step_up_required", (await response.Content.ReadFromJsonAsync<JsonElement>(Ct)).GetProperty("code").GetString());
        }
    }

    [Fact]
    public async Task AKeyOpensTheBotEndpointsAndNothingElseUntilItIsRevoked()
    {
        var clients = await SignInAsync();
        var created = await NewKeyAsync(clients);
        var bot = BotClient(created.Key);
        await bot.PutAsJsonAsync("/api/bot/keys-test/parameters", Parameters, Ct);

        Assert.Equal(HttpStatusCode.OK, (await bot.GetAsync("/api/bot/keys-test/assignments", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await bot.GetAsync("/api/admin/bots", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await clients.Admin.GetAsync("/api/bot/keys-test/assignments", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await BotClient("tpb_wrong").GetAsync("/api/bot/keys-test/assignments", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.CreateClient().GetAsync("/api/bot/keys-test/assignments", Ct)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await clients.Elevated.DeleteAsync($"/api/admin/bots/keys/{created.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await bot.GetAsync("/api/bot/keys-test/assignments", Ct)).StatusCode);
    }
}
