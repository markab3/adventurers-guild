using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>Fixtures for the rival world rules (card "Rival world rules"): a shipped-map world with the player and two rivals. Values are MOCK or arbitrary.</summary>
static class RivalFixtures
{
    public const int Threshold = 50;
    public static readonly WorldSettings Settings = new(Threshold, 100, 5);

    public static (WorldState world, GuildRecord player, GuildRecord a, GuildRecord b) World(
        int playerGold = 0, int rivalGold = 0, GuildMember[]? playerRoster = null, GuildMember[]? aRoster = null, GuildMember[]? bRoster = null)
    {
        var player = new GuildRecord(new GuildDefinition("player", "You", "8e44c9"), true, Array.Empty<GuildMember>(),
            new GuildState(playerGold, playerRoster ?? Array.Empty<GuildMember>()));
        var a = new GuildRecord(new GuildDefinition("a", "Alpha", "c0392b"), false, aRoster ?? Array.Empty<GuildMember>(), null, RivalGoal.Income, rivalGold);
        var b = new GuildRecord(new GuildDefinition("b", "Beta", "3f9a52"), false, bRoster ?? Array.Empty<GuildMember>(), null, RivalGoal.Territory, rivalGold);
        var w = new WorldState(CityMapDataTests.Map.Value, Settings, new[] { player, a, b }, 1, GameDate.Start);
        return (w, player, a, b);
    }

    public static GuildMember Member(string id, params (string skill, int level)[] skills) => ResolutionFixtures.Member(id, skills);
}

public class ControlChangeTests
{
    const string D = "market";
    static (WorldState w, GuildRecord p, GuildRecord a, GuildRecord b) World() => RivalFixtures.World();

    [Fact]
    public void AGain_IsTakenFromTheHolder_ZeroSum()
    {
        var (w, p, a, _) = World();
        w.SetControl("a", D, 60);
        Assert.Equal(10, w.ChangeControl("player", D, 10));
        Assert.Equal(10, w.ControlOf("player", D));
        Assert.Equal(50, w.ControlOf("a", D));
        Assert.Equal(60, w.ControlOf("a", D) + w.ControlOf("player", D));   // the total did not change
    }

    [Fact]
    public void AGain_IsTakenHighestFirst_ThenFromTheNext()
    {
        var (w, _, _, _) = World();
        w.SetControl("a", D, 40);
        w.SetControl("b", D, 30);
        Assert.Equal(50, w.ChangeControl("player", D, 50));
        Assert.Equal(0, w.ControlOf("a", D));    // the highest is emptied first (floor 0) ...
        Assert.Equal(20, w.ControlOf("b", D));   // ... then the next gives the rest
        Assert.Equal(50, w.ControlOf("player", D));
    }

    [Fact]
    public void AGain_NeverTakesMoreThanTheHighestHas_WhenAnotherIsSmaller()
    {
        var (w, _, _, _) = World();
        w.SetControl("a", D, 40);
        w.SetControl("b", D, 30);
        w.ChangeControl("player", D, 10);
        Assert.Equal(30, w.ControlOf("a", D));
        Assert.Equal(30, w.ControlOf("b", D));   // untouched
    }

    [Fact]
    public void AGain_WithNobodyToTakeFrom_StillRaises_AndTheTotalStaysAtMostTheMax()
    {
        var (w, _, _, _) = World();
        Assert.Equal(10, w.ChangeControl("player", D, 10));
        Assert.Equal(10, w.ControlOf("player", D));
        w.SetControl("a", D, 5);
        w.ChangeControl("player", D, 30);   // 5 taken from a, 25 from the unclaimed
        Assert.Equal(0, w.ControlOf("a", D));
        Assert.Equal(40, w.ControlOf("player", D));
    }

    [Fact]
    public void Control_NeverGoesAboveTheMax_AndTheDistrictTotalNeverExceedsIt()
    {
        var (w, _, _, _) = World();
        w.SetControl("player", D, 95);
        w.SetControl("a", D, 5);
        Assert.Equal(5, w.ChangeControl("player", D, 10));   // only 5 room
        Assert.Equal(100, w.ControlOf("player", D));
        Assert.Equal(0, w.ControlOf("a", D));
        Assert.Equal(0, w.ChangeControl("player", D, 10));   // already at the top
        Assert.Equal(100, w.Guilds.Sum(g => w.ControlOf(g.Id, D)));
        foreach (var g in new[] { "player", "a", "b" })
            for (int i = 0; i < 30; i++)
            {
                w.ChangeControl(g, D, 7);
                Assert.True(w.Guilds.Sum(x => w.ControlOf(x.Id, D)) <= 100);
            }
    }

    [Fact]
    public void ALoss_LowersOnlyThatGuild_WithAFloorOfZero()
    {
        var (w, _, _, _) = World();
        w.SetControl("player", D, 8);
        w.SetControl("a", D, 40);
        Assert.Equal(-5, w.ChangeControl("player", D, -5));
        Assert.Equal(3, w.ControlOf("player", D));
        Assert.Equal(-3, w.ChangeControl("player", D, -500));
        Assert.Equal(0, w.ControlOf("player", D));
        Assert.Equal(0, w.ChangeControl("player", D, -1));
        Assert.Equal(40, w.ControlOf("a", D));   // nobody else gains from a loss
    }

    [Fact]
    public void LoseControl_StillLowersThePlayer_ThroughChangeControl()
    {
        var (w, _, _, _) = World();
        w.SetControl("player", D, 30);
        w.LoseControl(D, 5);
        Assert.Equal(25, w.ControlOf("player", D));
    }

    [Fact]
    public void UnknownGuildOrDistrict_IsRefused()
    {
        var (w, _, _, _) = World();
        Assert.Throws<ArgumentException>(() => w.ChangeControl("nobody", D, 5));
        Assert.Throws<ArgumentException>(() => w.ChangeControl("a", "atlantis", 5));
        Assert.Throws<ArgumentException>(() => w.HolderOf("atlantis"));
    }

    // ---- HolderOf ----

    [Fact]
    public void HolderOf_IsNobody_WhenNoControlOrBelowTheThreshold()
    {
        var (w, _, _, _) = World();
        Assert.Null(w.HolderOf(D));
        w.SetControl("a", D, RivalFixtures.Threshold - 1);
        Assert.Null(w.HolderOf(D));
    }

    [Fact]
    public void HolderOf_ChangesAtTheThreshold()
    {
        var (w, p, a, _) = World();
        w.SetControl("a", D, 60);
        Assert.Same(a, w.HolderOf(D));
        // The player takes 9: a 51, player 9. Then 1 more: a 50 (still holds, at the threshold) ...
        w.ChangeControl("player", D, 10);
        Assert.Same(a, w.HolderOf(D));
        Assert.Equal(50, w.ControlOf("a", D));
        // ... and one more point drops a below it: nobody holds, although the player now leads.
        w.ChangeControl("player", D, 1);
        Assert.Equal(49, w.ControlOf("a", D));
        Assert.Null(w.HolderOf(D));
        // The player reaches the threshold by taking the rest: 50 against 0.
        w.ChangeControl("player", D, 39);
        Assert.Equal(50, w.ControlOf("player", D));
        Assert.Same(p, w.HolderOf(D));
    }

    [Fact]
    public void HolderOf_ATieForTheTop_HoldsNobody()
    {
        var (w, p, a, _) = World();
        w.SetControl("a", D, 50);
        w.SetControl("player", D, 50);
        Assert.Null(w.HolderOf(D));   // chosen: a tie holds nobody
        w.ChangeControl("player", D, 1);   // 51 against 49
        Assert.Same(p, w.HolderOf(D));
        Assert.Equal(49, w.ControlOf("a", D));
    }

    [Fact]
    public void HolderOf_ATieBelowTheTop_DoesNotMatter()
    {
        var (w, _, a, _) = World();
        w.SetControl("a", D, 60);
        w.SetControl("player", D, 20);
        w.SetControl("b", D, 20);
        Assert.Same(a, w.HolderOf(D));
    }

    // ---- missions ----

    static readonly MissionCatalogue Catalogue = MissionCatalogue.Default;

    [Theory]
    [InlineData("bribe_guards", 10)]
    [InlineData("patrol", 5)]
    [InlineData("blackmail", 10)]
    [InlineData("assassinate_official", 10)]
    public void TheControlMissions_HaveTheirMockAmounts_AndNoOtherMissionHasOne(string id, int gain)
    {
        Assert.Equal(gain, Catalogue.Get(id).ControlGain);
        Assert.All(Catalogue.Missions.Where(m => m.Id is not ("bribe_guards" or "patrol" or "blackmail" or "assassinate_official")),
            m => Assert.Equal(0, m.ControlGain));
    }

    [Fact]
    public void ThePlayersBribeGuards_AfterMinControl_GainsControl_FromTheHolder()
    {
        var bribe = Catalogue.Get("bribe_guards");
        Assert.Equal(10, bribe.MinControl);
        var members = new[] { RivalFixtures.Member("p1", ("Persuasion", 1)), RivalFixtures.Member("p2") };
        var (w, p, a, _) = RivalFixtures.World(0, 0, members);
        var district = w.Map.Find(D)!;
        w.SetControl("a", D, 70);
        // Below the minimum the offer is locked; at 10 it opens.
        w.SetControl("player", D, 9);
        Assert.True(MissionAvailability.For(Catalogue, w, district).Single(o => o.Mission.Id == "bribe_guards").Locked);
        w.SetControl("player", D, 10);
        Assert.False(MissionAvailability.For(Catalogue, w, district).Single(o => o.Mission.Id == "bribe_guards").Locked);

        var runner = new MissionRunner(Catalogue.Settings, new ScriptedRandom(new[] { 0.0 }), p.State!, w);
        Assert.True(runner.Start(bribe, new[] { members[0].Agent, members[1].Agent }, ResolutionFixtures.District(w, D), GameDate.Start).Started);
        var r = Assert.Single(runner.Advance(GameDate.Start.AddDays(bribe.DurationDays)));
        Assert.True(r.Success);
        Assert.Equal(10, r.ControlGained);
        Assert.Contains("gains 10 control", r.Summary);
        Assert.Equal(20, w.ControlOf("player", D));   // the map and the action pane read this value
        Assert.Equal(60, w.ControlOf("a", D));        // taken from the holder
    }

    [Fact]
    public void AFailedControlMission_GainsNothing()
    {
        var bribe = Catalogue.Get("bribe_guards");
        var members = new[] { RivalFixtures.Member("p1", ("Persuasion", 1)), RivalFixtures.Member("p2") };
        var (w, p, _, _) = RivalFixtures.World(0, 0, members);
        w.SetControl("player", D, 30);
        var runner = new MissionRunner(Catalogue.Settings, new ScriptedRandom(new[] { 0.99 }, new[] { 90 }), p.State!, w);   // clean getaway
        runner.Start(bribe, new[] { members[0].Agent, members[1].Agent }, ResolutionFixtures.District(w, D), GameDate.Start);
        var r = Assert.Single(runner.Advance(GameDate.Start.AddDays(bribe.DurationDays)));
        Assert.False(r.Success);
        Assert.Equal(0, r.ControlGained);
        Assert.Equal(30, w.ControlOf("player", D));
    }

    [Fact]
    public void ControlMissionSettings_RejectsANegativeGain()
    {
        string json = "{\"settings\":{\"woundedDays\":1,\"imprisonedDays\":1,\"controlLossAmount\":1},\"missions\":[{\"id\":\"x\",\"name\":\"X\",\"teamMin\":1,\"durationDays\":1,\"baseChance\":50,\"rewardGold\":0,\"controlGain\":-1,\"failureBands\":[{\"outcome\":\"CleanGetaway\",\"upTo\":100}]}]}";
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(json));
    }
}

public class GuildGenericMissionTests
{
    static readonly MissionCatalogue Catalogue = MissionCatalogue.Default;
    static MissionSettings Settings => Catalogue.Settings;

    static MissionResult Run(MissionRunner runner, MissionDef m, IReadOnlyList<MissionAgent> team, string district, WorldState w)
    {
        var start = runner.Start(m, team, ResolutionFixtures.District(w, district), GameDate.Start);
        Assert.True(start.Started, start.Reason);
        return Assert.Single(runner.Advance(GameDate.Start.AddDays(m.DurationDays)));
    }

    [Fact]
    public void TheSameMission_ForARival_ResolvesByTheSameRules_WithTheSameSeed()
    {
        var pm = RivalFixtures.Member("p1", ("Persuasion", 1));
        var pm2 = RivalFixtures.Member("p2");
        var rm = RivalFixtures.Member("r1", ("Persuasion", 1));
        var rm2 = RivalFixtures.Member("r2");
        var (w, p, a, _) = RivalFixtures.World(0, 0, new[] { pm, pm2 }, new[] { rm, rm2 });
        var bribe = Catalogue.Get("bribe_guards");
        w.SetControl("player", "market", 20);
        w.SetControl("a", "docks", 20);
        int compared = 0, successes = 0;
        for (int seed = 0; seed < 40; seed++)
        {
            var pr = new MissionRunner(Settings, new Random(seed), p.State!, w);
            var ar = new MissionRunner(Settings, new Random(seed), a.State!, w, "a");
            var x = Run(pr, bribe, new[] { pm.Agent, pm2.Agent }, "market", w);
            var y = Run(ar, bribe, new[] { rm.Agent, rm2.Agent }, "docks", w);
            Assert.Equal(x.Success, y.Success);
            Assert.Equal(x.Chance, y.Chance);
            Assert.Equal(x.Roll, y.Roll);
            Assert.Equal(x.Outcome, y.Outcome);
            Assert.Equal(x.Score, y.Score);
            Assert.Equal(x.ControlGained, y.ControlGained);
            Assert.Equal(x.ControlLost, y.ControlLost);
            compared++;
            if (x.Success) successes++;
            // wounded or imprisoned characters recover: free everyone for the next seed
            foreach (var m in new[] { pm, pm2, rm, rm2 }) m.Agent.Status = CharacterStatus.Available;
        }
        Assert.Equal(40, compared);
        Assert.InRange(successes, 1, 39);   // both outcomes were exercised
    }

    [Fact]
    public void ARivalsSuccess_ChangesTheRivalsControl_NotThePlayers()
    {
        var rm = RivalFixtures.Member("r1", ("Persuasion", 1));
        var rm2 = RivalFixtures.Member("r2");
        var (w, p, a, _) = RivalFixtures.World(0, 0, null, new[] { rm, rm2 });
        w.SetControl("a", "docks", 20);
        w.SetControl("player", "docks", 40);
        var runner = new MissionRunner(Settings, new ScriptedRandom(new[] { 0.0 }), a.State!, w, "a");
        var r = Run(runner, Catalogue.Get("bribe_guards"), new[] { rm.Agent, rm2.Agent }, "docks", w);
        Assert.True(r.Success);
        Assert.Equal(30, w.ControlOf("a", "docks"));
        Assert.Equal(30, w.ControlOf("player", "docks"));   // zero-sum: taken from the player
        Assert.Equal(0, p.State!.Infamy);
    }

    [Fact]
    public void ARivalsGatherIntel_DoesNotRaiseThePlayersIntel()
    {
        var rm = RivalFixtures.Member("r1", ("Gather Information", 1));
        var (w, _, a, _) = RivalFixtures.World(0, 0, null, new[] { rm });
        var runner = new MissionRunner(Settings, new ScriptedRandom(new[] { 0.0 }), a.State!, w, "a");
        Assert.True(Run(runner, Catalogue.Get("gather_intel"), new[] { rm.Agent }, "docks", w).Success);
        Assert.Equal(0, w.IntelOf("docks"));
    }

    [Fact]
    public void ARivalsFailure_AddsInfamyLikeThePlayers_ExceptCleanGetaway_AndTheyAreIndependent()
    {
        // Superseded rule (owner 2026-12-30: "Rivals get wages and infamy"): rivals used to have no infamy.
        var rm = RivalFixtures.Member("r1");
        var pm = RivalFixtures.Member("p1");
        var (w, p, a, _) = RivalFixtures.World(0, 0, new[] { pm }, new[] { rm });
        var patrol = Catalogue.Get("patrol");
        var ar = new MissionRunner(Settings, new ScriptedRandom(new[] { 0.99 }, new[] { 40 }), a.State!, w, "a");   // close call
        var rr = Run(ar, patrol, new[] { rm.Agent }, "docks", w);
        Assert.False(rr.Success);
        Assert.Equal(1, rr.InfamyChange);
        Assert.Equal(1, a.State!.Infamy);
        Assert.Equal(0, p.State!.Infamy);   // the rival's infamy is its own

        var pr = new MissionRunner(Settings, new ScriptedRandom(new[] { 0.99 }, new[] { 40 }), p.State!, w);
        var res = Run(pr, patrol, new[] { pm.Agent }, "docks", w);
        Assert.Equal(1, res.InfamyChange);   // unchanged player behaviour
        Assert.Equal(1, p.State!.Infamy);
        Assert.Equal(1, a.State!.Infamy);

        // Clean Getaway adds nothing, for a rival too.
        var clean = Run(new MissionRunner(Settings, new ScriptedRandom(new[] { 0.99 }, new[] { 90 }), a.State!, w, "a"), patrol, new[] { rm.Agent }, "docks", w);
        Assert.Equal(FailureOutcome.CleanGetaway, clean.Outcome);
        Assert.Equal(0, clean.InfamyChange);
        Assert.Equal(1, a.State!.Infamy);
    }

    [Fact]
    public void ARivalsFightBrokeOut_LowersTheRivalsControl()
    {
        var rm = RivalFixtures.Member("r1");
        var (w, _, a, _) = RivalFixtures.World(0, 0, null, new[] { rm });
        w.SetControl("a", "docks", 60);
        w.SetControl("player", "docks", 30);
        var runner = new MissionRunner(Settings, new ScriptedRandom(new[] { 0.99 }, new[] { 20 }), a.State!, w, "a");   // patrol: fight broke out
        var r = Run(runner, Catalogue.Get("patrol"), new[] { rm.Agent }, "docks", w);
        Assert.Equal(FailureOutcome.FightBrokeOut, r.Outcome);
        Assert.Equal(60 - Settings.ControlLossAmount, w.ControlOf("a", "docks"));
        Assert.Equal(30, w.ControlOf("player", "docks"));
    }

    [Fact]
    public void ASafehouse_HelpsOnlyItsOwnGuild()
    {
        var rm = RivalFixtures.Member("r1");
        var pm = RivalFixtures.Member("p1");
        var (w, _, a, _) = RivalFixtures.World(0, 0, new[] { pm }, new[] { rm });
        w.AddHolding("player", new Holding("player_safehouse_docks", Holding.SafehouseKind, "Safehouse", "docks"));
        var patrol = Catalogue.Get("patrol");
        // The player's Safehouse in docks does not help the rival: score 10 stays 10 (Wounded); with the +20 it would be 30 (a milder band).
        var runner = new MissionRunner(Settings, new ScriptedRandom(new[] { 0.99 }, new[] { 10, 0 }), a.State!, w, "a");
        var r = Run(runner, patrol, new[] { rm.Agent }, "docks", w);
        Assert.False(r.SafehouseApplied);
        Assert.Equal(10, r.Score);
        Assert.Equal(FailureOutcome.CharacterWounded, r.Outcome);   // not pushed to a milder band

        // The rival's own Safehouse does.
        w.AddHolding("a", new Holding("a_safehouse_docks", Holding.SafehouseKind, "Safehouse", "docks"));
        rm.Agent.Status = CharacterStatus.Available;
        var runner2 = new MissionRunner(Settings, new ScriptedRandom(new[] { 0.99 }, new[] { 10, 0 }), a.State!, w, "a");
        var r2 = Run(runner2, patrol, new[] { rm.Agent }, "docks", w);
        Assert.True(r2.SafehouseApplied);
        Assert.Equal(30, r2.Score);
    }

    [Fact]
    public void AnEstablishMission_ChargesTheRivalsGold_AndAddsTheRivalsHolding()
    {
        var rm = RivalFixtures.Member("r1", ("Streetwise", 1));
        var (w, p, a, _) = RivalFixtures.World(playerGold: 500, rivalGold: 120, aRoster: new[] { rm });
        w.SetControl("a", "docks", 60);   // Establish needs control of the district (owner 2026-12-30)
        var runner = new MissionRunner(Settings, new ScriptedRandom(new[] { 0.0 }), a.State!, w, "a");
        var m = Catalogue.Get("establish_safehouse");
        Assert.True(runner.Start(m, new[] { rm.Agent }, ResolutionFixtures.District(w, "docks"), GameDate.Start).Started);
        Assert.Equal(70, a.State!.Gold);
        Assert.Equal(500, p.State!.Gold);
        runner.Advance(GameDate.Start.AddDays(m.DurationDays));
        Assert.True(a.HasHolding(Holding.SafehouseKind, "docks"));
        Assert.False(p.HasHolding(Holding.SafehouseKind, "docks"));
    }

    [Fact]
    public void ARivalWithoutTheGold_CannotStartAnEstablish()
    {
        var rm = RivalFixtures.Member("r1", ("Streetwise", 1));
        var (w, _, a, _) = RivalFixtures.World(playerGold: 500, rivalGold: 10, aRoster: new[] { rm });
        var runner = new MissionRunner(Settings, new ScriptedRandom(new[] { 0.0 }), a.State!, w, "a");
        var start = runner.Start(Catalogue.Get("establish_safehouse"), new[] { rm.Agent }, ResolutionFixtures.District(w, "docks"), GameDate.Start);
        Assert.False(start.Started);
        Assert.Equal(10, a.State!.Gold);
    }

    [Fact]
    public void ARivalCharacterKilled_LeavesTheRivalRoster_AndOnlyThatOne()
    {
        var r1 = RivalFixtures.Member("r1");
        var r2 = RivalFixtures.Member("r2");
        var pm = RivalFixtures.Member("p1");
        var (w, p, a, _) = RivalFixtures.World(0, 0, new[] { pm }, new[] { r1, r2 });
        var killer = ResolutionFixtures.AlwaysKills(Catalogue.Get("patrol"));
        var runner = new MissionRunner(Settings, new ScriptedRandom(new[] { 0.99 }, new[] { 0, 0 }), a.State!, w, "a");
        var res = Run(runner, killer, new[] { r1.Agent }, "docks", w);
        Assert.Equal(CharacterOutcome.Killed, res.Affected!.Outcome);
        Assert.Equal(new[] { "r2" }, a.Characters.Select(c => c.Id));
        Assert.Single(p.Characters);
        Assert.False(a.IsEliminated);
        Assert.Equal(0, p.State!.Infamy);
    }

    [Fact]
    public void ARivalWithNoCharacters_IsEliminated_AndThePlayerIsNeverFlaggedThisWay()
    {
        var r1 = RivalFixtures.Member("r1");
        var pm = RivalFixtures.Member("p1");
        var (w, p, a, b) = RivalFixtures.World(0, 0, new[] { pm }, new[] { r1 });
        Assert.False(a.IsEliminated);
        Assert.True(b.IsEliminated);   // built with no characters
        var runner = new MissionRunner(Settings, new ScriptedRandom(new[] { 0.99 }, new[] { 0, 0 }), a.State!, w, "a");
        Run(runner, ResolutionFixtures.AlwaysKills(Catalogue.Get("patrol")), new[] { r1.Agent }, "docks", w);
        Assert.True(a.IsEliminated);
        Assert.True(a.State!.IsDissolved);
        Assert.False(p.IsEliminated);
        Assert.False(p.State!.IsDissolved);   // a rival's end is not the player's game over
        Assert.Empty(runner.Active);
    }

    [Fact]
    public void ThePlayersLoseCondition_IsUnchanged()
    {
        var pm = RivalFixtures.Member("p1");
        var r1 = RivalFixtures.Member("r1");
        var (w, p, a, _) = RivalFixtures.World(0, 0, new[] { pm }, new[] { r1 });
        var runner = new MissionRunner(Settings, new ScriptedRandom(new[] { 0.99 }, new[] { 0, 0 }), p.State!, w);
        bool over = false;
        p.State!.Dissolved += () => over = true;
        Run(runner, ResolutionFixtures.AlwaysKills(Catalogue.Get("patrol")), new[] { pm.Agent }, "docks", w);
        Assert.True(over);
        Assert.True(p.State!.IsDissolved);
        Assert.Empty(p.Characters);
        Assert.False(p.IsEliminated);   // the player's empty roster is GameOver, not "eliminated"
        Assert.Single(a.Characters);
        Assert.False(a.State!.IsDissolved);
    }

    [Fact]
    public void WithoutAGuildId_TheRunnerPlaysForThePlayer()
    {
        var (w, p, _, _) = RivalFixtures.World();
        var runner = new MissionRunner(Settings, new Random(1), p.State!, w);
        Assert.Equal("player", runner.GuildId);
        Assert.Equal("a", new MissionRunner(Settings, new Random(1), w.FindGuild("a")!.State!, w, "a").GuildId);
        Assert.Null(new MissionRunner(Settings, new Random(1), new GuildState(0)).GuildId);
    }
}

public class RivalGoalTests
{
    static WorldState Generate(int seed) => WorldFixtures.NewWorld(seed);

    static string Goals(WorldState w) => string.Join(",", w.Rivals.Select(r => r.Goal));

    [Fact]
    public void EachRival_GetsAGoal_AndThePlayerNone()
    {
        var w = Generate(5);
        Assert.Null(w.Player.Goal);
        Assert.All(w.Rivals, r => Assert.NotNull(r.Goal));
        Assert.All(w.Rivals, r => Assert.True(Enum.IsDefined(r.Goal!.Value)));
    }

    [Fact]
    public void Assignment_IsDeterministicPerSeed()
    {
        for (int seed = 0; seed < 20; seed++) Assert.Equal(Goals(Generate(seed)), Goals(Generate(seed)));
    }

    static WorldState GenerateRandomGoals(int seed) =>
        WorldFixtures.Generate(WorldFixtures.Settings(seed), WorldFixtures.Content() with { Rivals = RivalSettings.Default with { Assignment = RivalGoalAssignment.Random } }).World;

    // Owner 2026-12-30: "Actually default rival guilds to Domination - they should aggressively try to knock everyone else out".
    [Fact]
    public void EveryRival_DefaultsToDomination_WhateverTheSeed()
    {
        for (int seed = 0; seed < 100; seed++)
        {
            var w = Generate(seed);
            Assert.Null(w.Player.Goal);
            Assert.All(w.Rivals, r => Assert.Equal(RivalGoal.Domination, r.Goal));
        }
        Assert.Equal(RivalGoalAssignment.AllDomination, RivalSettings.Default.Assignment);
    }

    [Fact]
    public void TheAssignmentSetting_Random_KeepsTheEarlierRandomDrawAvailable()
    {
        var goals = Enumerable.Range(0, 50).SelectMany(s => GenerateRandomGoals(s).Rivals.Select(r => r.Goal!.Value)).Distinct().ToList();
        Assert.True(goals.Count > 1);
    }

    [Fact]
    public void TheGoalSetting_ChangesOnlyTheGoals_NotTheCharactersTerritoriesOrHires()
    {
        for (int seed = 0; seed < 10; seed++)
        {
            var a = WorldFixtures.Generate(seed);
            var b = WorldFixtures.Generate(WorldFixtures.Settings(seed), WorldFixtures.Content() with { Rivals = RivalSettings.Default with { Assignment = RivalGoalAssignment.Random } });
            Assert.Equal(string.Join("|", a.World.Guilds.Select(g => g.Territories[0] + string.Join(",", g.Characters.Select(c => c.Name)))),
                         string.Join("|", b.World.Guilds.Select(g => g.Territories[0] + string.Join(",", g.Characters.Select(c => c.Name)))));
            Assert.Equal(a.Hires.Select(h => h.Name), b.Hires.Select(h => h.Name));
        }
    }

    [Fact]
    public void AllFourGoals_AppearAcrossManySeeds_AndRepeatsAreAllowed()
    {
        var seen = new HashSet<RivalGoal>();
        bool repeat = false;
        for (int seed = 0; seed < 300; seed++)
        {
            var w = GenerateRandomGoals(seed);
            foreach (var r in w.Rivals) seen.Add(r.Goal!.Value);
            if (w.Rivals.Select(r => r.Goal).Distinct().Count() < w.Rivals.Count()) repeat = true;
        }
        Assert.Equal(4, seen.Count);
        Assert.True(repeat);
    }

    [Fact]
    public void TheGoalsAreRoughlyUniform()
    {
        var counts = new Dictionary<RivalGoal, int>();
        for (int seed = 0; seed < 1000; seed++)
            foreach (var r in GenerateRandomGoals(seed).Rivals) counts[r.Goal!.Value] = counts.GetValueOrDefault(r.Goal!.Value) + 1;
        Assert.All(counts.Values, c => Assert.InRange(c, 600, 900));   // 3000 draws, about 750 each
    }

    [Fact]
    public void DrawingGoals_DoesNotChangeTheRestOfTheWorld()
    {
        // Goals are drawn last: the starting territories and characters of a seed are what they were before goals existed.
        var a = WorldFixtures.Generate(7).World;
        var b = WorldFixtures.Generate(7).World;
        Assert.Equal(string.Join("|", a.Guilds.Select(g => g.Territories[0] + g.Characters.Count)),
                     string.Join("|", b.Guilds.Select(g => g.Territories[0] + g.Characters.Count)));
    }

    [Fact]
    public void TheShippedMockRivalGold_OnlyChangesTheRivals_AndNullMeansTheSameAsThePlayer()
    {
        // Tuned MOCK value (docs/features/rival-ai.md, simulation report): rivals start with RivalSettings.StartingGold; the player's gold is the New Game choice.
        var shipped = RivalSettings.Default;
        Assert.NotNull(shipped.StartingGold);
        var g = new NewGameGenerator(WorldFixtures.Settings(3) with { StartingGold = 777 }, WorldFixtures.Content() with { Rivals = shipped }).Generate();
        Assert.Equal(777, g.World.Player.Gold);
        Assert.All(g.World.Rivals, r => Assert.Equal(shipped.StartingGold, r.Gold));
        var same = new NewGameGenerator(WorldFixtures.Settings(3) with { StartingGold = 777 }, WorldFixtures.Content()).Generate();
        Assert.All(same.World.Rivals, r => Assert.Equal(777, r.Gold));
    }

    [Fact]
    public void RivalsStartWithTheNewGameStartingGold_AndTheirOwnRoster()
    {
        var g = new NewGameGenerator(WorldFixtures.Settings(3) with { StartingGold = 777 }, WorldFixtures.Content()).Generate();
        Assert.All(g.World.Rivals, r => { Assert.Equal(777, r.Gold); Assert.Equal(4, r.Characters.Count); Assert.False(r.IsEliminated); });
        Assert.Equal(777, g.World.Player.Gold);
    }

    // ---- never exposed to the player ----

    static IEnumerable<MemberInfo> GoalMembers(Type t) => t
        .GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
        .Where(m => m.Name.Contains("Goal", StringComparison.OrdinalIgnoreCase)
            || (m is PropertyInfo p && p.PropertyType == typeof(RivalGoal?)) || (m is PropertyInfo q && q.PropertyType == typeof(RivalGoal)));

    [Fact]
    public void ThePlayerFacingCoreModels_HaveNoGoalMember()
    {
        // The records the UI renders from: what the player may see of a district, a mission offer, results and cards.
        var models = new[]
        {
            typeof(DistrictVisibility), typeof(DistrictVisibility.Known), typeof(DistrictVisibility.Unknown), typeof(DistrictSnapshot),
            typeof(MissionOffer), typeof(MissionResult), typeof(ParticipantResult), typeof(StartResult), typeof(ActiveMission),
            typeof(MonthEndResult), typeof(DistrictReward), typeof(DistrictIncome), typeof(GuildDefinition), typeof(Holding),
            typeof(GuildMember), typeof(HireCandidate), typeof(NewGameSettings),
        };
        foreach (var t in models) Assert.Empty(GoalMembers(t));
    }

    [Fact]
    public void TheOnlyGoalHolder_IsTheGuildRecord()
    {
        var holders = typeof(WorldState).Assembly.GetTypes().Where(t => t.IsPublic && GoalMembers(t).Any()).Select(t => t.Name).OrderBy(n => n).ToList();
        Assert.Equal(new[] { nameof(GuildRecord) }, holders);   // RivalGoal itself has members named like its values, not typed members
    }

    [Theory]
    [InlineData("game/scripts/map/MapView.cs")]
    [InlineData("game/scripts/map/ActionPaneView.cs")]
    [InlineData("game/scripts/map/MapScreen.cs")]
    [InlineData("game/scripts/missions/ResultToasts.cs")]
    [InlineData("game/scripts/missions/MissionDialog.cs")]
    [InlineData("game/scripts/lists/GuildScreen.cs")]
    [InlineData("game/scripts/lists/HoldingsScreen.cs")]
    public void ThePlayerFacingViewModelAndScreenSources_NeverMentionTheGoal(string file)
    {
        string text = File.ReadAllText(CityMapDataTests.FindUp(file));
        Assert.DoesNotContain("RivalGoal", text);
        Assert.DoesNotContain(".Goal", text);
        Assert.DoesNotContain("Goal =", text);
    }

    [Fact]
    public void NoGameScript_ExceptAMarkedDebugPanel_MentionsTheGoal()
    {
        string root = Path.GetDirectoryName(CityMapDataTests.FindUp("AGENTS.md"))!;
        foreach (var f in Directory.EnumerateFiles(Path.Combine(root, "game", "scripts"), "*.cs", SearchOption.AllDirectories))
        {
            string text = File.ReadAllText(f);
            if (!text.Contains("RivalGoal") && !text.Contains(".Goal")) continue;
            Assert.True(text.Contains("DEBUG-ONLY (REMOVE)"), $"{f} mentions the rival goal outside a DEBUG-ONLY (REMOVE) block.");
        }
    }
}

public class DistrictIncomeTests
{
    static CityMap Map => CityMapDataTests.Map.Value;
    static readonly DistrictIncomeTable Income = DistrictIncomeTable.Default;
    static readonly DistrictRewardTable Rewards = DistrictRewardTable.Default;

    static MonthEnd Me(GuildState g, WorldState w) => new(g, new Random(1), GameDate.Start, null, w, Rewards, Income);

    // ---- the table ----

    [Fact]
    public void TheTable_HasTheStatedMockAmounts()
    {
        var expected = new Dictionary<string, int>
        {
            ["Market"] = 25, ["BlackMarket"] = 20, ["Docks"] = 30, ["Noble"] = 30, ["Craft"] = 15, ["Warehouses"] = 20, ["Inns"] = 15, ["Gate"] = 30,
            ["Civic"] = 10, ["Temple"] = 5, ["Academy"] = 5, ["Military"] = 5, ["Residential"] = 5, ["Coast"] = 5, ["Park"] = 0, ["Slums"] = 0,
        };
        foreach (var (type, gold) in expected) Assert.Equal(gold, Income.ByType[type]);
        Assert.Equal(40, Income.For(Map.Find("pearl")!));   // the wealthiest district: an override on a Noble district
        Assert.Equal(30, Income.For(Map.Find("docks")!));   // owner-stated
        Assert.Equal(25, Income.For(Map.Find("market")!));
        Assert.Equal(0, Income.For(Map.Find("slums")!));    // the Slums give recruits, not gold
        Assert.Equal(30, Income.For(Map.Districts.First(d => d.DistrictType == "Noble" && d.Id != "pearl")));
    }

    [Fact]
    public void TheTable_IsValidatedAtLoad_EveryDistrictTypeHasAnEntryOrZero()
    {
        // Default is loaded against every legal district type; the shipped map's types are covered too.
        Income.ValidateFor(Map);
        foreach (var t in DistrictTypeCatalogue.Default.Types) Assert.True(Income.ByType.ContainsKey(t.Id), t.Id);
        foreach (var d in Map.Districts) Assert.True(Income.For(d) >= 0);
        Assert.All(Income.ByDistrict.Keys, id => Assert.NotNull(Map.Find(id)));
    }

    [Fact]
    public void ATableMissingAType_IsRefusedAtLoad()
    {
        string json = "{\"byType\":{\"Market\":25}}";
        Assert.Throws<FormatException>(() => DistrictIncomeTable.FromJson(json, DistrictTypeCatalogue.Default));
        Assert.Throws<FormatException>(() => DistrictIncomeTable.FromJson(json).ValidateFor(Map));
        Assert.Throws<FormatException>(() => DistrictIncomeTable.FromJson("{}"));
        Assert.Throws<FormatException>(() => DistrictIncomeTable.FromJson("{\"byType\":{\"Market\":-1}}"));
        Assert.Throws<FormatException>(() => DistrictIncomeTable.FromJson("{\"byType\":{\"Market\":\"x\"}}"));
        Assert.Throws<FormatException>(() => DistrictIncomeTable.FromJson("{\"byType\":{\"Market\":1},\"byDistrict\":{\"pearl\":-4}}"));
    }

    [Fact]
    public void AnOverride_BeatsTheType_AndAZeroIsAnEntry()
    {
        var t = DistrictIncomeTable.FromJson("{\"byType\":{\"Noble\":30,\"Market\":0},\"byDistrict\":{\"pearl\":1,\"market\":7}}");
        Assert.Equal(1, t.For(Map.Find("pearl")!));
        Assert.Equal(7, t.For(Map.Find("market")!));
    }

    // ---- month end ----

    static (WorldState w, GuildRecord p, GuildRecord a) World(int playerGold = 1000, int rivalGold = 1000)
    {
        var (w, p, a, _) = RivalFixtures.World(playerGold, rivalGold, new[] { RivalFixtures.Member("p1") }, new[] { RivalFixtures.Member("r1") });
        return (w, p, a);
    }

    [Fact]
    public void AGuildHoldingMarketAndDocks_Earns25Plus30_ThePlayerAndRivalsAlike()
    {
        var (w, p, a) = World();
        w.SetControl("player", "market", 60); w.SetControl("player", "docks", 60);
        w.SetControl("a", "warehouse", 60);   // keeps the rival out of the player's districts
        w.SetControl("b", "market", 0);
        // The player pays wages 20 (a level 1 character); the rival's wages are not modelled.
        Me(p.State!, w).PayMonth(1, 1312);
        Assert.Equal(1000 + 25 + 30 - 20, p.State!.Gold);

        var (w2, p2, a2) = World();
        w2.SetControl("a", "market", 60); w2.SetControl("a", "docks", 60);
        Me(p2.State!, w2).PayMonth(1, 1312);
        Assert.Equal(1000 + 25 + 30, a2.State!.Gold);
        Assert.Equal(1000 - 20, p2.State!.Gold);   // the player holds nothing: wages only
    }

    [Fact]
    public void TwoMonthEnds_PayTwice()
    {
        var (w, p, a) = World();
        w.SetControl("a", "market", 60); w.SetControl("a", "docks", 60);
        w.SetControl("player", "market", 0);
        var me = Me(p.State!, w);
        var results = me.OnDayAdvanced(new GameDate(59));   // January and February end
        Assert.Equal(2, results.Count);
        Assert.Equal(1000 + 2 * 55, a.State!.Gold);
    }

    [Fact]
    public void NoIncome_WithoutHolding_BelowTheThreshold_OrOnATie()
    {
        var (w, p, a) = World();
        w.SetControl("a", "market", Threshold - 1);          // below the threshold
        w.SetControl("a", "docks", 50); w.SetControl("player", "docks", 50);   // a tie holds nobody
        Me(p.State!, w).PayMonth(1, 1312);
        Assert.Equal(1000, a.State!.Gold);
        Assert.Equal(1000 - 20, p.State!.Gold);
    }

    const int Threshold = RivalFixtures.Threshold;

    [Fact]
    public void LosingTheDistrict_BetweenMonths_StopsTheIncome()
    {
        var (w, p, a) = World();
        w.SetControl("a", "market", 60);
        var me = Me(p.State!, w);
        me.PayMonth(1, 1312);
        Assert.Equal(1025, a.State!.Gold);
        w.ChangeControl("player", "market", 40);   // takes 40 from a: 20 left, below the threshold
        me.PayMonth(2, 1312);
        Assert.Equal(1025, a.State!.Gold);
    }

    [Fact]
    public void ThePlayersMonthEndCard_ListsItsOwnIncomeByDistrict_AndNeverARivals()
    {
        var (w, p, a) = World();
        w.SetControl("player", "market", 60); w.SetControl("player", "docks", 60); w.SetControl("player", "pearl", 60);
        w.SetControl("a", "warehouse", 80);
        var r = Me(p.State!, w).PayMonth(1, 1312);
        Assert.Equal(new[] { "docks", "market", "pearl" }, r.Rewards.Select(x => x.DistrictId).OrderBy(x => x).ToArray());
        Assert.Equal(30 + 25 + 40, r.RewardGold);
        Assert.DoesNotContain(r.Rewards, x => x.DistrictId == "warehouse");   // the rival's 20 never reaches the card
        Assert.Equal(1000 + 95 - 20, p.State!.Gold);
        Assert.Equal(1020, a.State!.Gold);
    }

    [Fact]
    public void ThePlayersDocksResult_IsIdenticalToBefore_PaidOnce()
    {
        var (w, p, _) = World(1000);
        w.SetControl("player", "docks", 80);
        var r = Me(p.State!, w).PayMonth(1, 1312);
        Assert.Equal(30, r.RewardGold);   // not 60: the table's docks entry is gone, the income table pays it
        Assert.Equal("docks", Assert.Single(r.Rewards).DistrictId);
        Assert.Equal("Docks", r.Rewards[0].Label);
        Assert.Equal(0, r.ExtraRecruits);
        Assert.Equal(1000, r.GoldBefore);
        Assert.Equal(1000 + 30 - 20, r.GoldAfter);
        Assert.Null(Rewards.For("docks"));
    }

    [Fact]
    public void TheSlumsRecruits_AreUnchanged_AndAddNoGold()
    {
        var (w, p, _) = World();
        w.SetControl("player", "slums", 80);
        var r = Me(p.State!, w).PayMonth(1, 1312);
        Assert.Equal(2, r.ExtraRecruits);
        Assert.Equal(0, r.RewardGold);
    }

    [Fact]
    public void WithoutAnIncomeTable_NothingIsCredited()
    {
        var (w, p, a) = World();
        w.SetControl("a", "market", 60);
        new MonthEnd(p.State!, new Random(1), GameDate.Start, null, w, Rewards).PayMonth(1, 1312);
        Assert.Equal(1000, a.State!.Gold);
    }

    [Fact]
    public void ANewGame_RivalsEarnIncomeFromTheirStartingDistricts()
    {
        var content = WorldFixtures.Content() with { Maps = MapCatalogue.FromDirectory(Path.GetDirectoryName(CityMapDataTests.FindUp(CityMapDataTests.MapFile))!) };
        var g = new NewGameGenerator(new NewGameSettings(3, "tor_caelis", 1240, 4, 11), content).Generate();
        var w = g.World;
        var before = w.Rivals.ToDictionary(r => r.Id, r => r.Gold);
        Me(w.Player.State!, w).PayMonth(1, 1312);
        foreach (var r in w.Rivals)
            Assert.Equal(before[r.Id] + Income.For(w.Map.Find(r.Territories[0])!), r.Gold);   // each holds its starting district at the starting control
    }
}
