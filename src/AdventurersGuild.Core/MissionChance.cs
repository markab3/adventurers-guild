using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>One required skill's contribution: the best assigned level against the minimum and the bonus (20 per level above it).</summary>
public sealed record RequirementBonus(SkillRequirement Requirement, int BestLevel, int Bonus);

/// <summary>One optional skill: whether any assigned character holds it at level 1 or more, and the bonus (a flat 20 when covered).</summary>
public sealed record OptionalBonus(string Skill, bool Covered, int Bonus);

/// <summary>
/// How a success chance was reached, for the UI. All values are percentage points. <see cref="Raw"/> is the sum before the
/// clamp; <see cref="Total"/> is the clamped 0 to 100 chance the roll uses.
/// </summary>
public sealed record ChanceBreakdown(
    int Base,
    IReadOnlyList<RequirementBonus> Requirements,
    IReadOnlyList<OptionalBonus> Optional,
    int Extras,
    int ExtrasBonus,
    int Raw,
    int Total,
    IReadOnlyList<PerkEffect>? PerkLines = null)
{
    /// <summary>The held-district perks that added to the chance (card "Perk engine A"), in table order; empty when none.</summary>
    public IReadOnlyList<PerkEffect> Perks => PerkLines ?? Array.Empty<PerkEffect>();

    /// <summary>The points the perks add (summed, before the 0 to 100 clamp).</summary>
    public int PerksBonus => Perks.Sum(p => (int)p.Value);

    public int RequirementsBonus => Requirements.Sum(r => r.Bonus);
    public int OptionalBonusTotal => Optional.Sum(o => o.Bonus);
}

/// <summary>
/// The mission success chance (docs/features/mission-resolution.md). Owner statement 2026-12-30: 50% generally, Gather Intel 80%;
/// 20% per level of a required skill above the specified level; 20% for each covered optional skill; up to 3 extra characters
/// whatever their skills, +10% for the first and +5% for the second and third. The sum-of-points reading, the flat optional bonus,
/// the "best single character per skill" rule, the meaning of "extra" (beyond <see cref="MissionDef.TeamMin"/>) and the 0 to 100
/// clamp are chosen, owner may change. Control, intel and infamy are NOT terms. The held-district perks (card "Perk engine A") are passed in
/// as <see cref="PerkEffect"/> lines and added before the clamp. Pure and deterministic.
/// </summary>
public static class MissionChance
{
    /// <summary>Percentage points per level of a required skill above its minimum (owner).</summary>
    public const int PerLevelAboveMinimum = 20;

    /// <summary>Flat percentage points per covered optional skill (owner: "improves by 20%"; flat, not per level, is chosen).</summary>
    public const int OptionalSkillBonus = 20;

    /// <summary>Bonus of the first, second and third extra character (owner: 10%, then 5% and 5%).</summary>
    public static readonly IReadOnlyList<int> ExtraBonuses = new[] { 10, 5, 5 };

    /// <summary>Total bonus of <paramref name="extras"/> extra characters (0 to 3): 0, 10, 15, 20.</summary>
    public static int ExtrasBonus(int extras)
    {
        if (extras < 0 || extras > MissionDef.MaxExtras)
            throw new ArgumentOutOfRangeException(nameof(extras), $"A mission takes 0 to {MissionDef.MaxExtras} extra characters.");
        return ExtraBonuses.Take(extras).Sum();
    }

    /// <summary>
    /// The success chance of <paramref name="mission"/> with the <paramref name="assigned"/> characters in <paramref name="district"/>.
    /// The district is part of the call so a later rule can use it; no current term depends on it. Throws
    /// <see cref="ArgumentException"/> when more than <see cref="MissionDef.MaxExtras"/> characters are assigned beyond the
    /// team size (the Start validation refuses that team too); fewer than the team size is allowed here (only the UI preview asks).
    /// </summary>
    public static ChanceBreakdown SuccessChance(MissionDef mission, IReadOnlyList<MissionAgent> assigned, MissionDistrict district,
        IReadOnlyList<PerkEffect>? perks = null)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(assigned);
        ArgumentNullException.ThrowIfNull(district);
        int extras = Math.Max(0, assigned.Count - mission.TeamMin);
        if (extras > MissionDef.MaxExtras)
            throw new ArgumentException($"{mission.Name} takes at most {mission.TeamMax} characters (team size plus {MissionDef.MaxExtras} extras), not {assigned.Count}.", nameof(assigned));

        var reqs = mission.Requirements
            .Select(r =>
            {
                int best = assigned.Select(a => a.SkillLevel(r.Skill)).DefaultIfEmpty(0).Max();
                return new RequirementBonus(r, best, PerLevelAboveMinimum * Math.Max(0, best - r.MinLevel));
            })
            .ToList();
        var optional = mission.OptionalSkills
            .Select(s =>
            {
                bool covered = assigned.Any(a => a.SkillLevel(s) >= 1);
                return new OptionalBonus(s, covered, covered ? OptionalSkillBonus : 0);
            })
            .ToList();
        int extrasBonus = ExtrasBonus(extras);
        var perkLines = perks ?? Array.Empty<PerkEffect>();
        int raw = mission.BaseChance + reqs.Sum(r => r.Bonus) + optional.Sum(o => o.Bonus) + extrasBonus + perkLines.Sum(p => (int)p.Value);
        return new ChanceBreakdown(mission.BaseChance, reqs, optional, extras, extrasBonus, raw, Math.Clamp(raw, 0, 100), perkLines);
    }
}
