using Microsoft.AspNetCore.Mvc;
using WebRazor.Api;

namespace WebRazor.Pages;

/// <summary>The signed-in user's own settings of one bot on one symbol, demo or live: the account, the switch and the personal parameters.</summary>
public class BotSettingsModel(TradePulseApiClient api, SessionTokenStore store) : BotPageModel(store)
{
    [BindProperty(SupportsGet = true)] public int BotId { get; set; }

    [BindProperty(SupportsGet = true)] public string? Symbol { get; set; }

    /// <summary>Whether these are the settings that trade real money.</summary>
    [BindProperty(SupportsGet = true)] public bool Live { get; set; }

    [BindProperty] public bool Enabled { get; set; }

    [BindProperty] public long? AccountNumber { get; set; }

    [BindProperty] public decimal? MinBalance { get; set; }

    [BindProperty] public Dictionary<string, string?> Values { get; set; } = [];

    public BotRow? Bot { get; private set; }

    public IEnumerable<BotParameterRow> Parameters => Bot?.Parameters.Where(p => Bot.PersonalParameters.Contains(p.Name)) ?? [];

    /// <summary>The symbols that have settings already, of the strategy or of this user.</summary>
    public IEnumerable<string> Symbols =>
        Bot is null ? [] : Bot.Strategies.Select(s => s.Symbol).Concat(Bot.Users.Where(u => u.IsMine).Select(u => u.Symbol)).Distinct().Order();

    /// <summary>Whether somebody has set the strategy of this symbol; without it the bot uses the defaults in its own code.</summary>
    public bool HasStrategy => Bot?.Strategies.Any(s => s.Symbol == Symbol) == true;

    public bool HasSettings => Bot?.Users.Any(u => u.IsMine && u.Symbol == Symbol && u.IsLive == Live) == true;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!IsConfirmed())
            return ConfirmFirst(Url.Page("/BotSettings", new { BotId, Symbol, Live })!);

        Done = TempData["Done"] as string;
        Symbol = NormalizeSymbol(Symbol);
        if (await LoadAsync(cancellationToken) is { } end)
            return end;

        if (Bot?.Users.FirstOrDefault(u => u.IsMine && u.Symbol == Symbol && u.IsLive == Live) is { } row)
        {
            (Enabled, AccountNumber, MinBalance) = (row.IsEnabled, row.AccountNumber, row.MinBalance);
            Values = row.Values.ToDictionary(v => v.Key, v => (string?)v.Value);
        }
        else
        {
            // A new symbol starts with the account the user already trades with, of the same kind only.
            AccountNumber = Bot?.Users.FirstOrDefault(u => u.IsMine && u.IsLive == Live)?.AccountNumber;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Symbol = NormalizeSymbol(Symbol);
        if (Symbol.Length > 0 && ModelState.IsValid)
        {
            var result = await api.SaveMyBotSettingsAsync(BotId, Symbol, Live, Enabled, AccountNumber, Filled(Values), MinBalance, cancellationToken);
            if (result.SessionRejected)
                return await EndSessionAsync();
            if (result.StepUpRequired)
                return ConfirmFirst(Url.Page("/BotSettings", new { BotId, Symbol, Live })!);

            if (result.Success)
            {
                TempData["Done"] = $"Saved the {(Live ? "LIVE" : "demo")} settings of {Symbol}. A running bot takes the change when it has no open position.";
                return RedirectToPage(new { BotId, Symbol, Live });
            }

            Errors = result.Errors;
        }
        else
        {
            Errors = ["Choose a symbol and check the account number."];
        }

        return await LoadAsync(cancellationToken) ?? Page();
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
        }
        catch (HttpRequestException)
        {
            Errors = [.. Errors, "The API is not reachable right now."];
        }

        return null;
    }
}
