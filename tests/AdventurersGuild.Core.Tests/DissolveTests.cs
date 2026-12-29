using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>The no-characters lose condition (docs/features/victory-and-rivals.md): GuildState.IsDissolved, the Dissolved event and the game-over state.</summary>
public class DissolveTests
{
    static readonly AbilityScores Scores = new(10, 10, 10, 10, 10, 10);

    static HireCandidate Candidate(int fee = 10, int wage = 50) =>
        new("Ada Vane", "Burglar", Scores, new Dictionary<string, int> { ["Lockpicking"] = 1 }, wage, fee, "City", 12);

    [Fact]
    public void Dissolved_after_the_last_character_is_dropped_at_month_end()
    {
        var g = new GuildState(0, new[] { GuildStateTests.Member("a", 50) });
        var me = new MonthEnd(g, new Random(1), GameDate.Start);
        var r = me.PayMonth(1, 1312);
        Assert.Single(r.Dropped);
        Assert.True(r.RosterEmpty);
        Assert.True(g.IsDissolved);
    }

    [Fact]
    public void Not_dissolved_while_one_character_is_left()
    {
        var g = new GuildState(60, new[] { GuildStateTests.Member("a", 50), GuildStateTests.Member("b", 50) });
        var me = new MonthEnd(g, new Random(1), GameDate.Start);
        me.PayMonth(1, 1312);   // 60 gold pays one of two
        Assert.Single(g.Roster);
        Assert.False(g.IsDissolved);
    }

    [Fact]
    public void Wounded_and_imprisoned_characters_still_count()
    {
        var a = GuildStateTests.Member("a", 5);
        var b = GuildStateTests.Member("b", 5);
        a.Agent.Status = CharacterStatus.Wounded(new GameDate(10));
        b.Agent.Status = CharacterStatus.Imprisoned(new GameDate(10));
        var g = new GuildState(100, new[] { a, b });
        g.RemoveCharacter("a");
        Assert.False(g.IsDissolved);
        g.RemoveCharacter("b");
        Assert.True(g.IsDissolved);
    }

    [Fact]
    public void A_roster_that_starts_empty_is_not_dissolved()
    {
        Assert.False(new GuildState(100).IsDissolved);
        Assert.False(new GuildState(100, Array.Empty<GuildMember>()).IsDissolved);
    }

    [Fact]
    public void Removing_an_unknown_id_from_an_empty_roster_does_not_dissolve()
    {
        var g = new GuildState(100);
        Assert.False(g.RemoveCharacter("nobody"));
        Assert.False(g.IsDissolved);
    }

    [Fact]
    public void An_initially_empty_roster_dissolves_after_a_hire_and_a_removal()
    {
        var g = new GuildState(100);
        Assert.True(g.TryHire(Candidate(), "h1").Hired);
        Assert.False(g.IsDissolved);
        g.RemoveCharacter("h1");
        Assert.True(g.IsDissolved);
    }

    [Fact]
    public void The_Dissolved_event_fires_once()
    {
        var g = new GuildState(0, new[] { GuildStateTests.Member("a", 50), GuildStateTests.Member("b", 50) });
        int fired = 0;
        bool dissolvedWhenRaised = false;
        g.Dissolved += () => { fired++; dissolvedWhenRaised = g.IsDissolved; };
        g.RemoveCharacter("a");
        Assert.Equal(0, fired);
        g.RemoveCharacter("b");
        Assert.Equal(1, fired);
        Assert.True(dissolvedWhenRaised);
        g.RemoveCharacter("b");   // already gone
        new MonthEnd(g, new Random(1), GameDate.Start).PayMonth(1, 1312);
        Assert.Equal(1, fired);
    }

    [Fact]
    public void Hiring_is_impossible_after_dissolution()
    {
        var g = new GuildState(1000, new[] { GuildStateTests.Member("a", 50) });
        g.RemoveCharacter("a");
        var res = g.TryHire(Candidate(10), "h1");
        Assert.False(res.Hired);
        Assert.Equal(HireOutcome.GameOver, res.Outcome);
        Assert.Null(res.Member);
        Assert.Equal(1000, g.Gold);
        Assert.Empty(g.Roster);
        Assert.True(g.IsDissolved);
    }

    [Fact]
    public void No_month_end_processing_after_dissolution()
    {
        var g = new GuildState(0, new[] { GuildStateTests.Member("a", 50) });
        var me = new MonthEnd(g, new Random(1), GameDate.Start);
        var paid = new List<MonthEndResult>();
        me.MonthPaid += paid.Add;
        // 1 January to 1 April in one step: January ends (drops the last one), February and March end do not run.
        var results = me.OnDayAdvanced(new GameDate(GameDate.Start.DaysSinceStart + 91));
        Assert.Single(results);
        Assert.Single(paid);
        Assert.True(g.IsDissolved);
        Assert.Empty(me.OnDayAdvanced(new GameDate(GameDate.Start.DaysSinceStart + 150)));
    }

    [Fact]
    public void Running_missions_are_discarded_with_no_result_and_no_reward()
    {
        var def = MissionCatalogue.Default.Get("patrol");   // no skill requirements
        var who = GuildStateTests.Member("a", 50);
        var g = new GuildState(0, new[] { who });
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new Random(1), g);
        var district = new MissionDistrict("d", def.DistrictTypes.FirstOrDefault() ?? "Slums");
        // The dissolution is triggered by a removal that does not go through the runner (the DEBUG roster control does the same).
        var started = runner.Start(def, new[] { who.Agent }, district, GameDate.Start);
        Assert.True(started.Started, started.Reason);
        var finished = new List<MissionResult>();
        runner.MissionFinished += finished.Add;
        g.RemoveCharacter("a");
        Assert.Empty(runner.Active);
        Assert.Empty(runner.Advance(GameDate.Start.AddDays(def.DurationDays + 5)));
        Assert.Empty(finished);
        Assert.Equal(0, g.Gold);
        Assert.False(runner.Start(def, new[] { who.Agent }, district, GameDate.Start).Started);
    }

    [Fact]
    public void A_locked_time_state_is_paused_and_ignores_every_change()
    {
        var t = new TimeState();
        t.Set(TimeSpeed.Double);
        t.Lock();
        Assert.Equal(TimeSpeed.Paused, t.Speed);
        Assert.True(t.Locked);
        Assert.False(t.Set(TimeSpeed.Play));
        Assert.False(t.Set(TimeSpeed.Double));
        Assert.Equal(TimeSpeed.Paused, t.Speed);
        var clock = new GameClock(t);
        clock.Tick(1.0);
        Assert.Equal(GameDate.Start, clock.Date);
    }
}
