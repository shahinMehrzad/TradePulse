namespace WebRazor.Api;

public record BotRow(
    int Id, string Name, IReadOnlyList<BotParameterRow> Parameters, IReadOnlyList<string> PersonalParameters,
    IReadOnlyList<BotStrategyRow> Strategies, IReadOnlyList<BotUserRow> Users);

public record BotParameterRow(string Name, string Type, string? DefaultValue, string? Title, string? Group, double? MinValue, double? MaxValue, string? Description = null, IReadOnlyList<BotChoiceRow>? Choices = null);

public record BotChoiceRow(string Value, string Label);

public record BotStrategyRow(string Symbol, Dictionary<string, string> Values, DateTime UpdatedAt);

public record BotUserRow(
    Guid UserId, string UserName, string Symbol, bool IsLive, bool IsEnabled, long? AccountNumber, Dictionary<string, string> Values,
    string CurrentVersion, BotReportRow? Report, bool IsMine, decimal? MinBalance = null);

public record BotReportRow(string State, string? Detail, bool? IsLiveAccount, decimal? Balance, string? AppliedVersion, DateTime ReportedAt);

public record BotKeyRow(int Id, string Name, DateTime CreateDate, DateTime? RevokedAt);

public record NewBotKey(int Id, string Key);

public record BotImportResult(int Imported, IReadOnlyList<string> Ignored);
