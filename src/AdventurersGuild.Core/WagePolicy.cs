using System;
using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>
/// A character's monthly wage (owner 2026-12-30: "Characters cost 20 gold/month plus 5 / month per level past 1."):
/// <c>BaseWage + PerLevel x (level - 1)</c>, 20 at level 1, 25 at level 2, 35 at level 4, with no cap (level has no maximum).
/// DATA, not code: <c>Data/wages.json</c> (embedded). The wage is computed from the current level whenever it is asked for and is
/// never stored, so a level-up raises it from the next month end. Whole numbers only, so there is no rounding.
/// </summary>
public sealed record WagePolicy(int BaseWage, int PerLevel)
{
    public const string ResourceName = "AdventurersGuild.Core.wages.json";

    /// <summary>Wage of a level 1 character (the base wage).</summary>
    public int Level1 => For(1);

    /// <summary>The monthly wage at <paramref name="level"/> (1 or more).</summary>
    public int For(int level)
    {
        if (level < 1) throw new ArgumentOutOfRangeException(nameof(level), "Levels start at 1.");
        return checked(BaseWage + PerLevel * (level - 1));
    }

    static readonly Lazy<WagePolicy> _default = new(() =>
    {
        using var stream = typeof(WagePolicy).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing.");
        using var reader = new System.IO.StreamReader(stream);
        return FromJson(reader.ReadToEnd());
    });

    /// <summary>The shipped policy from <c>wages.json</c>.</summary>
    public static WagePolicy Default => _default.Value;

    /// <summary>Reads <c>{"baseWage": 20, "perLevel": 5}</c>; both must be whole numbers, 0 or more.</summary>
    public static WagePolicy FromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        int Read(string key)
        {
            if (!root.TryGetProperty(key, out var e) || e.ValueKind != JsonValueKind.Number || !e.TryGetInt32(out var v))
                throw new FormatException($"'{key}' must be a whole number.");
            if (v < 0) throw new FormatException($"'{key}' must not be negative.");
            return v;
        }
        return new WagePolicy(Read("baseWage"), Read("perLevel"));
    }
}
