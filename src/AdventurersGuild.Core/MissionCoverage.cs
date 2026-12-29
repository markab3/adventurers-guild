using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>One requirement and who covers it (empty list = uncovered).</summary>
public sealed record RequirementCoverage(SkillRequirement Requirement, IReadOnlyList<MissionAgent> CoveredBy)
{
    public bool IsCovered => CoveredBy.Count > 0;
}

/// <summary>
/// Result of checking an assignment against a mission. <see cref="CanStart"/> is true only when every requirement
/// is covered, the team size is within the limits and every assigned character is Available.
/// <see cref="Problems"/> lists why not, in a fixed order: team size, unavailable characters, uncovered requirements.
/// </summary>
public sealed record CoverageReport(
    MissionDef Mission,
    IReadOnlyList<RequirementCoverage> Requirements,
    int TeamCount,
    IReadOnlyList<MissionAgent> Unavailable,
    IReadOnlyList<string> Problems)
{
    public bool AllCovered => Requirements.All(r => r.IsCovered);
    public bool TeamSizeOk => TeamCount >= Mission.TeamMin && TeamCount <= Mission.TeamMax;
    public bool CanStart => Problems.Count == 0;
}

/// <summary>
/// Which assigned characters cover which requirements. Owner statement (2026-12-28): different skills may be
/// covered by different characters; one character may cover several; levels are NOT cumulative (two level-1
/// characters never make level 2).
/// </summary>
public static class MissionCoverage
{
    /// <summary>Checks the assigned characters against a mission. Does not change anything.</summary>
    public static CoverageReport Evaluate(MissionDef mission, IReadOnlyList<MissionAgent> assigned)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(assigned);
        var reqs = mission.Requirements
            .Select(r => new RequirementCoverage(r, assigned.Where(a => a.SkillLevel(r.Skill) >= r.MinLevel).ToList()))
            .ToList();
        var unavailable = assigned.Where(a => !a.Status.IsAvailable).ToList();

        var problems = new List<string>();
        if (assigned.Count < mission.TeamMin)
            problems.Add(mission.TeamMin == 1 ? "Needs at least 1 character" : $"Needs at least {mission.TeamMin} characters");
        if (assigned.Count > mission.TeamMax)
            problems.Add($"Takes at most {mission.TeamMax} character{(mission.TeamMax == 1 ? "" : "s")}");
        foreach (var u in unavailable) problems.Add($"{u.Name} is not available ({u.Status.Kind})");
        foreach (var r in reqs.Where(r => !r.IsCovered)) problems.Add($"{r.Requirement} not covered");
        return new CoverageReport(mission, reqs, assigned.Count, unavailable, problems);
    }

    /// <summary>Only the characters that may be assigned (status Available), in the given order.</summary>
    public static IReadOnlyList<MissionAgent> Assignable(IEnumerable<MissionAgent> roster) =>
        roster.Where(a => a.Status.IsAvailable).ToList();

    /// <summary>
    /// For the assignment dialog: for each character, the requirements that character could cover ALONE
    /// (holds the skill at the level or more). Unavailable characters are included with their requirements
    /// so the dialog can show them greyed; check <see cref="MissionAgent.Status"/> to grey them. Every roster
    /// character has an entry, possibly empty. Order of the requirements follows the mission.
    /// </summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<SkillRequirement>> Contributions(
        MissionDef mission, IEnumerable<MissionAgent> roster)
    {
        ArgumentNullException.ThrowIfNull(mission);
        var result = new Dictionary<string, IReadOnlyList<SkillRequirement>>(StringComparer.Ordinal);
        foreach (var a in roster)
            result[a.Id] = mission.Requirements.Where(r => a.SkillLevel(r.Skill) >= r.MinLevel).ToList();
        return result;
    }
}
