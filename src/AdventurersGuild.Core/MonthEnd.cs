using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>What one month end did. <see cref="TotalDue"/> is the wage sum before anyone was dropped; <see cref="TotalPaid"/> after.</summary>
public sealed record MonthEndResult(
    int Month, int Year, int TotalDue, IReadOnlyList<GuildMember> Dropped, int TotalPaid, int GoldBefore, int GoldAfter)
{
    /// <summary>District rewards credited at this month end (owner-stated: Docks gold, Slums recruits, Traveller's Hearth intel), in table order; empty when none applies.</summary>
    public IReadOnlyList<DistrictReward> Rewards { get; init; } = Array.Empty<DistrictReward>();

    /// <summary>Gold credited from district rewards, before wages were paid. <see cref="GoldBefore"/> is the gold before this credit.</summary>
    public int RewardGold => Rewards.Sum(r => r.Gold);

    /// <summary>Extra candidates the next hire list gets (the Slums' 2) on top of the three base candidates.</summary>
    public int ExtraRecruits => Rewards.Sum(r => r.ExtraRecruits);

    /// <summary>Source tag of the extra candidates (the label of the first reward that gives recruits), or null when there are none.</summary>
    public string? ExtraRecruitSource => Rewards.FirstOrDefault(r => r.ExtraRecruits > 0)?.Label;

    /// <summary>
    /// The extra candidates the held districts' perks add to the next hire list (card "Perk engine B": Northreach, The Stretch, Basin, Main Gate),
    /// read from the control at this month end; empty when none applies. Tagged with their district names.
    /// </summary>
    public IReadOnlyList<PerkRecruit> PerkRecruits { get; init; } = Array.Empty<PerkRecruit>();

    /// <summary>True when the roster is empty after paying (the guild is then dissolved: GuildState.IsDissolved, docs/features/victory-and-rivals.md).</summary>
    public bool RosterEmpty { get; init; }
}

/// <summary>
/// Month end (owner statement 2026-12-29, docs/features/guild-finances.md). A month ends when the game date moves from the
/// last day of a calendar month to the first day of the next (chosen, owner may change). <see cref="OnDayAdvanced"/> detects
/// that, once per month and in order even if several days arrive at once, and runs <see cref="PayMonth"/>.
/// <para>PayMonth: first the district rewards (Slums recruits), the district income (<see cref="DistrictIncomeTable"/>: Docks 30, Market 25 ...) and the holding income (<see cref="HoldingIncomeTable"/>: Headquarters 80) are credited to the player, and the income to every rival, then
/// total = sum of wages. While gold &lt; total and the roster is not empty, one character is picked uniformly
/// at random with the injected <see cref="Random"/> (<c>Next(rosterCount)</c> over the roster order), removed (also from an
/// active mission through the runner), and the total is recomputed. Then the remaining total is deducted.
/// Nothing fires at game start: only a date change across a month boundary pays.</para>
/// </summary>
public sealed class MonthEnd
{
    readonly GuildState _guild;
    readonly Random _rng;
    readonly MissionRunner? _runner;
    readonly WorldState? _world;
    readonly DistrictRewardTable? _rewards;
    readonly DistrictIncomeTable? _income;
    readonly HoldingIncomeTable? _holdingIncome;
    readonly RivalMonthEnd? _rivals;
    GameDate _previous;

    /// <param name="world">With <paramref name="rewards"/>, the world whose player control decides the district rewards. Both null: no rewards (wages only).</param>
    /// <param name="rivals">The rivals' wages and hiring (<see cref="RivalMonthEnd"/>), run right after the player's pay of each month. Null: rivals pay nothing (tests of the player's month end).</param>
    /// <param name="holdingIncome">With <paramref name="world"/>, the holding income table (owner 2026-12-30: the Headquarters grants 80 gold a month): every guild that owns a paying holding is credited with it, in addition to its district income; the player's lines join the month-end card ("Headquarters: +80 gold"). Null: no holding income.</param>
    /// <param name="income">With <paramref name="world"/>, the district income table: every guild's held districts pay gold at month end (the player's appear on the month-end card, the rivals' are never reported). Null: no income.</param>
    public MonthEnd(GuildState guild, Random rng, GameDate start, MissionRunner? runner = null,
        WorldState? world = null, DistrictRewardTable? rewards = null, DistrictIncomeTable? income = null, RivalMonthEnd? rivals = null,
        HoldingIncomeTable? holdingIncome = null)
    {
        _holdingIncome = holdingIncome;
        _rivals = rivals;
        _income = income;
        _guild = guild ?? throw new ArgumentNullException(nameof(guild));
        _rng = rng ?? throw new ArgumentNullException(nameof(rng));
        _runner = runner;
        _world = world;
        _rewards = rewards;
        _previous = start;
    }

    /// <summary>Raised after each month's pay, for the UI.</summary>
    public event Action<MonthEndResult>? MonthPaid;

    /// <summary>Subscribes <see cref="OnDayAdvanced"/> to the clock (the clock's current date is the previous day).</summary>
    public void Attach(GameClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        _previous = clock.Date;
        clock.DayAdvanced += date => OnDayAdvanced(date);
    }

    /// <summary>Handles the date moving to <paramref name="today"/>. Returns the month-end results it produced, in order.</summary>
    public IReadOnlyList<MonthEndResult> OnDayAdvanced(GameDate today)
    {
        var results = new List<MonthEndResult>();
        for (int d = _previous.DaysSinceStart + 1; d <= today.DaysSinceStart; d++)
        {
            if (_guild.IsDissolved || _world?.IsOver == true) break;   // game over: no further month-end processing
            var day = new GameDate(d);
            var before = new GameDate(d - 1);
            if (day.Month == before.Month) continue;
            var r = PayMonth(before.Month, before.Year);
            results.Add(r);
            MonthPaid?.Invoke(r);
        }
        if (today.DaysSinceStart > _previous.DaysSinceStart) _previous = today;
        return results;
    }

    /// <summary>The seeded random stream of one guild's intel reward draw for a month: same world, guild and month give the same pick.</summary>
    Random IntelRandom(GuildRecord guild, int month, int year)
    {
        int index = _world!.Guilds.ToList().IndexOf(guild);
        return new Random(unchecked(_world.Seed * 31 + index * 7919 + year * 12 + month + 104729));
    }

    /// <summary>Pays the wages for the given (ended) month, dropping random characters until the rest can be paid.</summary>
    public MonthEndResult PayMonth(int month, int year)
    {
        int goldBefore = _guild.Gold;
        // Rewards first (chosen, owner may change), so the Docks gold can help pay the wages.
        var earned = (_world != null && _rewards != null ? _rewards.EarnedBy(_world) : Array.Empty<DistrictReward>()).Where(r => r.GrantIntel == 0).ToList();
        if (_world != null && _rewards != null)
        {
            // Intel rewards (Traveller's Hearth, owner 2026-12-31): +1 intel in one random district, for the player (on the card) and for every standing rival (unreported).
            // Each guild draws from its own Random seeded by the world seed, the guild and the month, so the player's wage drops and the rivals' hiring are unchanged.
            earned.AddRange(_rewards.GrantIntel(_world, _world.Player.Id, IntelRandom(_world.Player, month, year)));
            foreach (var rival in _world.Rivals.ToList())
                if (rival.IsStanding) _rewards.GrantIntel(_world, rival.Id, IntelRandom(rival, month, year));
        }
        if (_world != null && _income != null)
        {
            // District income (Docks 30, Market 25, ...): the player's lines join the card's list; every rival is credited too, unreported.
            earned.AddRange(_income.EarnedBy(_world, _world.Player.Id).Select(i => new DistrictReward(i.DistrictId, i.Label, i.Gold, 0)));
            foreach (var rival in _world.Rivals)
            {
                int gold = _income.EarnedBy(_world, rival.Id).Sum(i => i.Gold);
                if (gold > 0 && rival.State != null) rival.State.AddGold(gold);
            }
        }
        if (_world != null && _holdingIncome != null)
        {
            // Holding income (Headquarters 80): paid with the district income, before wages, to every guild that owns the holding. A destroyed holding is gone from its guild.
            earned.AddRange(_holdingIncome.EarnedBy(_world.Player).Select(i => new DistrictReward(i.HoldingId, i.Label, i.Gold, 0)));
            foreach (var rival in _world.Rivals)
            {
                int gold = _holdingIncome.EarnedBy(rival).Sum(i => i.Gold);
                if (gold > 0 && rival.State != null) rival.State.AddGold(gold);
            }
        }
        int rewardGold = earned.Sum(r => r.Gold);
        if (rewardGold > 0) _guild.AddGold(rewardGold);
        int due = _guild.TotalMonthlyWages;
        var dropped = new List<GuildMember>();
        while (_guild.Gold < _guild.TotalMonthlyWages && _guild.Roster.Count > 0)
        {
            var victim = _guild.Roster[_rng.Next(_guild.Roster.Count)];
            _runner?.RemoveParticipant(victim.Agent);
            _guild.RemoveCharacter(victim.Id);
            dropped.Add(victim);
        }
        int paid = _guild.TotalMonthlyWages;
        _guild.Pay(paid);
        var result = new MonthEndResult(month, year, due, dropped, paid, goldBefore, _guild.Gold)
        {
            RosterEmpty = _guild.Roster.Count == 0,
            Rewards = earned,
            PerkRecruits = _world != null ? _world.Perks.Recruits(_world, _world.Player.Id) : Array.Empty<PerkRecruit>(),
        };
        // The rivals pay their wages and hire after the player (owner 2026-12-30), from their own random stream.
        if (_world?.IsOver != true) _rivals?.Pay(month, year);
        return result;
    }
}
