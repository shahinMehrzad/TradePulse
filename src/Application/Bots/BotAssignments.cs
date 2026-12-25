using System.Globalization;
using System.Text;
using Domain.Services;

namespace Application.Bots;

internal static class BotAssignments
{
    /// <summary>The same text for the same account and parameters, whatever order they were saved in.</summary>
    public static string Version(long? account, IReadOnlyDictionary<string, string> parameters)
    {
        var text = new StringBuilder(account?.ToString(CultureInfo.InvariantCulture));
        foreach (var (name, value) in parameters.OrderBy(p => p.Key, StringComparer.Ordinal))
            text.Append('\n').Append(name).Append('=').Append(value);

        return BotApiKeys.Hash(text.ToString())[..16];
    }
}
