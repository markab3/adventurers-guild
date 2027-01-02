using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>What a guild's level-up spending did: skill levels taken (name per level, in order) and the gold paid.</summary>
public sealed record LevelUpSpend(IReadOnlyList<string> SkillsTaken, int GoldPaid);

/// <summary>
/// Spending level-ups costs gold (owner 2027-01-01: "Add a gold charge for leveling up - 20 gold";
/// <see cref="ProgressionSettings.LevelUpGold"/>). Chosen, owner may change: the fee is per skill level taken. No effect on infamy.
/// </summary>
public static class LevelUps
{
    /// <summary>
    /// The fee per skill level the guild pays NOW (card "Perk engine B"): <see cref="ProgressionSettings.LevelUpGold"/> scaled by the levelUpFee perks of the
    /// districts it holds at this moment (the Academy halves it: 20 becomes 10), rounded down. Read at the moment of payment, never stored.
    /// </summary>
    public static int FeeFor(WorldState? world, string? guildId, DistrictPerkTable? perks = null, ProgressionSettings? settings = null)
    {
        perks ??= world?.Perks ?? DistrictPerkTable.None;
        return perks.Cost(world, guildId, CostKinds.LevelUpFee, (settings ?? ProgressionSettings.Default).LevelUpGold);
    }

    /// <summary>
    /// The player's Save: charges the draft's cost from the guild's gold and stores the saved progression on the member, together.
    /// Refused (nothing changes, the draft stays open) when the gold does not cover the draft. Returns the check.
    /// <paramref name="feePerLevel"/>, when given, is the fee per level at this moment (<see cref="FeeFor"/>): the draft is charged it, so a perk lost while the
    /// screen was open is not honoured.
    /// </summary>
    public static SkillCheck Save(GuildState guild, GuildMember member, LevelUpDraft draft, int? feePerLevel = null)
    {
        ArgumentNullException.ThrowIfNull(guild);
        ArgumentNullException.ThrowIfNull(member);
        ArgumentNullException.ThrowIfNull(draft);
        if (feePerLevel is { } fee) draft.FeePerLevel = fee;
        draft.AvailableGold = guild.Gold;
        var check = draft.CanSave();
        if (!check.Allowed) return check;
        int cost = draft.Cost;
        var progress = draft.Commit();
        guild.Pay(cost);
        member.Agent.Progress = progress;
        return SkillCheck.Ok;
    }

    /// <summary>
    /// A rival's level-ups (docs/features/character-progression.md, chosen, owner may change): for each character with pending level-ups,
    /// while the guild can pay the fee, one random LEGAL skill level is taken (any skill <see cref="SkillRules.CanTake"/> allows, chosen
    /// with <paramref name="rng"/>) and the fee is paid from the rival's own gold. A rival that cannot pay, or has no legal skill, keeps the
    /// level-up pending; the caller retries at the next month end. Roster order, so the same seed gives the same result.
    /// </summary>
    public static LevelUpSpend SpendForRival(GuildState guild, SkillCatalogue catalogue, Random rng, int feePerLevel)
    {
        ArgumentNullException.ThrowIfNull(guild);
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(rng);
        var taken = new List<string>();
        int paid = 0;
        foreach (var member in guild.Roster.ToList())
        {
            while (member.Agent.Progress.PendingLevelUps > 0 && guild.Gold >= feePerLevel)
            {
                var legal = catalogue.Skills
                    .Where(s => SkillRules.CanTake(member.Scores, member.Agent.Progress, catalogue, s.Name).Allowed)
                    .Select(s => s.Name).ToList();
                if (legal.Count == 0) break;
                string skill = legal[rng.Next(legal.Count)];
                guild.Pay(feePerLevel);
                member.Agent.Progress = SkillRules.Take(member.Scores, member.Agent.Progress, catalogue, skill);
                taken.Add(skill);
                paid += feePerLevel;
            }
        }
        return new LevelUpSpend(taken, paid);
    }
}
