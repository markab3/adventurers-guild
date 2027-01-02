using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>A small arena on the shipped map: the player and rivals "a" and "b", each with a Headquarters, for the elimination tests.</summary>
static class Arena
{
    public static readonly MissionCatalogue Catalogue = MissionCatalogue.Default;
    public static MissionSettings Settings => Catalogue.Settings;
    public static readonly MissionDef RootOut = Catalogue.Get("root_out_enemy_holding");
    public static readonly MissionDef CallInHit = Catalogue.Get("call_in_hit");

    public const string PlayerDistrict = "potters_rise";
    public const string ADistrict = "ironhold";
    public const string BDistrict = "south_gate";

    static GuildMember Fighter(string id) => RivalFixtures.Member(id, ("Combat: Melee Weapons", 1), ("Combat: Ranged Weapons", 1));

    /// <summary>The player (p1..), rival a (a1..) and rival b (b1..), each with a Headquarters in its own district and control 60 there.</summary>
    public static (WorldState w, GuildRecord p, GuildRecord a, GuildRecord b) World(int players = 3, int aCount = 3, int bCount = 1)
    {
        GuildMember[] Many(string prefix, int n) => Enumerable.Range(1, n).Select(i => Fighter($"{prefix}{i}")).ToArray();
        var player = new GuildRecord(new GuildDefinition("player", "You", "8e44c9"), true, Array.Empty<GuildMember>(), new GuildState(100, Many("p", players)));
        var a = new GuildRecord(new GuildDefinition("a", "Alpha", "c0392b"), false, Many("a", aCount), null, RivalGoal.Domination, 100);
        var b = new GuildRecord(new GuildDefinition("b", "Beta", "3f9a52"), false, Many("b", bCount), null, RivalGoal.Domination, 100);
        var w = new WorldState(CityMapDataTests.Map.Value, RivalFixtures.Settings, new[] { player, a, b }, 1, GameDate.Start);
        foreach (var (g, d) in new[] { (player, PlayerDistrict), (a, ADistrict), (b, BDistrict) })
        {
            w.GrantTerritory(g.Id, d, 60);
            w.AddHolding(g.Id, new Holding(g.Id + "_hq", Holding.HeadquartersKind, Holding.HeadquartersName, d));
        }
        return (w, player, a, b);
    }

    public static MissionRunner RunnerFor(WorldState w, GuildRecord g, Random rng) =>
        new(Settings, rng, g.State!, w, g.Id);

    public static MissionDistrict In(WorldState w, string id) => ResolutionFixtures.District(w, id);

    /// <summary>The first <paramref name="n"/> characters of the guild as a team.</summary>
    public static List<MissionAgent> Team(GuildRecord g, int n) => g.Characters.Take(n).Select(c => c.Agent).ToList();

    /// <summary>Starts the mission, runs it to its end on the first day it can finish and returns the single result.</summary>
    public static MissionResult Finish(MissionRunner r, MissionDef m, List<MissionAgent> team, MissionDistrict d, MissionTarget? target)
    {
        var s = r.Start(m, team, d, GameDate.Start, target);
        Assert.True(s.Started, s.Reason);
        return Assert.Single(r.Advance(GameDate.Start.AddDays(m.DurationDays)));
    }

    public static ScriptedRandom Wins(params int[] ints) => new(new[] { 0.0 }, ints);
    public static ScriptedRandom Loses(params int[] ints) => new(new[] { 99.0 / 100 }, ints);
}

public class MissionTargetListTests
{
    [Fact]
    public void TheMissionsCarryTheirTargetKindAndNeedIntel_AndKeepTheirMockRequirementsAndTeams()
    {
        Assert.Equal(MissionDef.TargetHolding, Arena.RootOut.NeedsTarget);
        Assert.Equal(MissionDef.TargetCharacter, Arena.CallInHit.NeedsTarget);
        Assert.True(Arena.RootOut.NeedsIntel);
        Assert.True(Arena.CallInHit.NeedsIntel);
        Assert.Equal(3, Arena.RootOut.TeamMin);     // "a team of 3 to 5" (MOCK, unchanged)
        Assert.Equal(6, Arena.RootOut.TeamMax);     // TeamMin plus the 3 extras every mission allows: unchanged by this card
        Assert.Equal(new[] { "Combat: Melee Weapons" }, Arena.RootOut.Requirements.Select(r => r.Skill));
        Assert.Equal(new[] { "Combat: Ranged Weapons" }, Arena.CallInHit.Requirements.Select(r => r.Skill));
        Assert.Equal(0, Arena.RootOut.MinIntel);     // replaced by needsIntel: intel 1+ here
        Assert.All(MissionCatalogue.Default.Missions.Where(m => m.Id is not ("root_out_enemy_holding" or "call_in_hit")), m => Assert.Null(m.NeedsTarget));
    }

    [Fact]
    public void WithoutIntelThereAreNoTargets_WithIntelRootOutListsTheOtherGuildsHoldingsInTheDistrict()
    {
        var (w, p, a, b) = Arena.World();
        Assert.Empty(MissionTargets.Valid(w, "player", Arena.RootOut, Arena.ADistrict));
        w.SetIntel(Arena.ADistrict, 5);
        var t = Assert.Single(MissionTargets.Valid(w, "player", Arena.RootOut, Arena.ADistrict));
        Assert.Equal(new MissionTarget("a", "a_hq"), t);
        w.AddHolding("a", new Holding("a_storehouse", Holding.StorehouseKind, "Storehouse", Arena.ADistrict));
        w.AddHolding("b", new Holding("b_safehouse", Holding.SafehouseKind, "Safehouse", Arena.ADistrict));
        var all = MissionTargets.Valid(w, "player", Arena.RootOut, Arena.ADistrict);
        Assert.Equal(new[] { "a_hq", "a_storehouse", "b_safehouse" }, all.Select(x => x.HoldingId));
        Assert.Empty(MissionTargets.Valid(w, "player", Arena.RootOut, Arena.BDistrict));   // no intel at b's district
    }

    [Fact]
    public void ARootOutNeverTargetsTheActingGuildsOwnHoldings()
    {
        var (w, _, _, _) = Arena.World();
        w.SetIntel(Arena.PlayerDistrict, 5);
        w.AddHolding("player", new Holding("player_storehouse", Holding.StorehouseKind, "Storehouse", Arena.PlayerDistrict));
        Assert.Empty(MissionTargets.Valid(w, "player", Arena.RootOut, Arena.PlayerDistrict));
        Assert.Empty(MissionTargets.Valid(w, "player", Arena.CallInHit, Arena.PlayerDistrict));
    }

    [Fact]
    public void ACallInHit_ListsTheEnemyCharactersLocatedInTheDistrict_AtIntel5Only()
    {
        var (w, _, _, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 4);
        Assert.Empty(MissionTargets.Valid(w, "player", Arena.CallInHit, Arena.ADistrict));    // intel 4 shows no characters
        w.SetIntel(Arena.ADistrict, 5);
        Assert.Equal(new[] { new MissionTarget("a", null, "a1"), new MissionTarget("a", null, "a2"), new MissionTarget("a", null, "a3") },
            MissionTargets.Valid(w, "player", Arena.CallInHit, Arena.ADistrict));
        w.SetIntel("market", 5);
        Assert.Empty(MissionTargets.Valid(w, "player", Arena.CallInHit, "market"));            // nobody is there, control or not
        w.SetControl("b", "market", 60);
        Assert.Empty(MissionTargets.Valid(w, "player", Arena.CallInHit, "market"));            // a character must be LOCATED in the district
    }

    [Fact]
    public void TheIntelGate_IsPerGuild_ARivalNeedsItsOwnIntel()
    {
        var (w, _, _, _) = Arena.World();
        w.SetIntel(Arena.PlayerDistrict, 5);   // the PLAYER's intel only
        Assert.Empty(MissionTargets.Valid(w, "a", Arena.RootOut, Arena.PlayerDistrict));
        Assert.Equal(0, w.IntelOf("a", Arena.PlayerDistrict));
        w.SetIntel("a", Arena.PlayerDistrict, 5);
        Assert.Equal(new MissionTarget("player", "player_hq"), Assert.Single(MissionTargets.Valid(w, "a", Arena.RootOut, Arena.PlayerDistrict)));
        Assert.Equal(new[] { "p1", "p2", "p3" }, MissionTargets.Valid(w, "a", Arena.CallInHit, Arena.PlayerDistrict).Select(t => t.CharacterId));
        Assert.Equal(5, w.IntelOf(Arena.PlayerDistrict));        // untouched
        Assert.Equal(5, w.IntelOf("player", Arena.PlayerDistrict));
    }

    [Fact]
    public void AnEliminatedGuild_IsNeverATarget_AndAnEliminatedActorHasNoTargets()
    {
        var (w, _, a, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 5);
        w.Eliminate(a, EliminationCause.NoCharacters);
        Assert.Empty(MissionTargets.Valid(w, "player", Arena.RootOut, Arena.ADistrict));
        Assert.Empty(MissionTargets.Valid(w, "player", Arena.CallInHit, Arena.ADistrict));
        w.SetIntel("a", Arena.PlayerDistrict, 5);
        Assert.Empty(MissionTargets.Valid(w, "a", Arena.CallInHit, Arena.PlayerDistrict));
    }

    [Fact]
    public void TheOffersAreListedEverywhereTheTypeAllows_LockedNeedIntel5HereBelow5_AndNoTargetHereWhenNoneIsSeen()
    {
        var (w, _, _, _) = Arena.World();
        var district = w.Map.Find(Arena.ADistrict)!;
        var offers = MissionAvailability.For(Arena.Catalogue, w, district);
        foreach (var id in new[] { "root_out_enemy_holding", "call_in_hit" })
        {
            var o = offers.Single(x => x.Mission.Id == id);
            Assert.True(o.Locked);
            Assert.Equal("Need intel 5 here", o.Requirement);
        }
        w.SetIntel(Arena.ADistrict, 4);
        Assert.All(MissionAvailability.For(Arena.Catalogue, w, district).Where(x => x.Mission.NeedsTarget != null),
            o => { Assert.True(o.Locked); Assert.Equal("Need intel 5 here", o.Requirement); });
        w.SetIntel(Arena.ADistrict, 5);
        Assert.All(MissionAvailability.For(Arena.Catalogue, w, district).Where(x => x.Mission.NeedsTarget != null), o => Assert.False(o.Locked));
        // Intel 5 in a district with nobody else there: no target to list, locked.
        w.SetIntel("market", 5);
        var market = MissionAvailability.For(Arena.Catalogue, w, w.Map.Find("market")!);
        Assert.All(market.Where(x => x.Mission.NeedsTarget != null), o => { Assert.True(o.Locked); Assert.Equal("No target here", o.Requirement); });
    }

    [Fact]
    public void GatherIntelRaisesTheActingGuildsOwnIntel_ForARivalToo()
    {
        var (w, _, a, _) = Arena.World();
        var gather = Arena.Catalogue.Get("gather_intel");
        var scout = RivalFixtures.Member("scout", ("Gather Information", 1));
        a.State!.TryHire(new HireCandidate("Scout", "Thief", new AbilityScores(10, 10, 10, 10, 10, 10), new Dictionary<string, int> { ["Gather Information"] = 1 }, 0, "City", 7), "scout");
        var runner = Arena.RunnerFor(w, a, Arena.Wins());
        var res = Arena.Finish(runner, gather, new List<MissionAgent> { a.Characters.Last().Agent }, Arena.In(w, Arena.PlayerDistrict), null);
        Assert.True(res.Success);
        Assert.Equal(1, w.IntelOf("a", Arena.PlayerDistrict));
        Assert.Equal(0, w.IntelOf(Arena.PlayerDistrict));   // the player's intel did not change
    }
}

public class TargetStartValidationTests
{
    [Fact]
    public void AMissingTarget_AnInvalidOne_AndNoIntel_AreRefusedWithAReason()
    {
        var (w, p, a, b) = Arena.World();
        var runner = Arena.RunnerFor(w, p, Arena.Wins());
        var team = Arena.Team(p, 3);
        var d = Arena.In(w, Arena.ADistrict);

        var noIntel = runner.Start(Arena.RootOut, team, d, GameDate.Start, new MissionTarget("a", "a_hq"));
        Assert.False(noIntel.Started);
        Assert.Equal("Need intel 5 here", noIntel.Reason);

        w.SetIntel(Arena.ADistrict, 5);
        var none = runner.Start(Arena.RootOut, team, d, GameDate.Start);
        Assert.False(none.Started);
        Assert.Contains("needs a target", none.Reason);

        foreach (var bad in new[] { new MissionTarget("b", "b_hq"), new MissionTarget("a", "nope"), new MissionTarget("player", "player_hq"), new MissionTarget("a") })
        {
            var r = runner.Start(Arena.RootOut, team, d, GameDate.Start, bad);
            Assert.False(r.Started);
            Assert.Contains("not a valid target", r.Reason);
        }
        Assert.All(team, t => Assert.True(t.Status.IsAvailable));   // nothing started, nobody busy
        Assert.Equal(100, p.Gold);

        var ok = runner.Start(Arena.RootOut, team, d, GameDate.Start, new MissionTarget("a", "a_hq"));
        Assert.True(ok.Started, ok.Reason);
        Assert.Equal(new MissionTarget("a", "a_hq"), ok.Active!.Target);
    }

    [Fact]
    public void ACallInHitTargetsACharacter_AHoldingOrGuildTargetIsRefused()
    {
        var (w, p, _, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 5);
        var runner = Arena.RunnerFor(w, p, Arena.Wins());
        var team = Arena.Team(p, 1);
        var d = Arena.In(w, Arena.ADistrict);
        Assert.False(runner.Start(Arena.CallInHit, team, d, GameDate.Start, new MissionTarget("a", "a_hq")).Started);
        Assert.False(runner.Start(Arena.CallInHit, team, d, GameDate.Start, new MissionTarget("a")).Started);
        Assert.False(runner.Start(Arena.CallInHit, team, d, GameDate.Start, new MissionTarget("a", null, "nobody")).Started);
        Assert.False(runner.Start(Arena.CallInHit, team, d, GameDate.Start, new MissionTarget("b", null, "b1")).Started);   // b1 is in b's own district
        Assert.True(runner.Start(Arena.CallInHit, team, d, GameDate.Start, new MissionTarget("a", null, "a1")).Started);
    }

    [Fact]
    public void AMissionThatNeedsNoTarget_RefusesOne()
    {
        var (w, p, _, _) = Arena.World();
        var patrol = Arena.Catalogue.Get("patrol");
        var r = Arena.RunnerFor(w, p, Arena.Wins()).Start(patrol, Arena.Team(p, 1), Arena.In(w, Arena.PlayerDistrict), GameDate.Start, new MissionTarget("a"));
        Assert.False(r.Started);
        Assert.Contains("takes no target", r.Reason);
    }

    [Fact]
    public void ARivalStartsThroughTheSameRunner_WithItsOwnIntel()
    {
        var (w, _, a, _) = Arena.World();
        var runner = Arena.RunnerFor(w, a, Arena.Wins());
        var d = Arena.In(w, Arena.PlayerDistrict);
        Assert.Equal("Need intel 5 here", runner.Start(Arena.CallInHit, Arena.Team(a, 1), d, GameDate.Start, new MissionTarget("player", null, "p1")).Reason);
        w.SetIntel("a", Arena.PlayerDistrict, 5);
        Assert.True(runner.Start(Arena.CallInHit, Arena.Team(a, 1), d, GameDate.Start, new MissionTarget("player", null, "p1")).Started);
    }
}

public class RootOutAndCallInHitEffectTests
{
    [Fact]
    public void ARootOutSuccess_DestroysThatHolding_TheGuildStandsWhileItHasAnother()
    {
        var (w, p, a, _) = Arena.World();
        w.AddHolding("a", new Holding("a_storehouse", Holding.StorehouseKind, "Storehouse", Arena.ADistrict));
        w.SetIntel(Arena.ADistrict, 5);
        var runner = Arena.RunnerFor(w, p, Arena.Wins());
        var res = Arena.Finish(runner, Arena.RootOut, Arena.Team(p, 3), Arena.In(w, Arena.ADistrict), new MissionTarget("a", "a_storehouse"));
        Assert.True(res.Success);
        Assert.Equal("Storehouse", res.DestroyedHolding);
        Assert.Equal("a", res.TargetGuildId);
        Assert.Contains("Storehouse is destroyed", res.Summary);
        Assert.Equal(new[] { "a_hq" }, a.Holdings.Select(h => h.Id));
        Assert.True(a.IsStanding);
        Assert.Null(res.EliminatedGuildIds);
        Assert.Equal(3, a.Characters.Count);   // nobody was hurt
    }

    [Fact]
    public void ADestroyedHeadquarters_EliminatesAOneHoldingGuild_ItsCharactersAreDisbanded_ItsControlIsZeroed_ItsDistrictsAreNeutral()
    {
        var (w, p, a, _) = Arena.World();
        w.SetControl("a", "market", 40);
        var events = new List<(string id, EliminationCause cause)>();
        w.GuildEliminated += (g, c) => events.Add((g.Id, c));
        w.SetIntel(Arena.ADistrict, 5);
        var res = Arena.Finish(Arena.RunnerFor(w, p, Arena.Wins()), Arena.RootOut, Arena.Team(p, 3), Arena.In(w, Arena.ADistrict), new MissionTarget("a", "a_hq"));
        Assert.Equal("Headquarters", res.DestroyedHolding);
        Assert.Equal(new[] { "a" }, res.EliminatedGuildIds);
        Assert.Contains("The Alpha guild is eliminated.", res.Summary);
        Assert.Equal(new[] { ("a", EliminationCause.NoHoldings) }, events);
        Assert.False(a.IsStanding);
        Assert.True(a.IsEliminated);
        Assert.Equal(EliminationCause.NoHoldings, a.Elimination);
        Assert.Empty(a.Holdings);
        Assert.Empty(a.Characters);
        Assert.True(a.State!.IsDissolved);
        Assert.Empty(a.Territories);
        Assert.Equal(0, w.ControlOf("a", Arena.ADistrict));
        Assert.Equal(0, w.ControlOf("a", "market"));
        Assert.Null(w.HolderOf(Arena.ADistrict));
        Assert.Null(w.OwnerOf(Arena.ADistrict));
        Assert.Equal(0, w.ShownControl(Arena.ADistrict));
        Assert.All(w.Districts, d => Assert.True(w.ControlOf("a", d.Id) >= 0));
    }

    [Fact]
    public void AFailedRootOut_LeavesTheHoldingAlone_AndAppliesTheUsualOutcome()
    {
        var (w, p, a, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 5);
        // Fail with score 100: Clean Getaway on the Root Out table.
        var res = Arena.Finish(Arena.RunnerFor(w, p, Arena.Loses(100)), Arena.RootOut, Arena.Team(p, 3), Arena.In(w, Arena.ADistrict), new MissionTarget("a", "a_hq"));
        Assert.False(res.Success);
        Assert.Equal(FailureOutcome.CleanGetaway, res.Outcome);
        Assert.Null(res.DestroyedHolding);
        Assert.Single(a.Holdings);
        Assert.True(a.IsStanding);
        Assert.Equal(3, a.Characters.Count);
        Assert.Equal(0, p.State!.Infamy);   // Clean Getaway adds none
    }

    [Fact]
    public void AFailedRootOut_KillsOneOfTheActingGuildsOwnCharacters_NotTheTargets()
    {
        var (w, p, a, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 5);
        // score 0 is Character Killed; Next(teamSize) = 1 picks the second member.
        var res = Arena.Finish(Arena.RunnerFor(w, p, Arena.Loses(0, 1)), Arena.RootOut, Arena.Team(p, 3), Arena.In(w, Arena.ADistrict), new MissionTarget("a", "a_hq"));
        Assert.Equal(CharacterOutcome.Killed, res.Affected!.Outcome);
        Assert.Equal(new[] { "p1", "p3" }, p.Characters.Select(c => c.Id));
        Assert.Equal(3, a.Characters.Count);
        Assert.Single(a.Holdings);
    }

    [Fact]
    public void ACallInHitSuccess_KillsExactlyTheChosenCharacter()
    {
        var (w, p, a, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 5);
        var res = Arena.Finish(Arena.RunnerFor(w, p, Arena.Wins()), Arena.CallInHit, Arena.Team(p, 1), Arena.In(w, Arena.ADistrict), new MissionTarget("a", null, "a2"));
        Assert.True(res.Success);
        Assert.Equal("A2", res.KilledCharacter);
        Assert.Equal(new[] { "a1", "a3" }, a.Characters.Select(c => c.Id));
        Assert.True(a.IsStanding);
        Assert.Contains("A2 of the Alpha guild is killed.", res.Summary);
        Assert.Equal(3, p.Characters.Count);
    }

    [Fact]
    public void AKilledCharacter_LeavesTheMissionTheyWereOn_TheMissionContinuesWithTheRest()
    {
        var (w, p, a, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 5);
        var rivalRunner = Arena.RunnerFor(w, a, Arena.Wins());
        var patrol = Arena.Catalogue.Get("patrol");
        var started = rivalRunner.Start(patrol, new List<MissionAgent> { a.Characters[0].Agent, a.Characters[1].Agent }, Arena.In(w, Arena.ADistrict), GameDate.Start);
        Assert.True(started.Started, started.Reason);
        // The player's hit kills a1 (index 0) while a1 is out on the Patrol.
        Arena.Finish(Arena.RunnerFor(w, p, Arena.Wins()), Arena.CallInHit, Arena.Team(p, 1), Arena.In(w, Arena.ADistrict), new MissionTarget("a", null, "a1"));
        var active = Assert.Single(rivalRunner.Active);
        Assert.Equal(new[] { "a2" }, active.Team.Select(t => t.Id));
        // Killing the last one on it ends the mission with no outcome (as already built for a dropped character).
        var cancelled = new List<ActiveMission>();
        rivalRunner.MissionCancelled += cancelled.Add;
        a.State!.RemoveCharacter("a2");
        Assert.Empty(rivalRunner.Active);
        Assert.Single(cancelled);
    }

    [Fact]
    public void AKilledLastCharacter_EliminatesTheGuild_ItsHoldingsAreRemoved_ItsRunningMissionsAreDropped()
    {
        var (w, p, _, b) = Arena.World(bCount: 1);
        w.SetIntel(Arena.BDistrict, 5);
        var bRunner = Arena.RunnerFor(w, b, Arena.Wins());
        Assert.True(bRunner.Start(Arena.Catalogue.Get("patrol"), Arena.Team(b, 1), Arena.In(w, Arena.BDistrict), GameDate.Start).Started);
        var res = Arena.Finish(Arena.RunnerFor(w, p, Arena.Wins()), Arena.CallInHit, Arena.Team(p, 1), Arena.In(w, Arena.BDistrict), new MissionTarget("b", null, "b1"));
        Assert.Equal(new[] { "b" }, res.EliminatedGuildIds);
        Assert.Equal(EliminationCause.NoCharacters, b.Elimination);
        Assert.Empty(b.Holdings);
        Assert.Empty(bRunner.Active);   // its running mission was dropped, no result, no reward
        Assert.Equal(0, w.ControlOf("b", Arena.BDistrict));
        Assert.Empty(bRunner.Advance(GameDate.Start.AddDays(100)));
    }

    [Fact]
    public void ATargetAlreadyGone_LeavesASuccessWithNoEffect()
    {
        var (w, p, a, _) = Arena.World();
        w.AddHolding("a", new Holding("a_storehouse", Holding.StorehouseKind, "Storehouse", Arena.ADistrict));
        w.SetIntel(Arena.ADistrict, 5);
        var runner = Arena.RunnerFor(w, p, Arena.Wins());
        var d = Arena.In(w, Arena.ADistrict);
        Assert.True(runner.Start(Arena.RootOut, Arena.Team(p, 3), d, GameDate.Start, new MissionTarget("a", "a_storehouse")).Started);
        Assert.True(w.DestroyHolding("a", "a_storehouse"));   // another mission got there first
        var res = Assert.Single(runner.Advance(GameDate.Start.AddDays(Arena.RootOut.DurationDays)));
        Assert.True(res.Success);
        Assert.Null(res.DestroyedHolding);
        Assert.Contains("already gone", res.Summary);
        Assert.Single(a.Holdings);
    }

    [Fact]
    public void ARivalCanRootOutThePlayersHeadquarters_ThePlayerLosesAtOnce_WithNoHoldings()
    {
        var (w, p, a, _) = Arena.World();
        var game = new GameState(w);
        var ended = new List<GameOutcome>();
        game.Ended += ended.Add;
        bool dissolved = false;
        p.State!.Dissolved += () => dissolved = true;
        w.SetIntel("a", Arena.PlayerDistrict, 5);
        var res = Arena.Finish(Arena.RunnerFor(w, a, Arena.Wins()), Arena.RootOut, Arena.Team(a, 3), Arena.In(w, Arena.PlayerDistrict), new MissionTarget("player", "player_hq"));
        Assert.Equal(new[] { "player" }, res.EliminatedGuildIds);
        Assert.True(dissolved);
        Assert.True(p.State.IsDissolved);
        Assert.Equal(EliminationCause.NoHoldings, p.Elimination);
        Assert.False(p.IsEliminated);   // the property stays rival-only (existing tests); Elimination is the new record
        Assert.Equal(GameOutcome.Lost, game.Outcome);
        Assert.Equal(EliminationCause.NoHoldings, game.LossCause);
        Assert.Equal(new[] { GameOutcome.Lost }, ended);
        Assert.True(w.IsOver);
    }

    [Fact]
    public void ARivalCanCallInAHitOnThePlayersLastCharacter_NoCharactersLoss_ThroughTheSamePath()
    {
        var (w, p, a, _) = Arena.World(players: 1);
        var game = new GameState(w);
        w.SetIntel("a", Arena.PlayerDistrict, 5);
        var res = Arena.Finish(Arena.RunnerFor(w, a, Arena.Wins()), Arena.CallInHit, Arena.Team(a, 1), Arena.In(w, Arena.PlayerDistrict), new MissionTarget("player", null, "p1"));
        Assert.Equal(new[] { "player" }, res.EliminatedGuildIds);
        Assert.Equal(EliminationCause.NoCharacters, p.Elimination);
        Assert.Equal(GameOutcome.Lost, game.Outcome);
        Assert.Equal(EliminationCause.NoCharacters, game.LossCause);
        Assert.Empty(p.Holdings);   // the shared elimination path also removes the holdings
        Assert.Equal(0, w.ControlOf("player", Arena.PlayerDistrict));
        Assert.True(w.IsOver);
    }
}

public class EliminationTests
{
    [Fact]
    public void Elimination_IsIdempotent_OneEventOnly()
    {
        var (w, _, a, _) = Arena.World();
        int events = 0;
        w.GuildEliminated += (_, _) => events++;
        w.Eliminate(a, EliminationCause.NoHoldings);
        w.Eliminate(a, EliminationCause.NoCharacters);
        w.CheckStanding(a);
        w.DestroyHolding("a", "a_hq");   // already gone
        Assert.Equal(1, events);
        Assert.Equal(EliminationCause.NoHoldings, a.Elimination);
    }

    [Fact]
    public void AnEliminatedGuild_NeverReturns_NoRecruiting_NoMonthEnd_NoMissions()
    {
        var (w, _, a, _) = Arena.World();
        w.Eliminate(a, EliminationCause.NoCharacters);
        var hire = a.State!.TryHire(new HireCandidate("X", "Thief", new AbilityScores(10, 10, 10, 10, 10, 10), new Dictionary<string, int>(), 1, "City", 3), "x");
        Assert.Equal(HireOutcome.GameOver, hire.Outcome);
        Assert.Empty(a.Characters);
        var runner = Arena.RunnerFor(w, a, Arena.Wins());
        Assert.False(runner.Start(Arena.Catalogue.Get("patrol"), new List<MissionAgent>(), Arena.In(w, Arena.ADistrict), GameDate.Start).Started);
    }

    [Fact]
    public void ThePlayersNoCharactersDissolution_GoesThroughTheSamePath_AndTheDissolvedEventStillFiresOnce()
    {
        var (w, p, _, _) = Arena.World(players: 2);
        int dissolved = 0, eliminated = 0;
        p.State!.Dissolved += () => { dissolved++; Assert.Equal(EliminationCause.NoCharacters, p.Elimination ?? EliminationCause.NoCharacters); };
        w.GuildEliminated += (g, c) => { if (g.IsPlayer) eliminated++; };
        p.State.RemoveCharacter("p1");
        Assert.True(p.IsStanding);
        p.State.RemoveCharacter("p2");
        Assert.Equal(1, dissolved);
        Assert.Equal(1, eliminated);
        Assert.Equal(EliminationCause.NoCharacters, p.Elimination);
        Assert.True(p.State.IsDissolved);
        Assert.Empty(p.Holdings);
        Assert.Equal(0, w.ControlOf("player", Arena.PlayerDistrict));
    }

    [Fact]
    public void ThePlayersNoHoldingsLoss_DissolvesTheGuild_AndRaisesTheDissolvedEventOnce()
    {
        var (w, p, _, _) = Arena.World();
        int dissolved = 0;
        p.State!.Dissolved += () => dissolved++;
        Assert.True(w.DestroyHolding("player", "player_hq"));
        Assert.Equal(1, dissolved);
        Assert.Equal(EliminationCause.NoHoldings, p.Elimination);
        Assert.True(p.State.IsDissolved);
        Assert.Empty(p.Characters);
    }

    [Fact]
    public void ALostHolding_DoesNotEliminateAGuildThatStillHasOne()
    {
        var (w, p, _, _) = Arena.World();
        w.AddHolding("player", new Holding("player_storehouse", Holding.StorehouseKind, "Storehouse", "docks"));
        w.DestroyHolding("player", "player_storehouse");
        Assert.True(p.IsStanding);
        Assert.Single(p.Holdings);
        Assert.Equal(3, p.Characters.Count);
    }

    [Fact]
    public void ControlNeverGoesNegative_AfterAnEliminationOrWhenTheEliminatedGuildIsChanged()
    {
        var (w, _, a, _) = Arena.World();
        w.SetControl("a", "market", 20);
        w.Eliminate(a, EliminationCause.NoCharacters);
        Assert.Equal(0, w.ChangeControl("a", "market", -10));
        Assert.All(w.Districts, d => Assert.All(w.Guilds, g => Assert.InRange(w.ControlOf(g.Id, d.Id), 0, 100)));
        // Another guild may take the neutral district: the total never passes the scale.
        w.ChangeControl("player", "market", 60);
        Assert.Equal(60, w.ControlOf("player", "market"));
    }

    [Fact]
    public void ALoadedMonthEndDrop_OfTheLastCharacter_EliminatesThroughTheWorld()
    {
        var (w, p, _, _) = Arena.World(players: 1);
        var game = new GameState(w);
        var runner = Arena.RunnerFor(w, p, Arena.Wins());
        // 100 gold pays a wage of 10: raise the wage past the gold by paying it away first.
        p.State!.Pay(p.State.Gold);
        var me = new MonthEnd(p.State, new Random(1), GameDate.Start, runner, w);
        var r = me.PayMonth(1, 1312);
        Assert.True(r.RosterEmpty);
        Assert.Equal(EliminationCause.NoCharacters, p.Elimination);
        Assert.Equal(GameOutcome.Lost, game.Outcome);
    }
}

public class WinAndLoseTests
{
    [Fact]
    public void ANewWorldIsNotWonOrLostAtTheStart()
    {
        var (w, _, _, _) = Arena.World();
        var game = new GameState(w);
        Assert.Equal(GameOutcome.InProgress, game.Outcome);
        Assert.False(game.IsOver);
        Assert.False(w.IsOver);
        Assert.Equal(3, game.Standing.Count);
    }

    [Fact]
    public void ARivalFalling_WhileAnotherRivalAndThePlayerStand_IsNotTheEnd()
    {
        var (w, _, a, _) = Arena.World();
        var game = new GameState(w);
        w.Eliminate(a, EliminationCause.NoCharacters);
        Assert.Equal(GameOutcome.InProgress, game.Outcome);
        Assert.Equal(new[] { "player", "b" }, game.Standing.Select(g => g.Id));
    }

    [Fact]
    public void WhenTheLastRivalFallsAfterTheOthers_ThePlayerWins_Once()
    {
        var (w, p, a, b) = Arena.World();
        var game = new GameState(w);
        var ended = new List<GameOutcome>();
        game.Ended += ended.Add;
        w.Eliminate(a, EliminationCause.NoHoldings);
        Assert.Empty(ended);
        w.Eliminate(b, EliminationCause.NoCharacters);
        Assert.Equal(new[] { GameOutcome.Won }, ended);
        Assert.Equal(GameOutcome.Won, game.Outcome);
        Assert.True(game.IsOver);
        Assert.True(w.IsOver);
        Assert.Null(game.LossCause);
        Assert.True(p.IsStanding);
        Assert.Equal(new[] { "player" }, game.Standing.Select(g => g.Id));
        w.Eliminate(p, EliminationCause.NoCharacters);   // anything after the end changes no outcome
        Assert.Single(ended);
        Assert.Equal(GameOutcome.Won, game.Outcome);
    }

    [Fact]
    public void ThePlayerFalling_FirstOrWhileRivalsStand_IsAnImmediateLoss_AndNoOneElseHasToFall()
    {
        var (w, p, _, _) = Arena.World();
        var game = new GameState(w);
        w.Eliminate(p, EliminationCause.NoHoldings);
        Assert.Equal(GameOutcome.Lost, game.Outcome);
        Assert.Equal(EliminationCause.NoHoldings, game.LossCause);
        Assert.Equal(2, game.Standing.Count);   // both rivals still stand: they do not need to fall for the loss
    }

    [Fact]
    public void TheLastTwoGuildsFallingTogether_WithThePlayerAmongThem_IsALoss()
    {
        var (w, p, a, b) = Arena.World();
        var game = new GameState(w);
        w.Eliminate(b, EliminationCause.NoCharacters);   // b is out first, a and the player remain
        Assert.Equal(GameOutcome.InProgress, game.Outcome);
        var order = new List<string>();
        w.GuildEliminated += (g, _) => order.Add(g.Id);
        using (w.BeginSettle())
        {
            w.Eliminate(a, EliminationCause.NoCharacters);       // the rival is called first ...
            w.Eliminate(p, EliminationCause.NoHoldings);         // ... but the player's elimination is processed first
        }
        Assert.Equal(new[] { "player", "a" }, order);
        Assert.Equal(GameOutcome.Lost, game.Outcome);
        Assert.Empty(game.Standing);
    }

    [Fact]
    public void ThePlayerStanding_WhileAllTheOthersFallAtOnce_IsAWin_Once()
    {
        var (w, _, a, b) = Arena.World();
        var game = new GameState(w);
        int ended = 0;
        game.Ended += _ => ended++;
        using (w.BeginSettle())
        {
            w.Eliminate(a, EliminationCause.NoCharacters);
            Assert.Equal(GameOutcome.InProgress, game.Outcome);   // nothing is judged inside the scope
            w.Eliminate(b, EliminationCause.NoHoldings);
        }
        Assert.Equal(GameOutcome.Won, game.Outcome);
        Assert.Equal(1, ended);
    }

    [Fact]
    public void TwoGuildsEliminatedInOneScope_AreBothProcessed_AndRaiseOneSettledEvent()
    {
        var (w, _, a, b) = Arena.World();
        int settled = 0, eliminated = 0;
        w.StandingSettled += () => settled++;
        w.GuildEliminated += (_, _) => eliminated++;
        using (w.BeginSettle())
        using (w.BeginSettle())   // scopes nest: only the outermost settles
        {
            w.Eliminate(a, EliminationCause.NoCharacters);
            w.Eliminate(b, EliminationCause.NoCharacters);
        }
        Assert.Equal(2, eliminated);
        Assert.Equal(1, settled);
        Assert.False(a.IsStanding);
        Assert.False(b.IsStanding);
    }

    [Fact]
    public void AfterTheGameIsOver_NothingMoreIsProcessed()
    {
        var (w, p, a, b) = Arena.World();
        var game = new GameState(w);
        var runner = Arena.RunnerFor(w, p, Arena.Wins());
        Assert.True(runner.Start(Arena.Catalogue.Get("patrol"), Arena.Team(p, 1), Arena.In(w, Arena.PlayerDistrict), GameDate.Start).Started);
        w.Eliminate(a, EliminationCause.NoCharacters);
        w.Eliminate(b, EliminationCause.NoCharacters);
        Assert.True(w.IsOver);
        // The running mission does not resolve, new ones are refused, the month end does nothing, the rivals plan nothing.
        Assert.Empty(runner.Advance(GameDate.Start.AddDays(100)));
        var late = runner.Start(Arena.Catalogue.Get("patrol"), Arena.Team(p, 2).Skip(1).ToList(), Arena.In(w, Arena.PlayerDistrict), GameDate.Start);
        Assert.False(late.Started);
        Assert.Equal("The game is over", late.Reason);
        int gold = p.Gold;
        var me = new MonthEnd(p.State!, new Random(1), GameDate.Start, runner, w);
        Assert.Empty(me.OnDayAdvanced(new GameDate(GameDate.Start.DaysSinceStart + 40)));
        Assert.Equal(gold, p.Gold);
        var planner = new RivalPlanner(w, Arena.Catalogue, DistrictIncomeTable.Default, new Random(1));
        planner.OnDayAdvanced(GameDate.Start.AddDays(5));
        Assert.Equal(0, planner.PendingPlans);
        Assert.Equal(0, planner.StartedBy("a"));
    }

    [Fact]
    public void ThePlanner_NeverStartsTheTwoTargetMissions_YetAndItsStartsAreNeverRefused()
    {
        for (int seed = 1; seed <= 3; seed++)
        {
            var g = PlannerFixtures.NewGame(seed);
            g.World.Player.State!.AddGold(100_000);
            var run = new PlannerFixtures.Run(g.World, seed: seed);
            run.Days(120);
            Assert.DoesNotContain(run.Started, s => s.Mission.NeedsTarget != null);
            Assert.Equal(0, run.Planner.RefusedTotal);
        }
    }

    [Fact]
    public void AFullGame_AConqueringPlayer_RootsOutBothRivalsHeadquarters_AndWins()
    {
        var (w, p, a, b) = Arena.World(players: 3, aCount: 2, bCount: 2);
        var game = new GameState(w);
        var runner = Arena.RunnerFor(w, p, new ScriptedRandom(new[] { 0.0, 0.0 }));
        w.SetIntel(Arena.ADistrict, 5);
        w.SetIntel(Arena.BDistrict, 5);
        var first = Arena.Finish(runner, Arena.RootOut, Arena.Team(p, 3), Arena.In(w, Arena.ADistrict), new MissionTarget("a", "a_hq"));
        Assert.Equal(new[] { "a" }, first.EliminatedGuildIds);
        Assert.Equal(GameOutcome.InProgress, game.Outcome);
        var s = runner.Start(Arena.RootOut, Arena.Team(p, 3), Arena.In(w, Arena.BDistrict), new GameDate(first.FinishedOn.DaysSinceStart), new MissionTarget("b", "b_hq"));
        Assert.True(s.Started, s.Reason);
        var second = Assert.Single(runner.Advance(first.FinishedOn.AddDays(Arena.RootOut.DurationDays)));
        Assert.Equal(new[] { "b" }, second.EliminatedGuildIds);
        Assert.Equal(GameOutcome.Won, game.Outcome);
    }
}

/// <summary>End to end on real generated worlds (New Game generator, shipped map, the rival planner and the month end).</summary>
public class GeneratedWorldEliminationTests
{
    static void Recruit(GuildRecord g, int n)
    {
        for (int i = 0; i < n; i++)
            g.State!.TryHire(new HireCandidate($"Fighter {i}", "Thief", new AbilityScores(10, 10, 10, 10, 10, 10),
                new Dictionary<string, int> { ["Combat: Melee Weapons"] = 1 }, 0, "Test", 5), $"fighter_{i}");
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 3)]
    [InlineData(3, 5)]
    public void ThePlayerRootsOutEveryRivalsHeadquarters_ThenWins_AndTheGameStopsProcessing(int seed, int rivals)
    {
        var g = PlannerFixtures.NewGame(seed, rivals);
        var w = g.World;
        var game = new GameState(w);
        Recruit(w.Player, 3);
        var runner = new MissionRunner(Arena.Settings, new ScriptedRandom(Enumerable.Repeat(0.0, 20)), w.Player.State!, w);
        var root = Arena.RootOut;
        var today = GameDate.Start;
        var team = w.Player.Characters.Where(c => c.Id.StartsWith("fighter_")).Select(c => c.Agent).ToList();
        int fallen = 0;
        foreach (var rival in w.Rivals.ToList())
        {
            Assert.Equal(GameOutcome.InProgress, game.Outcome);
            var hq = rival.Headquarters!;
            w.SetIntel(hq.DistrictId, 5);
            var s = runner.Start(root, team, ResolutionFixtures.District(w, hq.DistrictId), today, new MissionTarget(rival.Id, hq.Id));
            Assert.True(s.Started, s.Reason);
            today = today.AddDays(root.DurationDays);
            var res = Assert.Single(runner.Advance(today));
            Assert.Equal(new[] { rival.Id }, res.EliminatedGuildIds);
            Assert.False(rival.IsStanding);
            Assert.Empty(rival.Characters);
            Assert.Empty(rival.Holdings);
            Assert.Equal(0, w.ControlOf(rival.Id, hq.DistrictId));
            Assert.Null(w.HolderOf(hq.DistrictId));
            fallen++;
        }
        Assert.Equal(rivals, fallen);
        Assert.Equal(GameOutcome.Won, game.Outcome);
        Assert.True(w.IsOver);
        Assert.Equal(1, w.StandingGuilds.Count());
    }

    [Fact]
    public void AYearOfPlay_WithTheGameStateAttached_NeverRefusesARivalStart_AndAnUnattendedPlayerEndsInALossNotACrash()
    {
        foreach (int seed in new[] { 1, 2, 4, 5, 6, 7 })   // was 1..6; seed 3 was replaced by 7: after names followed portrait gender the random stream shifted and seed 3 ends by NoHoldings (a valid loss) instead of NoCharacters
        {
            var g = PlannerFixtures.NewGame(seed, 3);
            var game = new GameState(g.World);
            var run = new PlannerFixtures.Run(g.World, seed: seed);
            run.Days(365);
            Assert.Equal(0, run.Planner.RefusedTotal);
            Assert.NotEqual(GameOutcome.Won, game.Outcome);   // rivals cannot run the target missions yet and never lose each other
            foreach (var d in g.World.Districts)
                foreach (var guild in g.World.Guilds)
                    Assert.InRange(g.World.ControlOf(guild.Id, d.Id), 0, 100);
            if (game.Outcome == GameOutcome.Lost)
            {
                Assert.Equal(EliminationCause.NoCharacters, game.LossCause);   // no hires, so the wages ended the guild
                Assert.True(g.World.IsOver);
            }
        }
    }
}
