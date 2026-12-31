using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// Finding F-1 (docs/integration-tests/infamy.md): the world stopped after about 13 game months while the date advanced.
/// Root cause: the legacy MOCK start paired the live guild (six MOCK characters, the one the screens and the runner use) with a
/// generated world whose OWN player guild (four other characters) the rivals attacked. When those four died the world judged the
/// player Lost and set IsOver, so the runners, the month end and the rival planner stopped, while the live guild never dissolved, so the
/// UI showed no game over and kept the clock running. These tests pin the cause, the fix and the loud handler failure.
/// </summary>
public class WorldStallTests
{
    // ---- the cause, characterised ----

    [Fact]
    public void WhenTheWorldsPlayerGuildIsNotTheGuildPlayedWith_ItsLossStopsTheWorldButNotThePlayedGuild()
    {
        var game = PlannerFixtures.NewGame(3);
        var w = game.World;
        var state = new GameState(w);
        var playedWith = new GuildState(500, new[] { RivalFixtures.Member("x1"), RivalFixtures.Member("x2") });   // what the legacy start played with
        foreach (var m in w.Player.Characters.ToList()) w.Player.State!.RemoveCharacter(m.Id);   // rivals kill the world's own four
        Assert.Equal(GameOutcome.Lost, state.Outcome);
        Assert.True(w.IsOver);
        Assert.False(playedWith.IsDissolved);   // nobody told the played guild: no game over popover, the clock keeps running
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new Random(1), playedWith, w);
        Assert.Empty(runner.Advance(GameDate.Start.AddDays(1)));   // and the runner does nothing any more
    }

    // ---- the fix: the world judges the guild that is played ----

    [Fact]
    public void Generate_WithAPlayerGuild_UsesThatGuildAndChangesNothingElse()
    {
        var content = PlannerFixtures.ShippedContent();
        var settings = new NewGameSettings(3, "tor_caelis", 1240, 4, 7);
        var plain = new NewGameGenerator(settings, content).Generate();
        var mine = new GuildState(1240, new[] { RivalFixtures.Member("m1"), RivalFixtures.Member("m2") });
        var withMine = new NewGameGenerator(settings, content).Generate(mine);

        Assert.Same(mine, withMine.World.Player.State);
        Assert.Equal(new[] { "m1", "m2" }, withMine.World.Player.Characters.Select(c => c.Id));
        Assert.Equal(plain.World.Player.Headquarters!.DistrictId, withMine.World.Player.Headquarters!.DistrictId);
        Assert.Equal(plain.World.Player.Headquarters.DistrictId, mine.HomeDistrictId);
        Assert.All(mine.Roster, m => Assert.Equal(mine.HomeDistrictId, m.LocationDistrictId));
        // every rival and every hire candidate is exactly what the same seed gives without it
        Assert.Equal(plain.World.Rivals.Select(r => r.Id), withMine.World.Rivals.Select(r => r.Id));
        foreach (var (a, b) in plain.World.Rivals.Zip(withMine.World.Rivals))
        {
            Assert.Equal(a.Characters.Select(c => (c.Id, c.Name, c.Role)), b.Characters.Select(c => (c.Id, c.Name, c.Role)));
            Assert.Equal(a.Headquarters!.DistrictId, b.Headquarters!.DistrictId);
            Assert.Equal(a.Goal, b.Goal);
        }
        Assert.Equal(plain.Hires.Select(h => h.Name), withMine.Hires.Select(h => h.Name));
    }

    [Fact]
    public void WhenThePlayedGuildIsTheWorldsPlayer_ItsLossEndsTheGameAndDissolvesIt()
    {
        var mine = new GuildState(1240, new[] { RivalFixtures.Member("m1"), RivalFixtures.Member("m2") });
        var w = new NewGameGenerator(new NewGameSettings(3, "tor_caelis", 1240, 4, 7), PlannerFixtures.ShippedContent()).Generate(mine).World;
        var state = new GameState(w);
        bool dissolved = false;
        mine.Dissolved += () => dissolved = true;
        mine.RemoveCharacter("m1");
        mine.RemoveCharacter("m2");
        Assert.True(dissolved);
        Assert.Equal(GameOutcome.Lost, state.Outcome);
    }

    // ---- loud handler failures ----

    [Fact]
    public void AFailingDayHandler_IsReported_AndDoesNotStopTheOtherHandlers()
    {
        var clock = new GameClock();
        clock.Time.Set(TimeSpeed.Play);
        var ran = new List<string>();
        var failures = new List<(GameDate, Delegate, Exception)>();
        clock.HandlerFailed += (d, h, e) => failures.Add((d, h, e));
        clock.DayAdvanced += _ => ran.Add("first");
        clock.DayAdvanced += _ => throw new InvalidOperationException("boom");
        clock.DayAdvanced += _ => ran.Add("last");

        clock.Tick(1.0);
        clock.Tick(1.0);

        Assert.Equal(new[] { "first", "last", "first", "last" }, ran);   // the handler after the failing one still ran, on both days
        Assert.Equal(2, clock.HandlerFailures);
        Assert.Equal(2, failures.Count);
        Assert.IsType<InvalidOperationException>(failures[0].Item3);
        Assert.Contains("boom", failures[0].Item3.Message);
        Assert.NotNull(failures[0].Item3.StackTrace);   // the stack is kept for the log
        Assert.Equal(clock.Date, clock.LastHandlerFailure!.Value.Date);
        Assert.Equal(2, clock.Date.DaysSinceStart);   // the date kept advancing
    }

    [Fact]
    public void AFailingDayHandler_WithNoListener_DoesNotThrowOutOfTick()
    {
        var clock = new GameClock();
        clock.Time.Set(TimeSpeed.Play);
        clock.DayAdvanced += _ => throw new InvalidOperationException("boom");
        clock.Tick(1.0);
        Assert.Equal(1, clock.HandlerFailures);   // counted (and written to stderr), never silent
    }

    [Fact]
    public void AHealthyClock_ReportsNoFailures()
    {
        var clock = new GameClock();
        clock.Time.Set(TimeSpeed.Play);
        clock.DayAdvanced += _ => { };
        clock.Tick(1.0);
        Assert.Equal(0, clock.HandlerFailures);
        Assert.Null(clock.LastHandlerFailure);
    }

    // ---- soak: a long game keeps moving ----

    [Fact]
    public void ALongGame_KeepsAdvancing_WithNoHandlerFailure_OverSeveralSeeds()
    {
        var content = AggressionFixtures.Content();
        foreach (int seed in new[] { 1, 2, 3, 4, 5 })
        {
            int failures = -1, finished = 0, months = 0, planned = 0;
            GameDate last = GameDate.Start;
            var r = RivalSimulation.Run(content, new RivalSimOptions(seed, 3, 1826), setup: (w, planner, clock) =>
            {
                planner.MissionFinished += (_, _) => finished++;
                planner.MissionStarted += _ => planned++;
                clock.DayAdvanced += d => { if (d.Day == 1) months++; last = d; };
                // the failure count is read after the run through the clock captured here
                _clock = clock;
            });
            failures = _clock!.HandlerFailures;
            Assert.Equal(0, failures);
            Assert.Equal(r.EndDay, last.DaysSinceStart);   // the date reached the day the game ended on
            if (r.Outcome == GameOutcome.InProgress)
            {
                Assert.Equal(1826, r.EndDay);
                Assert.True(months >= 60);
                Assert.True(finished > 100 && planned > 100, $"seed {seed}: the rivals kept playing ({planned} started, {finished} finished)");
            }
        }
    }

    GameClock? _clock;
}
