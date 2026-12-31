using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;
using Xunit.Abstractions;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// Card "Rival debug view, month-end income card and simulation check": what the player may see of districts the rivals now change
/// (docs/features/city-map.md, rival-ai.md), the rivals on/off switch and the per-frame spreading of the planner. Values MOCK.
/// </summary>
public class RivalVisibilityTests
{
    readonly ITestOutputHelper _out;
    public RivalVisibilityTests(ITestOutputHelper output) => _out = output;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void SnapshotsTakenOnDayZero_ShowTheOldHolder_WhileARivalNowHoldsMore(int seed)
    {
        // Intel 1 everywhere on day 0 takes a snapshot of every district. The world is NOT refreshed afterwards (this run attaches no
        // snapshot refresh), so the snapshots stay what they were while 3 rivals play a year.
        var g = PlannerFixtures.NewGame(seed, 3);
        g.World.Player.State!.AddGold(100_000);   // An unattended player never hires, so the wages would eliminate them (no characters: control zeroed, holdings gone, game over); gold keeps them standing, as this test needs.
        var w = g.World;
        foreach (var d in w.Districts) w.RaiseIntel(d.Id, 1, GameDate.Start);
        // Rivals no longer know the whole map (owner 2026-12-30), and a Domination rival spends a year exploring; so that rivals take districts
        // within the year, as this test needs, they are given the map's intel here (the divergence rule itself is what is tested).
        foreach (var r in w.Rivals) foreach (var d in w.Districts) w.SetIntel(r.Id, d.Id, 5);
        var run = new PlannerFixtures.Run(w, seed: seed);
        run.Days(365);
        var diverged = new List<string>();
        foreach (var d in w.Districts)
        {
            var shown = WorldState.VisibleDistrictInfo(w, d);
            var truth = w.HolderOf(d.Id)?.Id;
            if (shown is DistrictVisibility.Known k && k.OwnerGuildId != truth) diverged.Add($"{d.Id}: shows {k.OwnerGuildId ?? "nobody"}, true holder {truth ?? "nobody"}");
        }
        _out.WriteLine($"seed {seed}: {diverged.Count} districts whose last known holder differs from the true one: {string.Join("; ", diverged)}");
        Assert.NotEmpty(diverged);
        // The player's own districts are always current.
        foreach (var d in w.Districts.Where(d => w.HolderOf(d.Id)?.IsPlayer == true))
            Assert.Equal(new DistrictVisibility.Known(w.Player.Id, w.ControlOf(w.Player.Id, d.Id), 0), WorldState.VisibleDistrictInfo(w, d));
    }

    [Fact]
    public void WithTheDailyRefreshOfTheRunningGame_AnIntelDistrictIsNeverOlderThanToday()
    {
        // The running game refreshes snapshots first on each day, then the rivals play: where the player has intel the picture is dated today.
        var w = PlannerFixtures.NewGame(3, 3).World;
        var clock = new GameClock(); clock.Time.Set(TimeSpeed.Play);
        w.Attach(clock);
        new RivalPlanner(w, MissionCatalogue.Default, DistrictIncomeTable.Default, new Random(3)).Attach(clock);
        foreach (var d in w.Districts) w.RaiseIntel(d.Id, 1, GameDate.Start);
        for (int day = 0; day < 200; day++)
        {
            clock.Tick(1.0);
            foreach (var d in w.Districts)
                Assert.Equal(0, Assert.IsType<DistrictVisibility.Known>(WorldState.VisibleDistrictInfo(w, d)).AgeDays);
        }
    }

    static (WorldState w, GuildRecord rival, string hq) PlayerWorld(int seed = 11)
    {
        var w = PlannerFixtures.NewGame(seed, 2).World;
        return (w, w.Rivals.First(), w.Player.Headquarters!.DistrictId);
    }

    [Fact]
    public void WhenARivalTakesThePlayersDistrict_WithNoIntelThere_TheMapShowsUnknownAtOnce()
    {
        var (w, rival, hq) = PlayerWorld();
        var d = w.Map.Find(hq)!;
        Assert.Equal(w.Player.Id, w.HolderOf(hq)?.Id);
        Assert.IsType<DistrictVisibility.Known>(WorldState.VisibleDistrictInfo(w, d));
        w.ChangeControl(rival.Id, hq, 100);
        Assert.Equal(rival.Id, w.HolderOf(hq)?.Id);
        Assert.Equal(0, w.IntelOf(hq));
        Assert.IsType<DistrictVisibility.Unknown>(WorldState.VisibleDistrictInfo(w, d));   // no clock tick in between: immediate
    }

    [Fact]
    public void WhenARivalTakesThePlayersDistrict_WithIntelThere_TheMapShowsTheNewHolderAtOnce_NotTheOldSnapshot()
    {
        var (w, rival, hq) = PlayerWorld();
        var d = w.Map.Find(hq)!;
        w.RaiseIntel(hq, 1, GameDate.Start);   // snapshot says: the player's
        Assert.Equal(w.Player.Id, w.SnapshotOf(hq)!.OwnerGuildId);
        w.ChangeControl(rival.Id, hq, 100);
        var shown = Assert.IsType<DistrictVisibility.Known>(WorldState.VisibleDistrictInfo(w, d));
        Assert.Equal(rival.Id, shown.OwnerGuildId);
        Assert.Equal(100, shown.Control);
        Assert.Equal(0, shown.AgeDays);
    }

    [Fact]
    public void ADistrictThePlayerLosesByLowControl_NoLongerShowsAsTheirs()
    {
        // Below the territory threshold nobody holds it: with intel it shows as nobody's, without it Unknown.
        var (w, _, hq) = PlayerWorld();
        var d = w.Map.Find(hq)!;
        w.SetControl(w.Player.Id, hq, w.Settings.ControlThreshold - 1);
        Assert.Null(w.HolderOf(hq));
        Assert.IsType<DistrictVisibility.Unknown>(WorldState.VisibleDistrictInfo(w, d));
        w.RaiseIntel(hq, 1, GameDate.Start);
        var shown = Assert.IsType<DistrictVisibility.Known>(WorldState.VisibleDistrictInfo(w, d));
        Assert.Null(shown.OwnerGuildId);
    }

    [Fact]
    public void ARivalTakingADistrict_ChangesWhatTheNextSnapshotRecords_NotWhatTheOldOneSays()
    {
        var (w, rival, _) = PlayerWorld();
        string other = w.Districts.First(x => w.HolderOf(x.Id) == null).Id;
        w.RaiseIntel(other, 1, GameDate.Start);
        Assert.Null(w.SnapshotOf(other)!.OwnerGuildId);
        w.ChangeControl(rival.Id, other, 100);
        Assert.Null(w.SnapshotOf(other)!.OwnerGuildId);              // the old snapshot is untouched
        w.RefreshSnapshots(GameDate.Start.AddDays(1));
        Assert.Equal(rival.Id, w.SnapshotOf(other)!.OwnerGuildId);   // the next refresh records the truth
    }

    [Fact]
    public void WhatThePlayerSeesOfADistrict_HasNoGoalAndNoMission()
    {
        // The only view the map and the action pane read is DistrictVisibility: owner, control, age.
        var props = typeof(DistrictVisibility.Known).GetProperties().Select(p => p.Name).Where(n => n != "EqualityContract").OrderBy(n => n).ToArray();
        Assert.Equal(new[] { "AgeDays", "Control", "OwnerGuildId" }, props);
        Assert.DoesNotContain(typeof(DistrictSnapshot).GetProperties(), p => p.Name.Contains("Goal") || p.Name.Contains("Mission"));
    }
}

public class RivalSwitchAndSpreadTests
{
    readonly ITestOutputHelper _out;
    public RivalSwitchAndSpreadTests(ITestOutputHelper output) => _out = output;

    [Fact]
    public void RivalsDefaultOn_AndOffTheyStartNothing_ButRunningMissionsFinish()
    {
        var g = PlannerFixtures.NewGame(8, 3);
        var run = new PlannerFixtures.Run(g.World, seed: 8);
        Assert.True(run.Planner.Enabled);
        run.Days(1);
        int startedDayOne = run.Started.Count;
        Assert.True(startedDayOne > 0);
        run.Planner.Enabled = false;
        run.Days(60);
        Assert.Equal(startedDayOne, run.Started.Count);   // nothing new in 60 days
        Assert.True(run.Finished.Count > 0);              // the day-one missions still resolved
        run.Planner.Enabled = true;
        run.Days(1);
        Assert.True(run.Started.Count > startedDayOne);   // back on: they plan again
    }

    static string Play(int seed, int rivals, bool spread, int days, out int maxPlansPerFrame)
    {
        var g = PlannerFixtures.NewGame(seed, rivals);
        g.World.Player.State!.AddGold(100_000);   // see SnapshotsTakenOnDayZero: the unattended player must stay standing
        var run = new PlannerFixtures.Run(g.World, seed: seed);
        run.Planner.SpreadPlanning = spread;
        run.Clock.Time.Set(TimeSpeed.Double);
        maxPlansPerFrame = 0;
        if (!spread)
        {
            for (int i = 0; i < days / 2; i++) run.Clock.Tick(1.0);
        }
        else
        {
            // A 60 Hz game loop: pump the queue first, tick the clock only when nothing is pending (what Main._Process does).
            while (run.Clock.Date.DaysSinceStart < days)
            {
                int ran = run.Planner.Pump(0);   // budget 0: exactly one rival plan per frame, the harshest spreading
                maxPlansPerFrame = Math.Max(maxPlansPerFrame, ran);
                if (run.Planner.PendingPlans > 0) continue;
                run.Clock.Tick(1.0 / 60);
            }
            run.Planner.Drain();
        }
        return PlannerFixtures.Hash(g.World, run.Planner) + "|" + run.Clock.Date.DaysSinceStart;
    }

    [Theory]
    [InlineData(1, 3)]
    [InlineData(2, 5)]
    [InlineData(3, 5)]
    [InlineData(4, 1)]
    public void SpreadingThePlanningOverFrames_GivesTheSameWorld_AsPlanningInsideTheClockEvent(int seed, int rivals)
    {
        string sync = Play(seed, rivals, false, 364, out _);
        string spread = Play(seed, rivals, true, 364, out int maxPlans);
        _out.WriteLine($"seed {seed}, {rivals} rivals: at most {maxPlans} rival plan per frame");
        Assert.Equal(sync, spread);
        Assert.Equal(1, maxPlans);
    }

    [Fact]
    public void ASecondDayArrivingBeforeThePumpFinished_DrainsTheFirstDayInOrder()
    {
        var g = PlannerFixtures.NewGame(6, 4);
        g.World.Player.State!.AddGold(100_000);   // the unattended player must stay standing (see SnapshotsTakenOnDayZero)
        var a = new PlannerFixtures.Run(g.World, seed: 6);
        a.Planner.SpreadPlanning = true;
        a.Clock.Time.Set(TimeSpeed.Double);
        for (int i = 0; i < 100; i++) a.Clock.Tick(1.0);   // two days per tick and nobody pumps
        a.Planner.Drain();
        var g2 = PlannerFixtures.NewGame(6, 4);
        g2.World.Player.State!.AddGold(100_000);
        var b = new PlannerFixtures.Run(g2.World, seed: 6);
        b.Clock.Time.Set(TimeSpeed.Double);
        for (int i = 0; i < 100; i++) b.Clock.Tick(1.0);
        Assert.Equal(PlannerFixtures.Hash(g2.World, b.Planner), PlannerFixtures.Hash(g.World, a.Planner));
    }

    [Fact]
    public void ThePlannerMeasuresItsOwnCost_PerDayAndPerFrame()
    {
        var g = PlannerFixtures.NewGame(11, 5);
        var run = new PlannerFixtures.Run(g.World);
        run.Planner.SpreadPlanning = true;
        run.Clock.Time.Set(TimeSpeed.Double);
        while (run.Clock.Date.DaysSinceStart < 120)
        {
            run.Planner.Pump(2000);
            if (run.Planner.PendingPlans > 0) continue;
            run.Clock.Tick(1.0 / 60);
        }
        run.Planner.Drain();
        _out.WriteLine($"5 rivals, 120 days spread: {run.Planner.DaysHandled} days handled, runners {run.Planner.MeanDayMicroseconds:F1} us per day, worst frame of planning {run.Planner.MaxPumpMicroseconds:F0} us");
        Assert.True(run.Planner.DaysHandled >= 119);
        Assert.True(run.Planner.MaxPumpMicroseconds > 0);
        Assert.True(run.Planner.MaxPumpMicroseconds < 100_000, "a frame of planning took more than 100 ms");
    }
}
