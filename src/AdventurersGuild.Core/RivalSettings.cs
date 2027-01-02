using System;
using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>How New Game assigns rival goals: every rival Domination (the default, owner 2026-12-30), or the earlier uniform random draw.</summary>
public enum RivalGoalAssignment { AllDomination, Random }

/// <summary>
/// Data settings of the rivals (docs/features/rival-ai.md): <c>rivalGoalAssignment</c> (owner: "Actually default rival guilds to Domination"),
/// <c>rivalsHire</c> (chosen, owner may change or switch off: the flag turns rival hiring off), and the MOCK hiring limits
/// <c>rivalStartingGold</c> (MOCK; absent = the New Game starting gold, the same as the player), <c>lowerInfamyAt</c> (MOCK 3, chosen: a rival runs Bribe Officials or Launder the Evidence once its infamy is at least this and it has the gold), <c>maxHiresPerMonth</c>, <c>maxRoster</c> and <c>hireReserveMonths</c> (months of wages a rival must still have in gold after a hire; at least 1, the owner-agnostic floor "wages for next month"). <c>Data/rival_settings.json</c> (embedded). No setting changes the player.
/// </summary>
public sealed record RivalSettings(RivalGoalAssignment Assignment, bool RivalsHire, int MaxHiresPerMonth, int MaxRoster, int HireReserveMonths = 1, int? StartingGold = null, int LowerInfamyAt = 3)
{
    public const string ResourceName = "AdventurersGuild.Core.rival_settings.json";

    static readonly Lazy<RivalSettings> _default = new(() =>
    {
        using var stream = typeof(RivalSettings).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing.");
        using var reader = new System.IO.StreamReader(stream);
        return FromJson(reader.ReadToEnd());
    });

    /// <summary>The shipped settings (AllDomination, rivals hire).</summary>
    public static RivalSettings Default => _default.Value;

    public static RivalSettings FromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var e = doc.RootElement;
        var assignment = RivalGoalAssignment.AllDomination;
        if (e.TryGetProperty("rivalGoalAssignment", out var a) && !Enum.TryParse(a.GetString(), out assignment))
            throw new FormatException($"Unknown rivalGoalAssignment '{a.GetString()}'.");
        bool hire = !e.TryGetProperty("rivalsHire", out var h) || h.GetBoolean();
        int perMonth = e.TryGetProperty("maxHiresPerMonth", out var p) ? p.GetInt32() : 2;
        int roster = e.TryGetProperty("maxRoster", out var r) ? r.GetInt32() : 8;
        if (perMonth < 1) throw new FormatException("maxHiresPerMonth must be at least 1.");
        if (roster < 1) throw new FormatException("maxRoster must be at least 1.");
        int reserve = e.TryGetProperty("hireReserveMonths", out var rv) ? rv.GetInt32() : 1;
        if (reserve < 1) throw new FormatException("hireReserveMonths must be at least 1.");
        int? startGold = e.TryGetProperty("rivalStartingGold", out var sg) ? sg.GetInt32() : null;
        if (startGold < 0) throw new FormatException("rivalStartingGold must not be negative.");
        int lowerAt = e.TryGetProperty("lowerInfamyAt", out var la) ? la.GetInt32() : 3;
        if (lowerAt < 1) throw new FormatException("lowerInfamyAt must be at least 1.");
        return new RivalSettings(assignment, hire, perMonth, roster, reserve, startGold, lowerAt);
    }
}
