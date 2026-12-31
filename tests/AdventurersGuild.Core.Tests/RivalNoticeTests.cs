using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>A Random that always rolls the same: NextDouble is <c>roll</c> (times 100 against the chance), Next(n) is the score (capped below n). For long runs of missions.</summary>
sealed class ConstRandom : Random
{
    readonly double _roll;
    readonly int _score;
    public ConstRandom(double roll, int score) { _roll = roll; _score = score; }
    public static ConstRandom Win => new(0.0, 0);
    public static ConstRandom CleanGetaway => new(0.99, 100);
    public override double NextDouble() => _roll;
    public override int Next(int maxValue) => Math.Min(_score, maxValue - 1);
}

/// <summary>
/// Rival operation notices (owner 2026-12-30: levels 2 to 5 give notifications; "I would rather the notice come at completion. You always get a message
/// if it fails too (who and what)"), the Events log and the loss notices (docs/features/intel-levels.md).
/// </summary>
public class RivalOperationNoticeTests
{
    const string District = "market";
    static string Name(WorldState w) => w.Map.Find(District)!.Name;
    static MissionDef Patrol => Arena.Catalogue.Get("patrol");

    /// <summary>Rival "a" runs and completes a Patrol in the market. The player has the given intel there.</summary>
    static (WorldState w, GuildRecord p, GuildRecord a, GuildRecord b) RivalPatrol(int playerIntel, bool succeed = true)
    {
        var (w, p, a, b) = Arena.World();
        w.SetIntel(District, playerIntel);
        Arena.Finish(Arena.RunnerFor(w, a, succeed ? Arena.Wins() : Arena.Loses(100)), Patrol, Arena.Team(a, 1), Arena.In(w, District), null);
        return (w, p, a, b);
    }

    [Theory]
    [InlineData(2, "A rival operation took place in {0}.")]
    [InlineData(3, "A rival ran Patrol in {0}.")]
    [InlineData(4, "Alpha ran Patrol in {0}.")]
    [InlineData(5, "Alpha ran Patrol in {0}.")]
    public void ARivalCompletion_NotifiesThePlayerByLevel(int level, string text)
    {
        var (w, _, _, _) = RivalPatrol(level);
        var e = Assert.Single(w.Events.Entries);
        Assert.Equal(string.Format(text, Name(w)), e.Text);
        Assert.Equal(District, e.DistrictId);
        Assert.Equal(EventKind.RivalOperation, e.Kind);
        Assert.Equal(GameDate.Start.AddDays(Patrol.DurationDays), e.Date);
    }

    [Theory]
    [InlineData(2, false, false)]
    [InlineData(3, true, false)]
    [InlineData(4, true, true)]
    [InlineData(5, true, true)]
    public void TheEventPayload_CarriesOnlyWhatTheLevelReveals(int level, bool hasMission, bool hasGuild)
    {
        var (w, _, _, _) = Arena.World();
        w.SetIntel(District, level);
        var raised = new List<RivalOperationEvent>();
        w.Notifier.Raised += raised.Add;
        Arena.Finish(Arena.RunnerFor(w, w.FindGuild("a")!, Arena.Wins()), Patrol, Arena.Team(w.FindGuild("a")!, 1), Arena.In(w, District), null);
        var e = Assert.Single(raised);
        Assert.Equal("player", e.RecipientGuildId);
        Assert.Equal(District, e.DistrictId);
        Assert.Equal(level, e.IntelLevel);
        Assert.False(e.Failed);
        Assert.Equal(hasMission ? "Patrol" : null, e.MissionName);
        Assert.Equal(hasGuild ? "a" : null, e.GuildId);
        Assert.Equal(hasGuild ? "Alpha" : null, e.GuildName);
        if (!hasMission) Assert.DoesNotContain("Patrol", e.Text);
        if (!hasGuild) Assert.DoesNotContain("Alpha", e.Text);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void NoNoticeAtLevel0Or1_ForASuccess(int level)
    {
        var (w, _, _, _) = RivalPatrol(level);
        Assert.Empty(w.Events.Entries);
    }

    [Fact]
    public void NothingIsRaisedWhenAMissionStarts_OnlyWhenItCompletes()
    {
        var (w, _, a, _) = Arena.World();
        w.SetIntel(District, 5);
        var runner = Arena.RunnerFor(w, a, Arena.Wins());
        Assert.True(runner.Start(Patrol, Arena.Team(a, 1), Arena.In(w, District), GameDate.Start).Started);
        runner.Advance(GameDate.Start.AddDays(Patrol.DurationDays - 1));
        Assert.Empty(w.Events.Entries);
        runner.Advance(GameDate.Start.AddDays(Patrol.DurationDays));
        Assert.Single(w.Events.Entries);
    }

    [Fact]
    public void TheLevelThatCountsIsTheOneAtTheMomentOfCompletion()
    {
        var (w, _, a, _) = Arena.World();
        var runner = Arena.RunnerFor(w, a, Arena.Wins());
        Assert.True(runner.Start(Patrol, Arena.Team(a, 1), Arena.In(w, District), GameDate.Start).Started);
        w.SetIntel(District, 3);                                  // gained while the mission ran
        runner.Advance(GameDate.Start.AddDays(Patrol.DurationDays));
        Assert.Equal("A rival ran Patrol in " + Name(w) + ".", Assert.Single(w.Events.Entries).Text);

        var (w2, _, a2, _) = Arena.World();
        w2.SetIntel(District, 4);
        var runner2 = Arena.RunnerFor(w2, a2, Arena.Wins());
        Assert.True(runner2.Start(Patrol, Arena.Team(a2, 1), Arena.In(w2, District), GameDate.Start).Started);
        w2.SetIntel(District, 1);                                 // lost while it ran (LowerIntel-like)
        runner2.Advance(GameDate.Start.AddDays(Patrol.DurationDays));
        Assert.Empty(w2.Events.Entries);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void AFailure_AlwaysNotifiesWhoAndWhat_AtAnyLevel_WithOneEntryOnly(int level)
    {
        var (w, _, _, _) = RivalPatrol(level, succeed: false);
        var e = Assert.Single(w.Events.Entries);
        Assert.Equal($"The Alpha failed Patrol in {Name(w)}.", e.Text);
        Assert.Equal(EventKind.RivalFailure, e.Kind);
        Assert.Equal(District, e.DistrictId);
    }

    [Fact]
    public void AFailureMessage_NamesNoOutcomeAndNoCharacter()
    {
        var (w, _, a, _) = Arena.World();
        var kills = ResolutionFixtures.AlwaysKills(Patrol);
        var raised = new List<RivalOperationEvent>();
        w.Notifier.Raised += raised.Add;
        Arena.Finish(Arena.RunnerFor(w, a, Arena.Loses(0, 0)), kills, Arena.Team(a, 2), Arena.In(w, District), null);   // a character is killed
        Assert.Equal(2, raised.Count);
        Assert.All(raised, e =>
        {
            Assert.True(e.Failed);
            Assert.Equal($"The Alpha failed Patrol in {Name(w)}.", e.Text);
            Assert.DoesNotContain("kill", e.Text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("A1", e.Text);
        });
    }

    [Fact]
    public void ACleanGetawayFailure_NotifiesToo()
    {
        var (w, _, _, _) = RivalPatrol(0, succeed: false);   // Loses(100): Clean Getaway on the Patrol table
        Assert.Single(w.Events.Entries);
    }

    [Fact]
    public void AGuildsOwnOperations_NeverNotifyIt_NotEvenItsFailures()
    {
        var (w, p, _, _) = Arena.World();
        w.SetIntel(District, 5);
        Arena.Finish(Arena.RunnerFor(w, p, Arena.Wins()), Patrol, Arena.Team(p, 1), Arena.In(w, District), null);
        Arena.Finish(Arena.RunnerFor(w, p, Arena.Loses(100)), Patrol, Arena.Team(p, 1), Arena.In(w, District), null);
        Assert.Empty(w.Events.Entries);
        // ... and a rival is not told of its own either.
        var (w2, _, a, _) = Arena.World();
        w2.SetIntel("a", District, 5);
        Arena.Finish(Arena.RunnerFor(w2, a, Arena.Wins()), Patrol, Arena.Team(a, 1), Arena.In(w2, District), null);
        Arena.Finish(Arena.RunnerFor(w2, a, Arena.Loses(100)), Patrol, Arena.Team(a, 1), Arena.In(w2, District), null);
        Assert.Empty(w2.Notifier.FeedOf("a"));
    }

    [Fact]
    public void EveryOtherGuildIsTold_ByItsOwnLevel_IncludingTheRivalsAboutThePlayer()
    {
        var (w, p, a, b) = Arena.World();
        w.SetIntel("a", District, 2);
        w.SetIntel("b", District, 4);
        Arena.Finish(Arena.RunnerFor(w, p, Arena.Wins()), Patrol, Arena.Team(p, 1), Arena.In(w, District), null);
        Assert.Equal("A rival operation took place in " + Name(w) + ".", Assert.Single(w.Notifier.FeedOf("a")).Text);
        Assert.Equal("You ran Patrol in " + Name(w) + ".", Assert.Single(w.Notifier.FeedOf("b")).Text);
        Assert.Empty(w.Events.Entries);   // the player's own result is not in the player's log
    }

    [Fact]
    public void ARivalLearnsOfAnotherGuildsFailureAnywhere_AtLevel0()
    {
        var (w, p, a, b) = Arena.World();
        Arena.Finish(Arena.RunnerFor(w, p, Arena.Loses(100)), Patrol, Arena.Team(p, 1), Arena.In(w, District), null);
        Assert.Equal($"The You failed Patrol in {Name(w)}.", Assert.Single(w.Notifier.FeedOf("a")).Text);
        Assert.Single(w.Notifier.FeedOf("b"));
    }

    [Fact]
    public void ARivalsFeed_IsInformationOnly_NotInThePlayersLog_AndKeepsTheLast100()
    {
        var (w, _, a, _) = Arena.World();
        var runner = Arena.RunnerFor(w, a, ConstRandom.CleanGetaway);
        for (int i = 0; i < 130; i++)
        {
            var day = new GameDate(i * 40);
            Assert.True(runner.Start(Patrol, Arena.Team(a, 1), Arena.In(w, District), day).Started);
            runner.Advance(day.AddDays(Patrol.DurationDays));
        }
        Assert.Equal(100, w.Notifier.FeedOf("b").Count);
        Assert.Equal(new GameDate(130 * 40 - 40).AddDays(Patrol.DurationDays), w.Notifier.FeedOf("b")[^1].On);
        Assert.Equal(new GameDate(30 * 40).AddDays(Patrol.DurationDays), w.Notifier.FeedOf("b")[0].On);
    }

    [Fact]
    public void SimultaneousOperations_EachNotify_InTheOrderTheyResolved()
    {
        var (w, _, a, b) = Arena.World();
        w.SetIntel(District, 4);
        w.SetIntel("docks", 3);
        var ra = Arena.RunnerFor(w, a, ConstRandom.Win);
        var rb = Arena.RunnerFor(w, b, ConstRandom.Win);
        Assert.True(ra.Start(Patrol, Arena.Team(a, 1), Arena.In(w, District), GameDate.Start).Started);
        Assert.True(rb.Start(Patrol, Arena.Team(b, 1), Arena.In(w, "docks"), GameDate.Start).Started);
        Assert.True(ra.Start(Patrol, a.Characters.Skip(1).Take(1).Select(c => c.Agent).ToList(), Arena.In(w, District), GameDate.Start).Started);
        var finish = GameDate.Start.AddDays(Patrol.DurationDays);
        ra.Advance(finish);
        rb.Advance(finish);
        Assert.Equal(new[]
        {
            "Alpha ran Patrol in " + Name(w) + ".",
            "Alpha ran Patrol in " + Name(w) + ".",
            "A rival ran Patrol in " + w.Map.Find("docks")!.Name + ".",
        }, w.Events.Entries.Select(e => e.Text));
        // Beta and Alpha are told of each other when their intel allows.
        Assert.Empty(w.Notifier.FeedOf("a"));
    }

    [Fact]
    public void ACancelledMission_RaisesNoNotice()
    {
        var (w, _, a, _) = Arena.World();
        w.SetIntel(District, 5);
        var runner = Arena.RunnerFor(w, a, Arena.Wins());
        Assert.True(runner.Start(Patrol, Arena.Team(a, 1), Arena.In(w, District), GameDate.Start).Started);
        a.State!.RemoveCharacter("a1");
        runner.Advance(GameDate.Start.AddDays(Patrol.DurationDays));
        Assert.Empty(w.Events.Entries);
    }

    [Fact]
    public void TheSameWorldAndRolls_GiveTheSameNoticesAndLog()
    {
        List<string> Run()
        {
            var w = WorldFixtures.NewWorld(21);
            foreach (var d in w.Districts) w.SetIntel(d.Id, 2 + d.Id.Length % 4);   // a spread of levels 2 to 5
            var planner = new RivalPlanner(w, MissionCatalogue.Default, DistrictIncomeTable.Default, new Random(21));
            for (int day = 0; day < 200; day++) planner.OnDayAdvanced(new GameDate(day));
            var all = w.Events.Entries.Select(e => $"{e.Date.DaysSinceStart}|{e.Kind}|{e.DistrictId}|{e.Text}").ToList();
            foreach (var r in w.Rivals) all.AddRange(planner.NoticesFor(r.Id).Select(e => $"{r.Id}|{e.On.DaysSinceStart}|{e.Text}"));
            return all;
        }
        var first = Run();
        Assert.NotEmpty(first);
        Assert.Equal(first, Run());
    }

    [Fact]
    public void TheRivalPlannersMissions_FeedThePlayersLogThroughTheSameNotifier()
    {
        var w = WorldFixtures.NewWorld(4);
        foreach (var d in w.Districts) w.SetIntel(d.Id, 4);
        var planner = new RivalPlanner(w, MissionCatalogue.Default, DistrictIncomeTable.Default, new Random(4));
        for (int day = 0; day < 120; day++) planner.OnDayAdvanced(new GameDate(day));
        Assert.NotEmpty(w.Events.Entries);
        Assert.All(w.Events.Entries, e => Assert.True(e.Kind is EventKind.RivalOperation or EventKind.RivalFailure));
        Assert.All(w.Events.Entries, e => Assert.Contains(w.Map.Find(e.DistrictId!)!.Name, e.Text));
    }
}

/// <summary>The Events log: a ring buffer of the last 100 entries.</summary>
public class EventLogTests
{
    static EventEntry Entry(int i) => new(new GameDate(i), "event " + i, "market", EventKind.RivalOperation);

    [Fact]
    public void TheCapacityIs100_AndTheOldestIsDroppedFirst()
    {
        var log = new EventLog();
        Assert.Equal(100, log.Capacity);
        for (int i = 0; i < 100; i++) log.Add(Entry(i));
        Assert.Equal(100, log.Count);
        Assert.Equal("event 0", log.Entries[0].Text);
        log.Add(Entry(100));
        Assert.Equal(100, log.Count);
        Assert.Equal("event 1", log.Entries[0].Text);
        Assert.Equal("event 100", log.Entries[^1].Text);
        Assert.Equal("event 100", log.Latest!.Text);
    }

    [Fact]
    public void After250Entries_TheLast100AreKept_InOrder()
    {
        var log = new EventLog();
        for (int i = 0; i < 250; i++) log.Add(Entry(i));
        Assert.Equal(100, log.Count);
        Assert.Equal(250, log.TotalAdded);
        Assert.Equal(Enumerable.Range(150, 100).Select(i => "event " + i), log.Entries.Select(e => e.Text));
    }

    [Fact]
    public void EachEntryHasADate_AText_ADistrictAndAKind_AndAddedIsRaised()
    {
        var log = new EventLog(3);
        var seen = new List<EventEntry>();
        log.Added += seen.Add;
        var e = new EventEntry(new GameDate(7), "text", "docks", EventKind.HoldingLost);
        log.Add(e);
        Assert.Same(e, Assert.Single(seen));
        Assert.Equal((new GameDate(7), "text", "docks", EventKind.HoldingLost), (e.Date, e.Text, e.DistrictId, e.Kind));
        Assert.Empty(new EventLog().Entries);
        Assert.Null(new EventLog().Latest);
        Assert.Throws<ArgumentOutOfRangeException>(() => new EventLog(0));
    }

    [Fact]
    public void ThePlayersWorldLog_HoldsOnlyTheLast100Notices()
    {
        var (w, _, a, _) = Arena.World();
        w.SetIntel("market", 4);
        var runner = Arena.RunnerFor(w, a, ConstRandom.Win);
        var patrol = Arena.Catalogue.Get("patrol");
        for (int i = 0; i < 140; i++)
        {
            var day = new GameDate(i * 30);
            Assert.True(runner.Start(patrol, Arena.Team(a, 1), Arena.In(w, "market"), day).Started);
            runner.Advance(day.AddDays(patrol.DurationDays));
        }
        Assert.Equal(100, w.Events.Count);
        Assert.Equal(140, w.Events.TotalAdded);
        Assert.Equal(new GameDate(40 * 30).AddDays(patrol.DurationDays), w.Events.Entries[0].Date);
    }
}

/// <summary>The player's own loss notices: a rival destroyed a holding or killed a character (earlier decision, docs/features/missions.md).</summary>
public class LossNoticeTests
{
    [Fact]
    public void ARivalRootOut_OfThePlayersHolding_IsInThePlayersLog()
    {
        var (w, p, a, _) = Arena.World();
        w.AddHolding("player", new Holding("player_storehouse", Holding.StorehouseKind, "Storehouse", Arena.PlayerDistrict));
        w.SetIntel("a", Arena.PlayerDistrict, 5);
        Arena.Finish(Arena.RunnerFor(w, a, Arena.Wins()), Arena.RootOut, Arena.Team(a, 3), Arena.In(w, Arena.PlayerDistrict), new MissionTarget("player", "player_storehouse"));
        var lost = Assert.Single(w.Events.Entries, e => e.Kind == EventKind.HoldingLost);
        Assert.Equal($"The Alpha destroyed your Storehouse in {w.Map.Find(Arena.PlayerDistrict)!.Name}.", lost.Text);
        Assert.Equal(Arena.PlayerDistrict, lost.DistrictId);
        // The stone loss card's sentence (card "Victory and holdings-loss popovers"; chosen, owner may change).
        Assert.Equal($"Your Storehouse in {w.Map.Find(Arena.PlayerDistrict)!.Name} was destroyed", lost.CardText);
        Assert.Equal(new[] { "player_hq" }, p.Holdings.Select(h => h.Id));
    }

    [Fact]
    public void ARivalCallInHit_OnAPlayerCharacter_IsInThePlayersLog_AndThatCharacterLeaves()
    {
        var (w, p, a, _) = Arena.World();
        w.SetIntel("a", Arena.PlayerDistrict, 5);
        Arena.Finish(Arena.RunnerFor(w, a, Arena.Wins()), Arena.CallInHit, Arena.Team(a, 1), Arena.In(w, Arena.PlayerDistrict), new MissionTarget("player", null, "p2"));
        var lost = Assert.Single(w.Events.Entries, e => e.Kind == EventKind.CharacterLost);
        Assert.Equal($"The Alpha killed P2 in {w.Map.Find(Arena.PlayerDistrict)!.Name}.", lost.Text);
        Assert.Equal("P2 was killed by Alpha", lost.CardText);
        Assert.Equal(new[] { "p1", "p3" }, p.Characters.Select(c => c.Id));
    }

    [Fact]
    public void ThePlayersOwnSuccess_OrARivalLosingSomething_IsNotInThePlayersLog()
    {
        var (w, p, _, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 5);
        Arena.Finish(Arena.RunnerFor(w, p, Arena.Wins()), Arena.CallInHit, Arena.Team(p, 1), Arena.In(w, Arena.ADistrict), new MissionTarget("a", null, "a1"));
        Assert.Empty(w.Events.Entries);
    }

    [Fact]
    public void AFailedRivalHit_IsOnlyAFailureNotice_NoLossNotice()
    {
        var (w, _, a, _) = Arena.World();
        w.SetIntel("a", Arena.PlayerDistrict, 5);
        Arena.Finish(Arena.RunnerFor(w, a, Arena.Loses(100)), Arena.CallInHit, Arena.Team(a, 1), Arena.In(w, Arena.PlayerDistrict), new MissionTarget("player", null, "p1"));
        var e = Assert.Single(w.Events.Entries);
        Assert.Equal(EventKind.RivalFailure, e.Kind);
    }
}

/// <summary>Targets from the level 5 IntelView (supersedes the first target rules; docs/features/mission-resolution.md).</summary>
public class IntelTargetTests
{
    [Fact]
    public void RootOut_AtIntel4ShowsNoHoldings_AtIntel5ItShowsThem()
    {
        var (w, _, _, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 4);
        Assert.Empty(MissionTargets.Valid(w, "player", Arena.RootOut, Arena.ADistrict));
        w.SetIntel(Arena.ADistrict, 5);
        Assert.Equal(new[] { new MissionTarget("a", "a_hq") }, MissionTargets.Valid(w, "player", Arena.RootOut, Arena.ADistrict));
        Assert.Equal(MissionTargets.NeedIntelHere, MissionTargets.NoTargetReason(w, "player", Arena.BDistrict));
        Assert.Equal("Need intel 5 here", MissionTargets.NeedIntelHere);
    }

    [Fact]
    public void ACharacterWhoMovesAway_IsNoLongerATarget_AndIsOneWhereTheyWent()
    {
        var (w, _, a, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 5);
        w.SetIntel("market", 5);
        Assert.Equal(new[] { "a1", "a2", "a3" }, MissionTargets.Valid(w, "player", Arena.CallInHit, Arena.ADistrict).Select(t => t.CharacterId));
        Assert.True(Arena.RunnerFor(w, a, Arena.Wins()).Start(Arena.Catalogue.Get("patrol"), Arena.Team(a, 1), Arena.In(w, "market"), GameDate.Start).Started);
        Assert.Equal(new[] { "a2", "a3" }, MissionTargets.Valid(w, "player", Arena.CallInHit, Arena.ADistrict).Select(t => t.CharacterId));
        Assert.Equal(new[] { "a1" }, MissionTargets.Valid(w, "player", Arena.CallInHit, "market").Select(t => t.CharacterId));
    }

    [Fact]
    public void ATargetThatMovedAwayBeforeTheMissionEnds_IsStillKilled_BecauseTheHitNamesThatCharacter()
    {
        var (w, p, a, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 5);
        var hit = Arena.RunnerFor(w, p, Arena.Wins());
        Assert.True(hit.Start(Arena.CallInHit, Arena.Team(p, 1), Arena.In(w, Arena.ADistrict), GameDate.Start, new MissionTarget("a", null, "a1")).Started);
        Assert.True(Arena.RunnerFor(w, a, Arena.Wins()).Start(Arena.Catalogue.Get("patrol"), Arena.Team(a, 1), Arena.In(w, "market"), GameDate.Start).Started);
        var res = Assert.Single(hit.Advance(GameDate.Start.AddDays(Arena.CallInHit.DurationDays)));
        Assert.Equal("A1", res.KilledCharacter);
        Assert.Equal(new[] { "a2", "a3" }, a.Characters.Select(c => c.Id));
    }

    [Fact]
    public void KillingTheLastCharacterOfAGuild_EliminatesIt_AndTheGuildsLocationsAreGone()
    {
        var (w, p, _, b) = Arena.World();
        w.SetIntel(Arena.BDistrict, 5);
        var res = Arena.Finish(Arena.RunnerFor(w, p, Arena.Wins()), Arena.CallInHit, Arena.Team(p, 1), Arena.In(w, Arena.BDistrict), new MissionTarget("b", null, "b1"));
        Assert.Equal(new[] { "b" }, res.EliminatedGuildIds);
        Assert.False(b.IsStanding);
        Assert.Empty(MissionTargets.Valid(w, "player", Arena.RootOut, Arena.BDistrict));
    }

    [Fact]
    public void TheActingGuildsOwnHoldingsAndCharacters_AreNeverTargets_ForRivalsEither()
    {
        var (w, _, _, _) = Arena.World();
        w.SetIntel(Arena.PlayerDistrict, 5);
        w.SetIntel("a", Arena.ADistrict, 5);
        Assert.Empty(MissionTargets.Valid(w, "player", Arena.RootOut, Arena.PlayerDistrict));
        Assert.Empty(MissionTargets.Valid(w, "player", Arena.CallInHit, Arena.PlayerDistrict));
        Assert.Empty(MissionTargets.Valid(w, "a", Arena.RootOut, Arena.ADistrict));
        Assert.Empty(MissionTargets.Valid(w, "a", Arena.CallInHit, Arena.ADistrict));
    }

    [Fact]
    public void ARivalUsesTheSameRules_NeedsItsOwnIntel5_ListsPlayerCharactersAndHoldings()
    {
        var (w, _, _, _) = Arena.World();
        w.SetIntel("a", Arena.PlayerDistrict, 4);
        Assert.Empty(MissionTargets.Valid(w, "a", Arena.RootOut, Arena.PlayerDistrict));
        Assert.Empty(MissionTargets.Valid(w, "a", Arena.CallInHit, Arena.PlayerDistrict));
        w.SetIntel("a", Arena.PlayerDistrict, 5);
        Assert.Equal(new[] { new MissionTarget("player", "player_hq") }, MissionTargets.Valid(w, "a", Arena.RootOut, Arena.PlayerDistrict));
        Assert.Equal(3, MissionTargets.Valid(w, "a", Arena.CallInHit, Arena.PlayerDistrict).Count);
    }

    [Fact]
    public void BelowIntel5_StartIsRefused_NeedIntel5Here_AndAt5WithNoTarget_NoTargetHere()
    {
        var (w, p, _, _) = Arena.World();
        var runner = Arena.RunnerFor(w, p, Arena.Wins());
        var d = Arena.In(w, Arena.ADistrict);
        w.SetIntel(Arena.ADistrict, 4);
        Assert.Equal("Need intel 5 here", runner.Start(Arena.CallInHit, Arena.Team(p, 1), d, GameDate.Start, new MissionTarget("a", null, "a1")).Reason);
        w.SetIntel("market", 5);
        Assert.Equal("No target here", runner.Start(Arena.CallInHit, Arena.Team(p, 1), Arena.In(w, "market"), GameDate.Start, new MissionTarget("a", null, "a1")).Reason);
    }
}
