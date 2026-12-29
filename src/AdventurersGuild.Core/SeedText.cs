using System.Globalization;
using System.Text;

namespace AdventurersGuild.Core;

/// <summary>
/// Turns what the player types in the New Game seed box into the seed number (docs/features/new-game.md).
/// Blank means "use the seed shown" (<c>null</c>). Digits only parse as that number (when it fits an int);
/// any other text is hashed to a non-negative number, so words work as seeds. The same text always gives the same number.
/// The hash (FNV-1a, 32 bit, over the UTF-8 bytes of the trimmed text) is chosen, owner may change.
/// </summary>
public static class SeedText
{
    /// <summary>The seed for the typed text, or null when the text is blank.</summary>
    public static int? ToSeed(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        string t = text.Trim();
        if (IsAsciiDigits(t) && int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out int n)) return n;
        return Hash(t);
    }

    /// <summary>FNV-1a over the UTF-8 bytes, masked to a non-negative int.</summary>
    public static int Hash(string text)
    {
        uint h = 2166136261;
        foreach (byte b in Encoding.UTF8.GetBytes(text))
        {
            h ^= b;
            h *= 16777619;
        }
        return (int)(h & 0x7FFFFFFF);
    }

    static bool IsAsciiDigits(string t)
    {
        foreach (char c in t)
            if (c < '0' || c > '9') return false;
        return t.Length > 0;
    }
}
