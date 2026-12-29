using System.Net.Http.Json;
using System.Text.Json;

namespace WebRazor.Api;

/// <summary>The calls of the trading bot pages.</summary>
public sealed partial class TradePulseApiClient
{
    private const string BotsRoot = "api/admin/bots";
    private const string NotFoundBot = "That bot, setting or key does not exist (anymore). Reload the page.";

    /// <returns>The bots, or null when the session is no longer accepted by the API.</returns>
    public async Task<IReadOnlyList<BotRow>?> GetBotsAsync(CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(BotsRoot, cancellationToken);
        if (IsRejected(response))
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<BotRow>>(cancellationToken) ?? [];
    }

    public async Task<IReadOnlyList<BotKeyRow>?> GetBotKeysAsync(CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync($"{BotsRoot}/keys", cancellationToken);
        if (IsRejected(response))
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<BotKeyRow>>(cancellationToken) ?? [];
    }

    public async Task<ApiResult> SetBotPersonalParametersAsync(int id, IReadOnlyList<string> names, CancellationToken cancellationToken)
    {
        using var response = await http.PutAsJsonAsync($"{BotsRoot}/{id}/personal-parameters", new { names }, cancellationToken);
        return await ToResultAsync(response, NotFoundBot, cancellationToken);
    }

    public async Task<ApiResult> SaveBotStrategyAsync(int id, string symbol, IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken)
    {
        using var response = await http.PutAsJsonAsync($"{BotsRoot}/{id}/strategy/{Uri.EscapeDataString(symbol)}", new { values }, cancellationToken);
        return await ToResultAsync(response, NotFoundBot, cancellationToken);
    }

    public async Task<(ApiResult Result, BotImportResult? Imported)> ImportBotStrategyAsync(
        int id, string symbol, JsonElement parameters, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync($"{BotsRoot}/{id}/strategy/{Uri.EscapeDataString(symbol)}/import", new { parameters }, cancellationToken);
        var result = await ToResultAsync(response, NotFoundBot, cancellationToken);
        return (result, result.Success ? await response.Content.ReadFromJsonAsync<BotImportResult>(cancellationToken) : null);
    }

    public async Task<ApiResult> SaveMyBotSettingsAsync(
        int id, string symbol, bool live, bool enabled, long? accountNumber, IReadOnlyDictionary<string, string> values, decimal? minBalance,
        CancellationToken cancellationToken)
    {
        using var response = await http.PutAsJsonAsync(
            $"{BotsRoot}/{id}/my/{Uri.EscapeDataString(symbol)}?live={Flag(live)}", new { enabled, accountNumber, values, minBalance }, cancellationToken);
        return await ToResultAsync(response, NotFoundBot, cancellationToken);
    }

    public async Task<ApiResult> SwitchOffMyBotAsync(int id, string symbol, bool live, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsync($"{BotsRoot}/{id}/my/{Uri.EscapeDataString(symbol)}/off?live={Flag(live)}", content: null, cancellationToken);
        return await ToResultAsync(response, NotFoundBot, cancellationToken);
    }

    private static string Flag(bool value) => value ? "true" : "false";

    public async Task<(ApiResult Result, NewBotKey? Key)> CreateBotKeyAsync(string name, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync($"{BotsRoot}/keys", new { name }, cancellationToken);
        var result = await ToResultAsync(response, NotFoundBot, cancellationToken);
        return (result, result.Success ? await response.Content.ReadFromJsonAsync<NewBotKey>(cancellationToken) : null);
    }

    public async Task<ApiResult> RevokeBotKeyAsync(int id, CancellationToken cancellationToken)
    {
        using var response = await http.DeleteAsync($"{BotsRoot}/keys/{id}", cancellationToken);
        return await ToResultAsync(response, NotFoundBot, cancellationToken);
    }
}
