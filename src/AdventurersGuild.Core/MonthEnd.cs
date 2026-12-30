using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>What one month end did. <see cref="TotalDue"/> is the wage sum before anyone was dropped; <see cref="TotalPaid"/> after.</summary>
public sealed record MonthEndResult(
    int Month, int Year, int TotalDue, IReadOnlyList<GuildMember> Dropped, int TotalPaid, int GoldBefore, int GoldAfter)
{
    /// <summary>District rewards credited at this month end (owner-stated: Docks gold, Slums recruits), in table order; empty when none applies.</summary>
    public IReadOnlyList<DistrictReward> Rewards { get; init; } = Array.Empty<DistrictReward>();

    /// <summary>Gold credited from district rewards, before wages were paid. <see cref="GoldBefore"/> is the gold before this credit.</summary>
    public int RewardGold => Rewards.Sum(r => r.Gold);

    /// <summary>Extra candidates the next hire list gets (the Slums' 2) on top of the three base candidates.</summary>
    public int ExtraRecruits => Rewards.Sum(r => r.ExtraRecruits);

    /// <summary>Source tag of the extra candidates (the label of the first reward that gives recruits), or null when there are none.</summary>
    public string? ExtraRecruitSource => Rewards.FirstOrDefault(r => r.ExtraRecruits > 0)?.Label;

    /// <summary>True when the roster is empty after paying (the guild is then dissolved: GuildState.IsDissolved, docs/features/victory-and-rivals.md).</summary>
    public bool RosterEmpty { get; init; }
}

/// <summary>
/// Month end (owner statement 2026-12-29, docs/features/guild-finances.md). A month ends when the game date moves from the
/// last day of a calendar month to the first day of the next (chosen, owner may change). <see cref="OnDayAdvanced"/> detects
/// that, once per month and in order even if several days arrive at once, and runs <see cref="PayMonth"/>.
/// <para>PayMonth: first the district rewards are credited (Docks gold, owner-stated; <see cref="DistrictRewardTable"/>), then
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
    GameDate _previous;

    /// <param name="world">With <paramref name="rewards"/>, the world whose player control decides the district rewards. Both null: no rewards (wages only).</param>
    public MonthEnd(GuildState guild, Random rng, GameDate start, MissionRunner? runner = null,
        WorldState? world = null, DistrictRewardTable? rewards = null)
    {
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
            if (_guild.IsDissolved) break;   // game over: no further month-end processing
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

    /// <summary>Pays the wages for the given (ended) month, dropping random characters until the rest can be paid.</summary>
    public MonthEndResult PayMonth(int month, int year)
    {
        int goldBefore = _guild.Gold;
        // Rewards first (chosen, owner may change), so the Docks gold can help pay the wages.
        IReadOnlyList<DistrictReward> earned = _world != null && _rewards != null ? _rewards.EarnedBy(_world) : Array.Empty<DistrictReward>();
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
        return new MonthEndResult(month, year, due, dropped, paid, goldBefore, _guild.Gold)
        {
            RosterEmpty = _guild.Roster.Count == 0,
            Rewards = earned,
        };
    }
}
