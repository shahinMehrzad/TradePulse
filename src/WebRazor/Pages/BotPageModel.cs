using WebRazor.Api;

namespace WebRazor.Pages;

/// <summary>What the pages of the trading bots share.</summary>
public abstract class BotPageModel(SessionTokenStore store) : AdminPageModel(store)
{
    public IReadOnlyList<string> Errors { get; protected set; } = [];

    public string? Done { get; protected set; }

    /// <summary>A name or value as the address bar and the API take it; symbols are capital letters and digits.</summary>
    protected static string NormalizeSymbol(string? symbol) => (symbol ?? string.Empty).Trim().ToUpperInvariant();

    /// <summary>The fields that were filled in. An empty field means "not set": the bot keeps its own default.</summary>
    protected static Dictionary<string, string> Filled(Dictionary<string, string?> values) =>
        values.Where(v => !string.IsNullOrWhiteSpace(v.Value)).ToDictionary(v => v.Key, v => v.Value!.Trim(), StringComparer.Ordinal);
}
