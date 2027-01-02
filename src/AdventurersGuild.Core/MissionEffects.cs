using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>
/// One success effect of a mission (card "Unique district missions and Bribe Officials"). The vocabulary is data: <c>kind</c> with its numbers.
/// Gold and control stay the mission's own <c>rewardGold</c> and <c>controlGain</c> fields (they were built earlier, once, in the runner's
/// success path); the effects list carries the rest. All amounts are MOCK.
/// </summary>
/// <param name="Kind">One of <see cref="MissionEffectKinds"/>.</param>
/// <param name="Amount">intel levels, infamy points (negative lowers) or XP points, by kind; 0 for freePrisoner.</param>
/// <param name="Count">intelNeighbours only: how many neighbouring districts get the intel; 0 for the other kinds.</param>
public sealed record MissionEffect(string Kind, int Amount = 0, int Count = 0);

/// <summary>The effect kinds a mission's <c>effects</c> list may hold.</summary>
public static class MissionEffectKinds
{
    /// <summary>+Amount intel for the acting guild in the mission's own district.</summary>
    public const string IntelHere = "intelHere";
    /// <summary>+Amount intel in Count neighbouring districts (chosen at random among the neighbours still below the intel maximum).</summary>
    public const string IntelNeighbours = "intelNeighbours";
    /// <summary>+Amount intel in one district chosen when the mission starts (the player picks it in the dialog; the rival planner picks at random).</summary>
    public const string IntelChosen = "intelChosen";
    /// <summary>Frees one imprisoned character of the acting guild at once.</summary>
    public const string FreePrisoner = "freePrisoner";
    /// <summary>Changes the acting guild's infamy by Amount (negative lowers it; it stays within 0 and the maximum).</summary>
    public const string InfamyDelta = "infamyDelta";
    /// <summary>Adds Amount points to the mission's experience points (shared among the participants as usual).</summary>
    public const string BonusXp = "bonusXp";

    public static readonly IReadOnlyList<string> All = new[] { IntelHere, IntelNeighbours, IntelChosen, FreePrisoner, InfamyDelta, BonusXp };
}

/// <summary>A piece of intel a mission gave: the district and the levels actually added (after the cap at the intel maximum).</summary>
public sealed record IntelGrant(string DistrictId, int Amount);

/// <summary>The text of a mission's effects and the small rules around them.</summary>
public static class MissionEffectRules
{
    /// <summary>Requirement text of Jailbreak when the guild has no imprisoned character.</summary>
    public const string NobodyToFree = "Nobody to free";

    /// <summary>Start refusal text when a mission needs a district chosen and none was given.</summary>
    public const string ChooseADistrict = "Choose a district";

    /// <summary>Total XP points the mission's effects add (bonusXp).</summary>
    public static int BonusXp(MissionDef m) => m.Effects.Where(e => e.Kind == MissionEffectKinds.BonusXp).Sum(e => e.Amount);

    /// <summary>The effect of a kind, or null.</summary>
    public static MissionEffect? Find(MissionDef m, string kind) => m.Effects.FirstOrDefault(e => e.Kind == kind);

    /// <summary>True when the mission gives intel in a district the player (or planner) must choose at Start.</summary>
    public static bool NeedsChosenDistrict(MissionDef m) => Find(m, MissionEffectKinds.IntelChosen) != null;

    /// <summary>True when the mission frees a prisoner, so it is locked while nobody is imprisoned.</summary>
    public static bool NeedsPrisoner(MissionDef m) => Find(m, MissionEffectKinds.FreePrisoner) != null;

    /// <summary>The imprisoned character a success frees: the one with the most days left (ties: roster order), or null.</summary>
    public static GuildMember? PrisonerToFree(GuildState guild) =>
        guild.Roster.Where(c => c.Agent.Status.Kind == StatusKind.Imprisoned)
            .OrderByDescending(c => c.Agent.Status.Until?.DaysSinceStart ?? 0).FirstOrDefault();

    /// <summary>True when some character of the guild is imprisoned.</summary>
    public static bool HasPrisoner(GuildState guild) => guild.Roster.Any(c => c.Agent.Status.Kind == StatusKind.Imprisoned);

    static string Signed(int v) => v > 0 ? $"+{v}" : v.ToString();

    /// <summary>One effect as a short phrase: "infamy -1", "intel +1 here", "intel +1 in 2 neighbouring districts", "intel +2 in a district you choose".</summary>
    public static string Phrase(MissionEffect e) => e.Kind switch
    {
        MissionEffectKinds.IntelHere => $"intel {Signed(e.Amount)} here",
        MissionEffectKinds.IntelNeighbours => $"intel {Signed(e.Amount)} in {e.Count} neighbouring district{(e.Count == 1 ? "" : "s")}",
        MissionEffectKinds.IntelChosen => $"intel {Signed(e.Amount)} in a district you choose",
        MissionEffectKinds.FreePrisoner => "frees one imprisoned character",
        MissionEffectKinds.InfamyDelta => $"infamy {Signed(e.Amount)}",
        MissionEffectKinds.BonusXp => $"{Signed(e.Amount)} bonus XP points",
        _ => e.Kind,
    };

    /// <summary>
    /// The line the mission dialog shows: "On success: gold 150, intel +1 here". Only for a mission that has an effects entry or is listed by district id
    /// (the district missions); the older missions by district type show no such line, and neither does a mission with nothing to say.
    /// Gold and control come first, from the mission's own fields.
    /// </summary>
    public static string? DialogLine(MissionDef m)
    {
        if (m.Effects.Count == 0 && m.DistrictIds.Count == 0) return null;
        var parts = new List<string>();
        if (m.RewardGold > 0) parts.Add($"gold {m.RewardGold}");
        if (m.ControlGain > 0) parts.Add($"control +{m.ControlGain}");
        parts.AddRange(m.Effects.Select(Phrase));
        return parts.Count == 0 ? null : "On success: " + string.Join(", ", parts);
    }

    /// <summary>Validates one effect's numbers for the loader; throws <see cref="FormatException"/> naming the mission.</summary>
    internal static void Validate(string missionId, MissionEffect e)
    {
        if (!MissionEffectKinds.All.Contains(e.Kind)) throw new FormatException($"Mission '{missionId}' has unknown effect '{e.Kind}'.");
        bool ok = e.Kind switch
        {
            MissionEffectKinds.IntelHere or MissionEffectKinds.IntelChosen or MissionEffectKinds.BonusXp => e.Amount >= 1,
            MissionEffectKinds.IntelNeighbours => e.Amount >= 1 && e.Count >= 1,
            MissionEffectKinds.InfamyDelta => e.Amount != 0,
            _ => true,
        };
        if (!ok) throw new FormatException($"Mission '{missionId}' effect '{e.Kind}' has an invalid amount or count.");
    }
}
