using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Domain.Services;

/// <summary>The keys bots sign in with. A key is 256 random bits, so a plain SHA-256 is enough to store it: there is nothing to guess.</summary>
public static class BotApiKeys
{
    public const string Prefix = "tpb_";

    public static string NewKey() => Prefix + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string key) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
}
