namespace Domain.Entities;

/// <summary>A key a program uses to read its settings. Only the hash is stored; the key itself is shown once, when it is made.</summary>
public class BotApiKey
{
    public const int MaxNameLength = 64;

    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>SHA-256 of the key, lower case hex.</summary>
    public string KeyHash { get; set; } = string.Empty;

    /// <summary>UTC.</summary>
    public DateTime CreateDate { get; set; }

    /// <summary>UTC; <c>null</c> while the key works.</summary>
    public DateTime? RevokedAt { get; set; }
}
