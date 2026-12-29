using System.Net;
using Microsoft.Extensions.DependencyInjection;
using WebRazor.Api;

namespace WebRazor.IntegrationTests;

/// <summary>The three pages of the trading bots, rendered by the real panel from what the API says.</summary>
public class BotPageTests(PanelFactory panel) : IClassFixture<PanelFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private StubApi Api { get; } = panel.Api.Also(a => a.Reset());

    private void Bots()
    {
        Api.Answer("/api/admin/bots", new[]
        {
            new
            {
                id = 7, name = "flow",
                parameters = new object[]
                {
                    new { name = "Size", type = "Double", defaultValue = "1", title = "Size of a trade", group = "Risk" },
                    new { name = "Hours", type = "Boolean", defaultValue = "True", title = "Only some hours", group = "Time", description = "Trade only inside the sessions." },
                },
                personalParameters = new[] { "Size" },
                strategies = new[] { new { symbol = "XAUUSD", values = new Dictionary<string, string> { ["Hours"] = "false" }, updatedAt = DateTime.UtcNow } },
                users = new object[]
                {
                    new { userId = Guid.NewGuid(), userName = "tester", symbol = "XAUUSD", isEnabled = true, accountNumber = 111, values = new Dictionary<string, string> { ["Size"] = "2" }, currentVersion = "b", report = new { state = "Running", appliedVersion = "a", isLiveAccount = false, balance = 444.48m, reportedAt = DateTime.UtcNow }, isMine = true },
                    new { userId = Guid.NewGuid(), userName = "colleague", symbol = "XAUUSD", isEnabled = false, accountNumber = 222, values = new Dictionary<string, string>(), currentVersion = "c", report = (object?)null, isMine = false },
                },
            },
        });
        Api.Answer("/api/admin/bots/keys", new[] { new { id = 1, name = "server", createDate = DateTime.UtcNow, revokedAt = (DateTime?)null } });
    }

    private void Confirm()
    {
        var store = panel.Services.GetRequiredService<SessionTokenStore>();
        store.Create(TestAuth.SessionId, new TokenSet("access", "refresh", DateTime.UtcNow.AddMinutes(5)));
        store.SetElevation(TestAuth.SessionId, "elevation", DateTime.UtcNow.AddMinutes(10));
    }

    private async Task<string> GetAsync(string address)
    {
        var response = await panel.SignedInClient().GetAsync(address, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync(Ct);
    }

    [Fact]
    public async Task TheBotsPageShowsBothUsersAndOffersOnlyOnesOwnSwitch()
    {
        Bots();

        var html = await GetAsync("/Bots");
        var text = Html.Text(html);

        Assert.Contains("colleague", text);
        Assert.Contains("Running", text);
        Assert.Contains("A change is waiting to be applied", text);
        Assert.Contains("444.48", text);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, ">Stop demo XAUUSD<"));
        Assert.DoesNotContain("Stop LIVE", html);
    }

    [Fact]
    public async Task MySettingsShowOnlyThePersonalParameters()
    {
        Bots();
        Confirm();

        var html = await GetAsync("/BotSettings?botId=7&symbol=xauusd");

        Assert.Contains("name=\"Values[Size]\" value=\"2\"", html);
        Assert.DoesNotContain("Values[Hours]", html);
        Assert.Contains("value=\"111\"", html);
    }

    [Fact]
    public async Task TheLiveSettingsSayThatTheyAreLiveAndTakeNothingFromTheDemoOnes()
    {
        Bots();
        Confirm();

        var html = await GetAsync("/BotSettings?botId=7&symbol=XAUUSD&live=true");
        var text = Html.Text(html);

        Assert.Contains("XAUUSD: LIVE account, real money", text);
        Assert.Contains("with REAL money", text);
        Assert.Contains("data-confirm=\"Save the LIVE settings of XAUUSD?", html);
        Assert.DoesNotContain("value=\"111\"", html);
        Assert.DoesNotContain("name=\"Values[Size]\" value=\"2\"", html);

        var demo = await GetAsync("/BotSettings?botId=7&symbol=XAUUSD");
        Assert.DoesNotContain("Save the LIVE settings", demo);
        Assert.Contains("XAUUSD: demo account", Html.Text(demo));
    }

    [Fact]
    public async Task TheStrategyPageShowsOnlyTheSharedParameters()
    {
        Bots();
        Confirm();

        var html = await GetAsync("/BotStrategy?botId=7&symbol=XAUUSD");

        Assert.Contains("name=\"Values[Hours]\"", html);
        Assert.DoesNotContain("Values[Size]", html);
        Assert.Matches("value=\"false\" selected", html);
        Assert.Contains("name=\"Personal\" value=\"Size\" checked", html);
        Assert.Contains("Trade only inside the sessions.", html);
    }
}
