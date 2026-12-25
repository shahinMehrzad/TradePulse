using Domain.Entities;
using Domain.Services;

namespace Domain.UnitTests;

public class BotSettingRulesTests
{
    private static TradingBot Bot(params string[] personal) => new()
    {
        Name = "bot",
        Parameters =
        [
            new("Size", "Double", "1", MinValue: 0.5, MaxValue: 5),
            new("Count", "Integer", "3", MinValue: 1),
            new("Active", "Boolean", "true"),
            new("Frame", "TimeFrame", "m15"),
        ],
        PersonalParameters = personal,
    };

    [Theory]
    [InlineData("Size", "0.5", true)]
    [InlineData("Size", "5", true)]
    [InlineData("Size", "5.1", false)]
    [InlineData("Size", "0.4", false)]
    [InlineData("Size", "1,5", false)]
    [InlineData("Size", "NaN", false)]
    [InlineData("Count", "7", true)]
    [InlineData("Count", "1.5", false)]
    [InlineData("Count", "0", false)]
    [InlineData("Active", "False", true)]
    [InlineData("Active", "yes", false)]
    [InlineData("Frame", "anything", true)]
    public void AValueIsCheckedByTheTypeAndRangeOfItsParameter(string name, string value, bool accepted)
        => Assert.Equal(accepted, BotSettingRules.FindProblem(Bot().Parameters.Single(p => p.Name == name), value) is null);

    [Theory]
    [InlineData("1", true)]
    [InlineData("2", false)]
    [InlineData("Limit", false)]
    public void AParameterWithChoicesTakesOnlyThose(string value, bool accepted)
        => Assert.Equal(accepted, BotSettingRules.FindProblem(new BotParameter("Mode", "Enum", Choices: [new("0", "Market"), new("1", "Limit")]), value) is null);

    [Fact]
    public void ATextValueHasALongestLength()
        => Assert.NotNull(BotSettingRules.FindProblem(new BotParameter("Note", "String"), new string('x', BotSettingRules.MaxValueLength + 1)));

    [Fact]
    public void EachLevelTakesOnlyItsOwnParametersAndOnlyKnownOnes()
    {
        var bot = Bot("Size");

        Assert.Null(BotSettingRules.FindProblem(bot, new Dictionary<string, string> { ["Size"] = "2" }, personal: true));
        Assert.Null(BotSettingRules.FindProblem(bot, new Dictionary<string, string> { ["Count"] = "2" }, personal: false));
        Assert.NotNull(BotSettingRules.FindProblem(bot, new Dictionary<string, string> { ["Count"] = "2" }, personal: true));
        Assert.NotNull(BotSettingRules.FindProblem(bot, new Dictionary<string, string> { ["Size"] = "2" }, personal: false));
        Assert.NotNull(BotSettingRules.FindProblem(bot, new Dictionary<string, string> { ["Gone"] = "2" }, personal: false));
    }

    [Fact]
    public void TheBotGetsTheStrategyValuesAndTheUsersOwnAndNothingElse()
    {
        var merged = BotSettingRules.Merge(
            Bot("Size"),
            new Dictionary<string, string> { ["Count"] = "4", ["Size"] = "5", ["Removed"] = "1" },
            new Dictionary<string, string> { ["Size"] = "2", ["Count"] = "9" });

        Assert.Equal(new Dictionary<string, string> { ["Size"] = "2", ["Count"] = "4" }, merged);
    }

    [Theory]
    [InlineData("XAUUSD", true)]
    [InlineData("US500", true)]
    [InlineData("xauusd", false)]
    [InlineData("XAU/USD", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void ASymbolIsCapitalLettersAndDigits(string? symbol, bool accepted) => Assert.Equal(accepted, BotSettingRules.IsValidSymbol(symbol));
}
