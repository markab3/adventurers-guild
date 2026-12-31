using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace AdventurersGuild.Core.Tests;

public class GuildStateTests
{
    static readonly AbilityScores Scores = new(10, 10, 10, 10, 10, 10);

    /// <summary>
    /// A member whose monthly wage is <paramref name="wage"/>. Wages are computed from the level (WagePolicy: 20 + 5 per level past 1), so the
    /// level is derived from the wage; a wage the formula cannot produce (below 20, or not a multiple of 5 above it) is a test mistake and throws.
    /// </summary>
    internal static GuildMember Member(string id, int wage, string skill = "Thievery")
    {
        var policy = WagePolicy.Default;
        if (wage < policy.BaseWage || (wage - policy.BaseWage) % policy.PerLevel != 0)
            throw new ArgumentOutOfRangeException(nameof(wage), $"{wage} is not a wage the formula gives (20, 25, 30, ...).");
        int level = (wage - policy.BaseWage) / policy.PerLevel + 1;
        return new(id, id.ToUpperInvariant(), "Pickpocket", 7, Scores,
            new CharacterProgression(level, 0, 0, 0, 0, new Dictionary<string, int> { [skill] = 1 }));
    }

    static HireCandidate Candidate(int fee) =>
        new("Ada Vane", "Burglar", Scores, new Dictionary<string, int> { ["Lockpicking"] = 1 }, fee, "City", 12);

    [Fact]
    public void Starting_gold_cannot_be_negative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GuildState(-1));
    }

    [Fact]
    public void Hire_deducts_the_fee_exactly_once_and_keeps_name_and_portrait()
    {
        var g = new GuildState(500);
        var res = g.TryHire(Candidate(120), "h1");
        Assert.True(res.Hired);
        Assert.Equal(0, res.Shortfall);
        Assert.Equal(380, g.Gold);
        var m = Assert.Single(g.Roster);
        Assert.Equal("Ada Vane", m.Name);
        Assert.Equal(12, m.PortraitId);
        Assert.Equal(20, m.MonthlyWage);   // a new recruit is level 1
        Assert.Equal(1, m.Agent.SkillLevel("Lockpicking"));
        Assert.Equal(20, g.TotalMonthlyWages);
    }

    [Fact]
    public void Hire_with_exactly_enough_gold_leaves_zero()
    {
        var g = new GuildState(120);
        Assert.True(g.TryHire(Candidate(120), "h1").Hired);
        Assert.Equal(0, g.Gold);
    }

    [Fact]
    public void Hire_refused_reports_exact_shortfall_and_changes_nothing()
    {
        var g = new GuildState(100);
        var res = g.TryHire(Candidate(130), "h1");
        Assert.False(res.Hired);
        Assert.Equal(HireOutcome.NotEnoughGold, res.Outcome);
        Assert.Equal(30, res.Shortfall);
        Assert.Null(res.Member);
        Assert.Equal(100, g.Gold);
        Assert.Empty(g.Roster);
    }

    [Fact]
    public void Hire_with_a_duplicate_id_throws_and_costs_nothing()
    {
        var g = new GuildState(500, new[] { Member("a", 20) });
        Assert.Throws<ArgumentException>(() => g.TryHire(Candidate(50), "a"));
        Assert.Equal(500, g.Gold);
    }

    [Fact]
    public void Rewards_credit_gold_and_negative_amounts_are_refused()
    {
        var g = new GuildState(10);
        g.AddGold(40);
        Assert.Equal(50, g.Gold);
        Assert.Throws<ArgumentOutOfRangeException>(() => g.AddGold(-1));
        Assert.Equal(50, g.Gold);
    }

    [Fact]
    public void Pay_cannot_take_gold_below_zero()
    {
        var g = new GuildState(10);
        Assert.Throws<InvalidOperationException>(() => g.Pay(11));
        Assert.Equal(10, g.Gold);
        g.Pay(10);
        Assert.Equal(0, g.Gold);
    }

    [Fact]
    public void RemoveCharacter_removes_by_id_and_reports_unknown_ids()
    {
        var g = new GuildState(0, new[] { Member("a", 20), Member("b", 25) });
        Assert.True(g.RemoveCharacter("a"));
        Assert.False(g.RemoveCharacter("a"));
        Assert.Equal(new[] { "b" }, g.Roster.Select(m => m.Id));
        Assert.Equal(25, g.TotalMonthlyWages);
    }

    [Fact]
    public void Mission_rewards_are_credited_to_the_guild_state()
    {
        var g = new GuildState(100, new[] { Member("a", 20) });
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new ScriptedRoll(0.0), g);
        var mission = MissionCatalogue.Default.Get("pickpocket");   // MOCK: 10 days, 40 gold
        Assert.True(runner.Start(mission, new[] { g.Roster[0].Agent }, new MissionDistrict("market_square", "Market"), new GameDate(0)).Started);
        var results = runner.Advance(new GameDate(mission.DurationDays));
        Assert.True(Assert.Single(results).Success);
        Assert.Equal(140, g.Gold);
    }

    sealed class ScriptedRoll : Random
    {
        readonly double _v;
        public ScriptedRoll(double v) { _v = v; }
        public override double NextDouble() => _v;
    }
}

public class MonthEndTests
{
    static GuildMember M(string id, int wage) => GuildStateTests.Member(id, wage);

    static GuildState Guild(int gold, params int[] wages) =>
        new(gold, wages.Select((w, i) => M("c" + i, w)));

    // The expected drop order, worked out independently of MonthEnd: the same seeded Random, Next(count) over the shrinking list.
    static (List<string> dropped, int paid) Expected(int gold, int seed, params int[] wages)
    {
        var rng = new Random(seed);
        var left = wages.Select((w, i) => ("c" + i, w)).ToList();
        var dropped = new List<string>();
        while (gold < left.Sum(x => x.w) && left.Count > 0)
        {
            int i = rng.Next(left.Count);
            dropped.Add(left[i].Item1);
            left.RemoveAt(i);
        }
        return (dropped, left.Sum(x => x.w));
    }

    static List<MonthEndResult> Collect(MonthEnd me)
    {
        var list = new List<MonthEndResult>();
        me.MonthPaid += list.Add;
        return list;
    }

    // ---- boundary detection ----

    [Theory]
    [InlineData(30, 1, 1312)]    // 31 January -> 1 February: January paid
    [InlineData(58, 2, 1312)]    // 28 February -> 1 March: February paid (no leap years)
    [InlineData(364, 12, 1312)]  // 31 December 1312 -> 1 January 1313: December 1312 paid
    public void A_month_boundary_pays_once_for_the_month_that_ended(int lastDay, int month, int year)
    {
        var g = Guild(1000, 100);
        var me = new MonthEnd(g, new Random(1), new GameDate(lastDay));
        var fired = Collect(me);

        Assert.Empty(me.OnDayAdvanced(new GameDate(lastDay)));          // same day: nothing
        var r = Assert.Single(me.OnDayAdvanced(new GameDate(lastDay + 1)));
        Assert.Equal(1, new GameDate(lastDay + 1).Day);
        Assert.Equal(month, r.Month);
        Assert.Equal(year, r.Year);
        Assert.Single(fired);
        Assert.Empty(me.OnDayAdvanced(new GameDate(lastDay + 2)));      // the next day: nothing more
    }

    [Fact]
    public void Dates_inside_a_month_do_not_fire()
    {
        var me = new MonthEnd(Guild(1000, 100), new Random(1), new GameDate(0));
        for (int d = 1; d <= 29; d++) Assert.Empty(me.OnDayAdvanced(new GameDate(d)));   // 2 to 30 January
        Assert.Empty(me.OnDayAdvanced(new GameDate(30)));                                // 31 January itself
    }

    [Fact]
    public void The_first_month_end_does_not_fire_at_game_start()
    {
        var clock = new GameClock();   // 1 January 1312, paused
        var g = Guild(1000, 100);
        var me = new MonthEnd(g, new Random(1), clock.Date);
        me.Attach(clock);
        var fired = Collect(me);

        clock.Time.Set(TimeSpeed.Play);
        clock.Tick(1.0);               // 2 January
        Assert.Empty(fired);
        Assert.Equal(1000, g.Gold);
    }

    [Fact]
    public void A_multi_day_tick_crossing_a_boundary_fires_once()
    {
        var clock = new GameClock(start: new GameDate(29));   // 30 January
        clock.Time.Set(TimeSpeed.Double);
        var g = Guild(1000, 100);
        var me = new MonthEnd(g, new Random(1), clock.Date);
        me.Attach(clock);
        var fired = Collect(me);

        clock.Tick(1.0);               // two days: 31 January, then 1 February
        Assert.Equal("1 February 1312", clock.Date.ToString());
        var r = Assert.Single(fired);
        Assert.Equal(1, r.Month);
        Assert.Equal(900, g.Gold);
    }

    [Fact]
    public void Two_month_ends_in_one_big_jump_fire_in_order_each_once()
    {
        var g = Guild(1000, 100);
        var me = new MonthEnd(g, new Random(1), new GameDate(30));   // 31 January
        var fired = Collect(me);

        var results = me.OnDayAdvanced(new GameDate(60));            // 2 March: 1 Feb and 1 Mar crossed
        Assert.Equal(new[] { 1, 2 }, results.Select(r => r.Month));
        Assert.Equal(new[] { 1, 2 }, fired.Select(r => r.Month));
        Assert.Equal(1000, results[0].GoldBefore);
        Assert.Equal(900, results[0].GoldAfter);
        Assert.Equal(900, results[1].GoldBefore);
        Assert.Equal(800, g.Gold);
    }

    // ---- paying ----

    [Fact]
    public void Paying_with_enough_gold_deducts_the_total_and_drops_nobody()
    {
        var g = Guild(500, 60, 75, 40);
        var me = new MonthEnd(g, new Random(1), GameDate.Start);
        var r = me.PayMonth(1, 1312);
        Assert.Equal(175, r.TotalDue);
        Assert.Equal(175, r.TotalPaid);
        Assert.Empty(r.Dropped);
        Assert.Equal(500, r.GoldBefore);
        Assert.Equal(325, r.GoldAfter);
        Assert.Equal(325, g.Gold);
        Assert.Equal(3, g.Roster.Count);
        Assert.False(r.RosterEmpty);
    }

    [Fact]
    public void Paying_exactly_the_total_leaves_zero_and_drops_nobody()
    {
        var g = Guild(100, 60, 40);
        var r = new MonthEnd(g, new Random(1), GameDate.Start).PayMonth(1, 1312);
        Assert.Empty(r.Dropped);
        Assert.Equal(0, g.Gold);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(42)]
    public void Not_enough_gold_drops_random_characters_until_affordable_deterministically(int seed)
    {
        int[] wages = { 60, 75, 70, 80, 55, 40 };   // 380
        const int gold = 200;
        var (expectedDropped, expectedPaid) = Expected(gold, seed, wages);

        var g = Guild(gold, wages);
        var r = new MonthEnd(g, new Random(seed), GameDate.Start).PayMonth(3, 1312);

        Assert.Equal(380, r.TotalDue);
        Assert.Equal(expectedDropped, r.Dropped.Select(d => d.Id));   // same seed, same order
        Assert.Equal(expectedPaid, r.TotalPaid);
        Assert.True(r.TotalPaid <= gold);
        Assert.True(g.Gold >= 0);
        Assert.Equal(gold - r.TotalPaid, g.Gold);
        Assert.Equal(gold, r.GoldBefore);
        Assert.Equal(g.Gold, r.GoldAfter);
        Assert.Equal(g.TotalMonthlyWages, r.TotalPaid);
        Assert.Equal(wages.Length - expectedDropped.Count, g.Roster.Count);
        Assert.DoesNotContain(g.Roster, m => expectedDropped.Contains(m.Id));

        var again = new MonthEnd(Guild(gold, wages), new Random(seed), GameDate.Start).PayMonth(3, 1312);
        Assert.Equal(r.Dropped.Select(d => d.Id), again.Dropped.Select(d => d.Id));
    }

    [Fact]
    public void Stops_dropping_as_soon_as_the_rest_is_affordable()
    {
        // Three characters of 100; gold 150 affords one. Exactly two are dropped.
        var g = Guild(150, 100, 100, 100);
        var r = new MonthEnd(g, new Random(5), GameDate.Start).PayMonth(1, 1312);
        Assert.Equal(2, r.Dropped.Count);
        Assert.Equal(100, r.TotalPaid);
        Assert.Equal(50, g.Gold);
    }

    [Fact]
    public void The_roster_can_become_empty_and_gold_stays_non_negative()
    {
        var g = Guild(0, 60, 75);
        var r = new MonthEnd(g, new Random(9), GameDate.Start).PayMonth(1, 1312);
        Assert.Equal(2, r.Dropped.Count);
        Assert.Empty(g.Roster);
        Assert.True(r.RosterEmpty);
        Assert.Equal(0, r.TotalPaid);
        Assert.Equal(0, g.Gold);
        Assert.Equal(135, r.TotalDue);
    }

    [Fact]
    public void An_empty_roster_pays_nothing()
    {
        var g = new GuildState(50);
        var r = new MonthEnd(g, new Random(1), GameDate.Start).PayMonth(1, 1312);
        Assert.Equal(0, r.TotalDue);
        Assert.Equal(50, g.Gold);
        Assert.True(r.RosterEmpty);
    }

    [Fact]
    public void Wounded_and_imprisoned_characters_stay_on_the_roster_and_are_paid()
    {
        var g = Guild(1000, 60, 75, 40);
        g.Roster[0].Agent.Status = CharacterStatus.Wounded(new GameDate(40));
        g.Roster[1].Agent.Status = CharacterStatus.Imprisoned(new GameDate(40));
        var r = new MonthEnd(g, new Random(1), GameDate.Start).PayMonth(1, 1312);
        Assert.Equal(175, r.TotalPaid);
        Assert.Equal(3, g.Roster.Count);
    }

    // ---- missions ----

    static readonly MissionDistrict Market = new("market_square", "Market");

    [Fact]
    public void Dropping_the_only_participant_cancels_the_mission_with_no_outcome_and_no_reward()
    {
        var g = Guild(0, 60);
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new Random(1), g);
        var cancelled = new List<ActiveMission>();
        var finished = new List<MissionResult>();
        runner.MissionCancelled += cancelled.Add;
        runner.MissionFinished += finished.Add;
        runner.Start(MissionCatalogue.Default.Get("pickpocket"), new[] { g.Roster[0].Agent }, Market, new GameDate(0));

        var r = new MonthEnd(g, new Random(1), GameDate.Start, runner).PayMonth(1, 1312);

        Assert.Single(r.Dropped);
        Assert.Empty(runner.Active);
        Assert.Single(cancelled);
        Assert.Empty(runner.Advance(new GameDate(5)));   // nothing resolves later
        Assert.Empty(finished);
        Assert.Equal(0, g.Gold);                         // no reward
    }

    [Fact]
    public void Dropping_one_of_two_participants_lets_the_mission_continue_with_the_other()
    {
        // Gold 100: wages 100 + 100 -> exactly one dropped.
        var g = Guild(100, 100, 100);
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new Random(1), g);
        var a = g.Roster[0]; var b = g.Roster[1];
        Assert.True(runner.Start(MissionCatalogue.Default.Get("pickpocket"), new[] { a.Agent, b.Agent }, Market, new GameDate(0)).Started);

        var r = new MonthEnd(g, new Random(1), GameDate.Start, runner).PayMonth(1, 1312);

        var gone = Assert.Single(r.Dropped);
        var stays = gone.Id == a.Id ? b : a;
        var active = Assert.Single(runner.Active);
        Assert.Equal(new[] { stays.Id }, active.Team.Select(t => t.Id));
        Assert.Equal(StatusKind.Busy, stays.Agent.Status.Kind);
        Assert.Equal(new GameDate(MissionCatalogue.Default.Get("pickpocket").DurationDays), active.FinishDate);
    }

    [Fact]
    public void A_dropped_wounded_character_is_no_longer_tracked_for_recovery()
    {
        var g = Guild(0, 60);
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new Random(1), g);
        var m = g.Roster[0];
        m.Agent.Status = CharacterStatus.Wounded(new GameDate(10));
        runner.Track(m.Agent);
        new MonthEnd(g, new Random(1), GameDate.Start, runner).PayMonth(1, 1312);
        runner.Advance(new GameDate(11));
        Assert.Equal(StatusKind.Wounded, m.Agent.Status.Kind);   // the runner no longer touches them
    }
}
