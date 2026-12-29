using Microsoft.AspNetCore.Mvc;
using WebRazor.Api;

namespace WebRazor.Pages;

/// <summary>The trading bots: who runs what, how it is doing, and the keys the bots sign in with.</summary>
public class BotsModel(TradePulseApiClient api, SessionTokenStore store, TimeProvider time) : BotPageModel(store)
{
    /// <summary>A bot that has not reported for this long is shown as silent, whatever it said last.</summary>
    private static readonly TimeSpan Silence = TimeSpan.FromMinutes(2);

    public IReadOnlyList<BotRow> Bots { get; private set; } = [];

    public IReadOnlyList<BotKeyRow> Keys { get; private set; } = [];

    /// <summary>A key that was just made; it is shown on this answer only.</summary>
    public string? NewKey { get; private set; }

    public (string Text, string Color) StateOf(BotUserRow row) => row.Report switch
    {
        null => ("Never reported", "secondary"),
        { } r when time.GetUtcNow().UtcDateTime - DateTime.SpecifyKind(r.ReportedAt, DateTimeKind.Utc) > Silence => ("No news", "orange"),
        { State: "Running" } => ("Running", "green"),
        { State: "Failed" } => ("Failed", "red"),
        _ => ("Stopped", "secondary"),
    };

    public static bool IsWaiting(BotUserRow row) => row.IsEnabled && row.Report?.AppliedVersion is { } applied && applied != row.CurrentVersion;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        Done = TempData["Done"] as string;
        return await LoadAsync(cancellationToken) ?? Page();
    }

    public async Task<IActionResult> OnPostSwitchOffAsync(int botId, string symbol, bool live, CancellationToken cancellationToken)
        => await FinishAsync(await api.SwitchOffMyBotAsync(botId, symbol, live, cancellationToken),
            $"Your {(live ? "LIVE" : "demo")} bot on {symbol} is switched off.", cancellationToken);

    public async Task<IActionResult> OnPostCreateKeyAsync(string? name, CancellationToken cancellationToken)
    {
        var (result, key) = await api.CreateBotKeyAsync(name ?? string.Empty, cancellationToken);
        if (result.SessionRejected)
            return await EndSessionAsync();
        if (result.StepUpRequired)
            return ConfirmFirst("/Bots");

        NewKey = key?.Key;
        Errors = result.Errors;
        return await LoadAsync(cancellationToken) ?? Page();
    }

    public async Task<IActionResult> OnPostRevokeKeyAsync(int id, CancellationToken cancellationToken)
        => await FinishAsync(await api.RevokeBotKeyAsync(id, cancellationToken), "The key was revoked.", cancellationToken);

    private async Task<IActionResult> FinishAsync(ApiResult result, string done, CancellationToken cancellationToken)
    {
        if (result.SessionRejected)
            return await EndSessionAsync();
        if (result.StepUpRequired)
            return ConfirmFirst("/Bots");

        if (!result.Success)
        {
            Errors = result.Errors;
            return await LoadAsync(cancellationToken) ?? Page();
        }

        TempData["Done"] = done;
        return RedirectToPage();
    }

    private async Task<IActionResult?> LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var bots = await api.GetBotsAsync(cancellationToken);
            var keys = bots is null ? null : await api.GetBotKeysAsync(cancellationToken);
            if (bots is null || keys is null)
                return await EndSessionAsync();

            (Bots, Keys) = (bots, keys);
        }
        catch (HttpRequestException)
        {
            Errors = [.. Errors, "The API is not reachable right now."];
        }

        return null;
    }
}
