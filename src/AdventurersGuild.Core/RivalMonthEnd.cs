using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>What one rival's month end did: wages due, who was dropped for lack of gold, wages paid, who it hired, and the level-ups it paid for.</summary>
public sealed record RivalMonthResult(string GuildId, int Due, IReadOnlyList<GuildMember> Dropped, int Paid, IReadOnlyList<GuildMember> Hired, LevelUpSpend? LevelUps = null);

/// <summary>
/// Rival month end (owner 2026-12-30: "Rivals get wages and infamy and should not know the whole map."; docs/features/guild-finances.md,
/// rival-ai.md interpretations 30 and 35). Run by <see cref="MonthEnd"/> after the district income was credited (the same order as the
/// player's: rewards before wages). Per standing rival, in guild list order:
/// <list type="number">
/// <item>WAGES, the player's rule: while gold is below the roster's wages and the roster is not empty, a character is picked uniformly at
/// random and dropped; then the wages are paid. A rival that drops everyone is eliminated at once through the elimination path.</item>
/// <item>HIRING (chosen, owner may change; <see cref="RivalSettings.RivalsHire"/> false turns it off): a candidate list generated like the player's
/// (3 base candidates, +2 when the rival holds the Slums, <see cref="DistrictRewardTable"/>), candidates covering the skills the Domination plan lacks first
/// (<see cref="PlanSkills"/>), then the cheapest; it hires while the roster is below <see cref="RivalSettings.MaxRoster"/>, at most
/// <see cref="RivalSettings.MaxHiresPerMonth"/> (MOCK) per month, paying the fee and never ending the month with less gold than next month's wages.
/// A rival with gold always tries at least once.</item>
/// <item>LEVEL-UPS (owner 2027-01-01, chosen): pending level-ups are spent on random legal skill levels for 20 gold each
/// (<see cref="ProgressionSettings"/>) from the rival's own gold; what it cannot pay stays pending (<see cref="LevelUps"/>).</item>
/// </list>
/// Its own seeded Random drives the drops, so the player's month-end drops are unchanged by rivals. The same inputs give the same result.
/// </summary>
public sealed class RivalMonthEnd
{
    /// <summary>The skills the Domination plan uses: Root Out (melee), Call in Hit (ranged), Gather Intel, and stealth.</summary>
    public static readonly IReadOnlyList<string> PlanSkills = new[] { "Combat: Melee Weapons", "Combat: Ranged Weapons", "Gather Information", "Stealth" };

    readonly WorldState _world;
    readonly RivalSettings _settings;
    readonly HirePool _pool;
    readonly DistrictRewardTable _rewards;
    readonly Random _rng;
    readonly RivalPlanner? _planner;

    public RivalMonthEnd(WorldState world, RivalSettings settings, HirePool pool, DistrictRewardTable rewards, Random rng, RivalPlanner? planner = null)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _pool = pool ?? throw new ArgumentNullException(nameof(pool));
        _rewards = rewards ?? throw new ArgumentNullException(nameof(rewards));
        _rng = rng ?? throw new ArgumentNullException(nameof(rng));
        _planner = planner;
    }

    /// <summary>Raised for each rival after its wages and hiring.</summary>
    public event Action<RivalMonthResult>? Paid;

    /// <summary>Pays and hires for every standing rival for the ended month. Does nothing once the game is over.</summary>
    public IReadOnlyList<RivalMonthResult> Pay(int month, int year)
    {
        var results = new List<RivalMonthResult>();
        // The DEBUG toggle that switches the rivals off (RivalPlanner.Enabled) freezes them: no new missions, and no wages or hiring either, so a switched-off
        // rival is not starved out of the game while it does nothing (their district income is still paid by MonthEnd).
        if (_planner is { Enabled: false }) return results;
        // Plans queued by the frame budget belong to the days before this month end: finish them first, so the result matches an unspread run.
        _planner?.Drain();
        foreach (var rival in _world.Rivals.ToList())
        {
            if (_world.IsOver) break;
            if (!rival.IsStanding || rival.State == null || rival.State.IsDissolved) continue;
            var r = PayOne(rival, month, year);
            results.Add(r);
            Paid?.Invoke(r);
        }
        return results;
    }

    RivalMonthResult PayOne(GuildRecord rival, int month, int year)
    {
        var state = rival.State!;
        int due = state.TotalMonthlyWages;
        var dropped = new List<GuildMember>();
        while (state.Gold < state.TotalMonthlyWages && state.Roster.Count > 0)
        {
            var victim = state.Roster[_rng.Next(state.Roster.Count)];
            state.RemoveCharacter(victim.Id);   // the runner and the world listen: missions left, elimination checked
            dropped.Add(victim);
        }
        int paid = state.TotalMonthlyWages;
        if (paid > 0 && paid <= state.Gold) state.Pay(paid);
        var hired = rival.IsStanding && !state.IsDissolved ? Hire(rival, month, year) : new List<GuildMember>();
        LevelUpSpend? levelUps = null;
        if (rival.IsStanding && !state.IsDissolved)
        {
            // Level-ups (owner 2027-01-01, chosen): pending ones are spent here, after wages and hiring, each on a random legal skill level
            // for the guild's level-up fee from the rival's own gold; what it cannot pay for stays pending and is retried next month end.
            // A Random seeded per rival and month (as CandidatesFor is), so the drops above and the player's month end are unaffected.
            int index = _world.Guilds.ToList().IndexOf(rival);
            var rng = new Random(unchecked(_world.Seed * 131 + index * 104729 + year * 12 + month));
            // The fee is the guild's own: the Academy's levelUpFee perk halves it for a rival that holds the Academy, through the same code as the player's.
            levelUps = LevelUps.SpendForRival(state, SkillCatalogue.Default, rng, LevelUps.FeeFor(_world, rival.Id, _world.Perks));
        }
        return new RivalMonthResult(rival.Id, due, dropped, paid, hired, levelUps);
    }

    /// <summary>The candidates a rival is offered this month: 3 base, plus the Slums' extras when it holds that district. Same seed, same list.</summary>
    public IReadOnlyList<HireCandidate> CandidatesFor(GuildRecord rival, int month, int year)
    {
        int extra = _rewards.Rewards.Where(r => _world.Map.Find(r.DistrictId) != null && _world.HolderOf(r.DistrictId)?.Id == rival.Id).Sum(r => r.ExtraRecruits);
        string extraSource = _rewards.Rewards.FirstOrDefault(r => r.ExtraRecruits > 0)?.Label ?? "Territory";
        int index = _world.Guilds.ToList().IndexOf(rival);
        int seed = unchecked(_world.Seed * 31 + index * 7919 + year * 12 + month);
        var roster = rival.Characters;
        // The rival's held districts add the same perk candidates as the player's (Northreach, The Stretch, Basin, Main Gate), through the same code.
        return HireGenerator.Generate(seed, _pool, extra, extraSource, "City", roster.Select(m => m.PortraitId), roster.Select(m => m.Name),
            _world.Perks.Recruits(_world, rival.Id));
    }

    /// <summary>
    /// Hires for a guild now (the rival hiring rule above). Public so the simulation tool can give the same hiring to a bot-played player guild.
    /// </summary>
    public IReadOnlyList<GuildMember> Hire(GuildRecord guild, int month, int year)
    {
        var hired = new List<GuildMember>();
        var state = guild.State!;
        if (!_settings.RivalsHire || state.Gold <= 0) return hired;
        var candidates = CandidatesFor(guild, month, year);
        var lacking = PlanSkills.Where(s => !state.Roster.Any(m => m.Agent.SkillLevel(s) >= 1)).ToHashSet(StringComparer.Ordinal);
        var ordered = candidates.Select((c, i) => (c, i))
            .OrderByDescending(x => x.c.Skills.Keys.Count(s => lacking.Contains(s)))
            .ThenBy(x => x.c.Fee).ThenBy(x => x.i).ToList();
        foreach (var (c, i) in ordered)
        {
            if (hired.Count >= _settings.MaxHiresPerMonth || state.Roster.Count >= _settings.MaxRoster) break;
            // Never end the month unable to pay the wages of the months ahead: gold after the fee covers HireReserveMonths months of wages (at least next month) including the new character's.
            if (c.Fee > state.Gold || state.Gold - c.Fee < (state.TotalMonthlyWages + state.ScaleWage(c.Wage)) * _settings.HireReserveMonths) continue;
            var result = state.TryHire(c, $"{guild.Id}_h{year}{month:00}_{i}");
            if (result.Hired) hired.Add(result.Member!);
        }
        return hired;
    }
}
