using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using WebRazor.Api;

namespace WebRazor.Pages;

/// <summary>The strategy settings of one bot on one symbol, shared by every user, and which parameters each user sets for themselves.</summary>
public class BotStrategyModel(TradePulseApiClient api, SessionTokenStore store) : BotPageModel(store)
{
    private const long MaxFileBytes = 64 * 1024;

    [BindProperty(SupportsGet = true)] public int BotId { get; set; }

    [BindProperty(SupportsGet = true)] public string? Symbol { get; set; }

    [BindProperty] public Dictionary<string, string?> Values { get; set; } = [];

    [BindProperty] public List<string> Personal { get; set; } = [];

    public BotRow? Bot { get; private set; }

    public IEnumerable<string> Symbols => Bot?.Strategies.Select(s => s.Symbol) ?? [];

    /// <summary>The parameters of the strategy, grouped as the bot groups them.</summary>
    public IEnumerable<IGrouping<string, BotParameterRow>> Groups =>
        Bot?.Parameters.Where(p => !Bot.PersonalParameters.Contains(p.Name)).GroupBy(p => p.Group ?? "Other") ?? [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!IsConfirmed())
            return Confirm();

        Done = TempData["Done"] as string;
        Symbol = NormalizeSymbol(Symbol);
        if (await LoadAsync(cancellationToken) is { } end)
            return end;

        Values = Bot?.Strategies.FirstOrDefault(s => s.Symbol == Symbol)?.Values.ToDictionary(v => v.Key, v => (string?)v.Value) ?? [];
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        Symbol = NormalizeSymbol(Symbol);
        return await FinishAsync(
            await api.SaveBotStrategyAsync(BotId, Symbol, Filled(Values), cancellationToken), "The strategy settings are saved.", cancellationToken);
    }

    public async Task<IActionResult> OnPostPersonalAsync(CancellationToken cancellationToken)
    {
        Symbol = NormalizeSymbol(Symbol);
        return await FinishAsync(await api.SetBotPersonalParametersAsync(BotId, Personal, cancellationToken), "The personal parameters are saved.", cancellationToken);
    }

    public async Task<IActionResult> OnPostImportAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        Symbol = NormalizeSymbol(Symbol);
        JsonElement parameters;
        try
        {
            if (file is null || file.Length is 0 or > MaxFileBytes)
                throw new JsonException();

            // Through a reader, which drops the byte order mark these files start with.
            using var reader = new StreamReader(file.OpenReadStream());
            using var document = JsonDocument.Parse(await reader.ReadToEndAsync(cancellationToken));
            parameters = document.RootElement.GetProperty("Parameters").Clone();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            Errors = [$"Choose a settings file (.cbotset) of at most {MaxFileBytes / 1024} KB."];
            return await LoadAsync(cancellationToken) ?? Page();
        }

        var (result, imported) = await api.ImportBotStrategyAsync(BotId, Symbol, parameters, cancellationToken);
        var done = imported is null ? "" : $"Taken from the file: {imported.Imported} values."
            + (imported.Ignored.Count > 0 ? $" Left out (unknown to the bot, or personal): {string.Join(", ", imported.Ignored)}." : "");
        return await FinishAsync(result, done, cancellationToken);
    }

    private IActionResult Confirm() => ConfirmFirst(Url.Page("/BotStrategy", new { BotId, Symbol })!);

    private async Task<IActionResult> FinishAsync(ApiResult result, string done, CancellationToken cancellationToken)
    {
        if (result.SessionRejected)
            return await EndSessionAsync();
        if (result.StepUpRequired)
            return Confirm();

        if (!result.Success)
        {
            // What was typed stays in the form.
            Errors = result.Errors;
            return await LoadAsync(cancellationToken) ?? Page();
        }

        TempData["Done"] = done;
        return RedirectToPage(new { BotId, Symbol });
    }

    private async Task<IActionResult?> LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var bots = await api.GetBotsAsync(cancellationToken);
            if (bots is null)
                return await EndSessionAsync();

            Bot = bots.FirstOrDefault(b => b.Id == BotId);
            if (Bot is null)
                return RedirectToPage("/Bots");

            if (Personal.Count == 0)
                Personal = [.. Bot.PersonalParameters];
        }
        catch (HttpRequestException)
        {
            Errors = [.. Errors, "The API is not reachable right now."];
        }

        return null;
    }
}
