using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core;

/// <summary>
/// What the eligibility check needs to know about one character. Plain data, no Godot types.
/// Skill levels are looked up by name; a skill that is not listed counts as level 0.
/// The detail strings are display text supplied by the caller (they come from game state, or from
/// MOCK data for now); the check only appends them to its reason text.
/// </summary>
public sealed record AgentState(
    bool IsAway,
    string? AwayDetail,
    bool IsInjured,
    string? InjuryDetail,
    IReadOnlyDictionary<string, int> Skills)
{
    public int SkillLevel(string skill) =>
        Skills != null && Skills.TryGetValue(skill, out var level) ? level : 0;
}

/// <summary>Result of an eligibility check. <see cref="Reason"/> is set exactly when not eligible.</summary>
public readonly record struct Eligibility(bool IsEligible, string? Reason)
{
    public static readonly Eligibility Eligible = new(true, null);
    public static Eligibility Ineligible(string reason) => new(false, reason);
}

/// <summary>
/// Who may be sent on a mission. ONLY rules stated by the owner are implemented here:
/// <list type="bullet">
/// <item>A Pickpocket mission needs Pickpocketing skill level 1 or more (missions.md, 2026-12-25). The owner's
/// 2026-12-28 skill list has no Pickpocketing, so Thievery level 1 or more is used instead (chosen, owner may
/// change; open-questions.md item 1f).</item>
/// <item>A character who is away on a mission or injured cannot be sent (main-ui.md, 2026-12-26: ineligible characters).</item>
/// </list>
/// Every other mission has no stated skill requirement, so it adds no skill rule. Do not add thresholds
/// for other missions without an owner statement.
/// </summary>
public static class MissionEligibility
{
    public const string PickpocketMission = "Pickpocket";
    /// <summary>Chosen replacement for the owner's earlier "Pickpocketing" skill (no such skill in the 24-skill list).</summary>
    public const string PickpocketSkill = "Thievery";
    public const int PickpocketMinLevel = 1;

    /// <summary>The skill and minimum level the owner stated for a mission, or null when none is stated.</summary>
    public static (string Skill, int MinLevel)? SkillRequirement(string mission) =>
        string.Equals(mission, PickpocketMission, StringComparison.Ordinal)
            ? (PickpocketSkill, PickpocketMinLevel)
            : null;

    /// <summary>
    /// Checks one character for one mission. Order of reasons when several apply: away, injured, skill.
    /// </summary>
    public static Eligibility Check(AgentState agent, string mission)
    {
        ArgumentNullException.ThrowIfNull(agent);
        if (agent.IsAway)
            return Eligibility.Ineligible(string.IsNullOrWhiteSpace(agent.AwayDetail)
                ? "Away on a mission"
                : $"Away on a mission: {agent.AwayDetail}");
        if (agent.IsInjured)
            return Eligibility.Ineligible(string.IsNullOrWhiteSpace(agent.InjuryDetail)
                ? "Injured"
                : $"Injured, {agent.InjuryDetail}");
        if (SkillRequirement(mission) is var (skill, min))
        {
            int has = agent.SkillLevel(skill);
            if (has < min)
                return Eligibility.Ineligible($"Needs {skill} {min}+ (has {has})");
        }
        return Eligibility.Eligible;
    }
}

/// <summary>
/// How many characters a mission takes. The owner only said that some missions are single agent, others
/// need a team, and extras may be added to some; which mission is which is not decided, so instances come
/// from MOCK data. This type holds no per-mission values.
/// </summary>
public sealed record TeamSize
{
    public int Required { get; }
    public bool ExtrasAllowed { get; }

    public TeamSize(int required, bool extrasAllowed)
    {
        if (required < 1) throw new ArgumentOutOfRangeException(nameof(required), "At least one agent is required.");
        Required = required;
        ExtrasAllowed = extrasAllowed;
    }

    /// <summary>The most characters that may be selected: the required number, or no limit when extras are allowed.</summary>
    public int Max => ExtrasAllowed ? int.MaxValue : Required;

    /// <summary>True when the selected count is enough to send.</summary>
    public bool IsSatisfiedBy(int selected) => selected >= Required && selected <= Max;

    /// <summary>Dialog text, e.g. "1 agent required. Extra agents may improve success or yield."</summary>
    public string Describe()
    {
        string head = Required == 1 ? "1 agent required." : $"{Required} agents required.";
        return ExtrasAllowed ? head + " Extra agents may improve success or yield." : head;
    }
}
