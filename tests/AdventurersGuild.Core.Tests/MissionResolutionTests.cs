using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>Shared fixtures for the mission resolution tests (docs/features/mission-resolution.md). Values are MOCK or arbitrary.</summary>
static class ResolutionFixtures
{
    static readonly AbilityScores Scores = new(10, 10, 10, 10, 10, 10);

    public static MissionAgent Agent(string id, params (string skill, int level)[] skills) =>
        new(id, id.ToUpperInvariant(), CharacterProgression.NewHire(skills.Select(s => new KeyValuePair<string, int>(s.skill, s.level))));

    public static GuildMember Member(string id, params (string skill, int level)[] skills) =>
        new(id, id.ToUpperInvariant(), 7, Scores,
            CharacterProgression.NewHire(skills.Select(s => new KeyValuePair<string, int>(s.skill, s.level))));

    public static readonly MissionDistrict Any = new("d", "T");

    public static MissionDef Mock(string id) => MissionCatalogue.Default.Get(id);

    /// <summary>The mission without optional skills, as in the documentation's worked examples.</summary>
    public static MissionDef NoOpt(string id) => Mock(id) with { OptionalSkills = Array.Empty<string>() };

    /// <summary>The same mission with a failure table that is Killed up to 100 (a test double: the catalogue would refuse it).</summary>
    public static MissionDef AlwaysKills(MissionDef m) => m with { FailureBands = new[] { new FailureBand(FailureOutcome.CharacterKilled, 100) } };

    public static MissionDistrict District(WorldState w, string id) => new(id, w.Map.Find(id)!.DistrictType);

    /// <summary>A world on the shipped map with the player guild (guild state holding <paramref name="gold"/> and the given roster) and one rival.</summary>
    public static (WorldState world, GuildState guild) World(int gold, params GuildMember[] roster)
    {
        var guild = new GuildState(gold, roster);
        var player = new GuildRecord(new GuildDefinition("player", "You", "8e44c9"), true, Array.Empty<GuildMember>(), guild);
        var rival = new GuildRecord(new GuildDefinition("rival", "Rival", "c0392b"), false, Array.Empty<GuildMember>());
        var w = new WorldState(CityMapDataTests.Map.Value, new WorldSettings(50, 100, 5), new[] { player, rival }, 1, GameDate.Start);
        w.AddHolding("player", new Holding("player_hq", Holding.HeadquartersKind, Holding.HeadquartersName, "slums"));
        return (w, guild);
    }
}

public class SuccessChanceTests
{
    static MissionAgent Agent(string id, params (string, int)[] skills) => ResolutionFixtures.Agent(id, skills);
    static ChanceBreakdown Chance(MissionDef m, params MissionAgent[] team) => MissionChance.SuccessChance(m, team, ResolutionFixtures.Any);

    [Fact]
    public void Base_IsFifty_AndEightyForGatherIntel()
    {
        Assert.Equal(50, Chance(ResolutionFixtures.Mock("pickpocket"), Agent("a", ("Thievery", 1))).Total);
        Assert.Equal(80, Chance(ResolutionFixtures.Mock("gather_intel"), Agent("a", ("Gather Information", 1))).Total);
        Assert.Equal(50, Chance(ResolutionFixtures.Mock("establish_safehouse"), Agent("a", ("Streetwise", 1))).Base);
        Assert.Equal(50, Chance(ResolutionFixtures.Mock("establish_storehouse"), Agent("a", ("Persuasion", 1))).Base);
    }

    [Theory]
    [InlineData(1, 50)]   // at the minimum
    [InlineData(2, 70)]
    [InlineData(3, 90)]
    public void EachLevelAboveTheMinimum_AddsTwenty(int level, int expected)
    {
        var m = ResolutionFixtures.NoOpt("pickpocket");   // Thievery 1+
        var b = Chance(m, Agent("a", ("Thievery", level)));
        Assert.Equal(expected, b.Total);
        Assert.Equal(level, b.Requirements.Single().BestLevel);
    }

    [Fact]
    public void ALevelBelowTheMinimum_SubtractsNothing()
    {
        Assert.Equal(50, Chance(ResolutionFixtures.NoOpt("pickpocket"), Agent("a")).Total);
    }

    [Fact]
    public void OnlyTheBestCharacterCountsPerSkill_AndLevelsDoNotAdd()
    {
        var heist = ResolutionFixtures.NoOpt("heist");   // Lockpicking 2, Intimidation 1, team 2
        // two level-1 characters do not become level 2: no bonus, and Lockpicking stays at best level 1
        var two = Chance(heist, Agent("a", ("Lockpicking", 1), ("Intimidation", 1)), Agent("b", ("Lockpicking", 1)));
        Assert.Equal(50, two.Total);
        Assert.Equal(1, two.Requirements[0].BestLevel);
        // Lockpicking 3 and 2 together: only the 3 counts (+20), not 3 + 2
        var best = Chance(heist, Agent("a", ("Lockpicking", 3)), Agent("b", ("Lockpicking", 2), ("Intimidation", 1)));
        Assert.Equal(70, best.Total);
        Assert.Equal(20, best.Requirements[0].Bonus);
        Assert.Equal(0, best.Requirements[1].Bonus);
        // different characters may cover different skills
        var split = Chance(heist, Agent("a", ("Lockpicking", 2)), Agent("b", ("Intimidation", 3)));
        Assert.Equal(90, split.Total);
    }

    [Fact]
    public void AnOptionalSkill_AddsAFlatTwenty_NotPerLevel_AndOncePerSkill()
    {
        var heist = ResolutionFixtures.Mock("heist");   // MOCK optional: Acrobatics, Disguise
        var minimum = new[] { Agent("a", ("Lockpicking", 2), ("Intimidation", 1)), Agent("b") };
        Assert.Equal(50, Chance(heist, minimum).Total);
        var one = Chance(heist, Agent("a", ("Lockpicking", 2), ("Intimidation", 1), ("Acrobatics", 1)), Agent("b"));
        Assert.Equal(70, one.Total);
        var three = Chance(heist, Agent("a", ("Lockpicking", 2), ("Intimidation", 1), ("Acrobatics", 3)), Agent("b"));
        Assert.Equal(70, three.Total);   // level 3 is not more than level 1
        var both = Chance(heist, Agent("a", ("Lockpicking", 2), ("Intimidation", 1), ("Acrobatics", 1)), Agent("b", ("Acrobatics", 2), ("Disguise", 1)));
        Assert.Equal(90, both.Total);   // two skills, 20 each; the second Acrobatics character adds nothing
        Assert.Equal(new[] { true, true }, both.Optional.Select(o => o.Covered));
        Assert.Equal(40, both.OptionalBonusTotal);
    }

    [Theory]
    [InlineData(1, 0, 50)]
    [InlineData(2, 1, 60)]
    [InlineData(3, 2, 65)]
    [InlineData(4, 3, 70)]
    public void Extras_AddTenThenFiveThenFive(int assigned, int extras, int expected)
    {
        var m = ResolutionFixtures.NoOpt("pickpocket");   // team 1
        var team = Enumerable.Range(0, assigned).Select(i => Agent("c" + i, ("Thievery", 1))).ToArray();
        var b = Chance(m, team);
        Assert.Equal(extras, b.Extras);
        Assert.Equal(expected, b.Total);
        Assert.Equal(new[] { 0, 10, 15, 20 }[extras], b.ExtrasBonus);
    }

    [Fact]
    public void ACharacterBeyondTheTeamSize_CountsAsAnExtra_WhateverTheirSkills()
    {
        var m = ResolutionFixtures.NoOpt("pickpocket");
        var useless = Chance(m, Agent("a", ("Thievery", 1)), Agent("b"));
        Assert.Equal(60, useless.Total);
        Assert.Equal(0, useless.RequirementsBonus);
        // the extra does not need to be the one with the skill: the order of the list does not matter
        Assert.Equal(60, Chance(m, Agent("b"), Agent("a", ("Thievery", 1))).Total);
        // a bigger team size: only characters beyond teamMin are extras (Heist needs 2)
        var heist = ResolutionFixtures.NoOpt("heist");
        Assert.Equal(0, Chance(heist, Agent("a", ("Lockpicking", 2), ("Intimidation", 1)), Agent("b")).Extras);
        Assert.Equal(1, Chance(heist, Agent("a", ("Lockpicking", 2), ("Intimidation", 1)), Agent("b"), Agent("c")).Extras);
    }

    [Fact]
    public void AFourthExtra_IsRefused_ByTheChance_ByCoverageAndByStart()
    {
        var m = ResolutionFixtures.NoOpt("pickpocket");   // team 1: at most 4
        var five = Enumerable.Range(0, 5).Select(i => Agent("c" + i, ("Thievery", 1))).ToList();
        Assert.Throws<ArgumentException>(() => MissionChance.SuccessChance(m, five, ResolutionFixtures.Any));
        Assert.Equal(4, m.TeamMax);
        var report = MissionCoverage.Evaluate(m, five);
        Assert.False(report.CanStart);
        Assert.Contains("Takes at most 4 characters", report.Problems);
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new Random(1), new GuildState(0));
        var start = runner.Start(m, five, new MissionDistrict("market", "Market"), GameDate.Start);
        Assert.False(start.Started);
        Assert.Contains("at most 4", start.Reason);
        Assert.All(five, a => Assert.True(a.Status.IsAvailable));
        Assert.Throws<ArgumentOutOfRangeException>(() => MissionChance.ExtrasBonus(4));
    }

    [Fact]
    public void TheTotal_IsClampedToOneHundred_AndToZero()
    {
        var heist = ResolutionFixtures.Mock("heist");
        var all = Chance(heist, Agent("a", ("Lockpicking", 3), ("Intimidation", 3), ("Acrobatics", 1), ("Disguise", 1)), Agent("b"), Agent("c"), Agent("d"), Agent("e"));
        Assert.True(all.Raw > 100);
        Assert.Equal(100, all.Total);
        var low = ResolutionFixtures.Mock("pickpocket") with { BaseChance = -30 };
        var b = Chance(low, Agent("a", ("Thievery", 1)));
        Assert.Equal(-30, b.Raw);
        Assert.Equal(0, b.Total);
    }

    [Fact]
    public void TheHeistWorkedExample_FromTheDocs_Is105ClampedTo100()
    {
        // docs/features/mission-resolution.md: Heist (Lockpicking 2, Intimidation 1; optional Stealth), team 2, four assigned.
        var heist = ResolutionFixtures.Mock("heist") with { OptionalSkills = new[] { "Stealth" } };
        var b = Chance(heist,
            Agent("a", ("Lockpicking", 3), ("Intimidation", 1), ("Stealth", 1)), Agent("b"), Agent("c"), Agent("d"));
        Assert.Equal(50, b.Base);
        Assert.Equal(20, b.Requirements[0].Bonus);   // Lockpicking 3 against 2
        Assert.Equal(0, b.Requirements[1].Bonus);    // Intimidation 1 against 1
        Assert.Equal(20, b.OptionalBonusTotal);
        Assert.Equal(2, b.Extras);
        Assert.Equal(15, b.ExtrasBonus);
        Assert.Equal(105, b.Raw);
        Assert.Equal(100, b.Total);
    }

    [Fact]
    public void TheOtherWorkedExamples_FromTheDocs()
    {
        var heist = ResolutionFixtures.NoOpt("heist");
        Assert.Equal(50, Chance(heist, Agent("a", ("Lockpicking", 2), ("Intimidation", 1)), Agent("b")).Total);
        Assert.Equal(90, Chance(ResolutionFixtures.NoOpt("pickpocket"), Agent("a", ("Thievery", 3))).Total);
        Assert.Equal(70, Chance(ResolutionFixtures.NoOpt("assassinate_official"), Agent("a", ("Poisons", 1), ("Stealth", 3)), Agent("b")).Total);
        Assert.Equal(65, Chance(ResolutionFixtures.NoOpt("patrol"), Agent("a"), Agent("b"), Agent("c")).Total);
        var root = ResolutionFixtures.NoOpt("root_out_enemy_holding");
        var six = Enumerable.Range(0, 6).Select(i => Agent("c" + i, ("Combat: Melee Weapons", 1))).ToList();
        Assert.Equal(70, MissionChance.SuccessChance(root, six, ResolutionFixtures.Any).Total);
        Assert.Throws<ArgumentException>(() => MissionChance.SuccessChance(root, six.Append(Agent("x")).ToList(), ResolutionFixtures.Any));
        Assert.Equal(80, Chance(ResolutionFixtures.NoOpt("establish_storehouse"), Agent("a", ("Persuasion", 2)), Agent("b")).Total);
    }

    [Fact]
    public void IsPure_TheSameInputsGiveTheSameBreakdown_AndNothingChanges()
    {
        var m = ResolutionFixtures.Mock("heist");
        var team = new[] { Agent("a", ("Lockpicking", 3), ("Intimidation", 2), ("Acrobatics", 1)), Agent("b") };
        var first = Chance(m, team);
        var second = Chance(m, team);
        Assert.Equal(first.Total, second.Total);
        Assert.Equal(first.Raw, second.Raw);
        Assert.All(team, a => Assert.True(a.Status.IsAvailable));
        Assert.Equal(0, team[0].Progress.MissionsAttempted);
    }
}

public class FailureResolutionTests
{
    static MissionAgent Agent(string id, params (string, int)[] skills) => ResolutionFixtures.Agent(id, skills);
    static readonly MissionDistrict Slums = new("slums", "Slums");
    static MissionSettings Settings => MissionCatalogue.Default.Settings;

    /// <summary>A scripted failing run: success roll 0.99 (fails whatever the chance below 99), then the given ints.</summary>
    static ScriptedRandom Fail(params int[] ints) => new(new[] { 0.99 }, ints);

    static MissionResult Run(MissionDef m, Random rng, IReadOnlyList<MissionAgent> team, GuildState? guild = null, WorldState? world = null, MissionDistrict? district = null)
    {
        var g = guild ?? new GuildState(0);
        var runner = new MissionRunner(Settings, rng, g, world);
        var d = district ?? Slums;
        var start = runner.Start(m, team, d, GameDate.Start);
        Assert.True(start.Started, start.Reason);
        return Assert.Single(runner.Advance(GameDate.Start.AddDays(m.DurationDays)));
    }

    static MissionDef Patrol => ResolutionFixtures.Mock("patrol");     // MOCK bands: Wounded 10, Fight 25, Close 60, Clean 100
    static MissionDef Heist => ResolutionFixtures.Mock("heist");       // MOCK bands: Killed 5, Captured 25, Wounded 40, Fight 55, Close 75, Clean 100

    public static IEnumerable<object[]> EveryBand() =>
        MissionCatalogue.Default.Missions.SelectMany(m => m.FailureBands.Select(b => new object[] { m.Id, b.Outcome, b.UpTo }));

    [Theory]
    [MemberData(nameof(EveryBand))]
    public void EveryBandBoundary_ScoreOnTheBoundIsInTheBand_OneAboveIsInTheNext(string id, FailureOutcome outcome, int upTo)
    {
        var m = ResolutionFixtures.Mock(id);
        Assert.Equal(outcome, m.OutcomeFor(upTo));
        int i = m.FailureBands.ToList().FindIndex(b => b.Outcome == outcome);
        if (i + 1 < m.FailureBands.Count) Assert.Equal(m.FailureBands[i + 1].Outcome, m.OutcomeFor(upTo + 1));
        if (i == 0) Assert.Equal(outcome, m.OutcomeFor(0));   // the first band starts at 0
    }

    [Theory]
    [InlineData(0, FailureOutcome.CharacterKilled)]
    [InlineData(5, FailureOutcome.CharacterKilled)]
    [InlineData(6, FailureOutcome.CharacterCaptured)]
    [InlineData(25, FailureOutcome.CharacterCaptured)]
    [InlineData(26, FailureOutcome.CharacterWounded)]
    [InlineData(40, FailureOutcome.CharacterWounded)]
    [InlineData(41, FailureOutcome.FightBrokeOut)]
    [InlineData(55, FailureOutcome.FightBrokeOut)]
    [InlineData(56, FailureOutcome.CloseCall)]
    [InlineData(75, FailureOutcome.CloseCall)]
    [InlineData(76, FailureOutcome.CleanGetaway)]
    [InlineData(100, FailureOutcome.CleanGetaway)]
    public void Heist_ScoreMapsToTheDocumentedBand_ThroughTheRunner(int score, FailureOutcome expected)
    {
        var heist = Heist;
        var team = new[] { Agent("a", ("Lockpicking", 2), ("Intimidation", 1)), Agent("b") };
        var guild = new GuildState(0, new[] { ResolutionFixtures.Member("a"), ResolutionFixtures.Member("b"), ResolutionFixtures.Member("z") });
        var result = Run(heist, Fail(score, 0), team, guild, district: new MissionDistrict("pearl", "Noble"));
        Assert.Equal(expected, result.Outcome);
        Assert.Equal(score, result.Score);
        Assert.False(result.SafehouseApplied);
    }

    [Fact]
    public void ABandTable_IsValidatedAtLoad_AndAMissionWithoutKilledNeverKills()
    {
        foreach (var m in MissionCatalogue.Default.Missions.Where(m => m.FailureBands.All(b => b.Outcome != FailureOutcome.CharacterKilled)))
            for (int s = 0; s <= 100; s++)
                Assert.NotEqual(FailureOutcome.CharacterKilled, m.OutcomeFor(s));
        // and through the runner: 300 seeded failures of a mission without a Killed band never remove anyone
        var pickpocket = ResolutionFixtures.Mock("pickpocket") with { BaseChance = 0 };
        for (int seed = 0; seed < 300; seed++)
        {
            var member = ResolutionFixtures.Member("a", ("Thievery", 1));
            var guild = new GuildState(0, new[] { member, ResolutionFixtures.Member("b") });
            var result = Run(pickpocket, new Random(seed), new[] { member.Agent }, guild);
            Assert.NotEqual(FailureOutcome.CharacterKilled, result.Outcome);
            Assert.Equal(2, guild.Roster.Count);
        }
    }

    [Fact]
    public void ASafehouseInTheDistrict_ShiftsAScoreOfTenToALessSevereOutcome()
    {
        var (world, guild) = ResolutionFixtures.World(0, ResolutionFixtures.Member("a"));
        var member = guild.Roster[0].Agent;
        var plain = Run(Patrol, Fail(10, 0), new[] { member }, guild, world, new MissionDistrict("slums", "Slums"));
        Assert.Equal(FailureOutcome.CharacterWounded, plain.Outcome);   // patrol: Wounded 0 to 10
        Assert.False(plain.SafehouseApplied);

        world.AddHolding("player", new Holding("player_safehouse_slums", Holding.SafehouseKind, "Safehouse", "slums"));
        member.Status = CharacterStatus.Available;
        var guarded = Run(Patrol, Fail(10, 0), new[] { member }, guild, world, new MissionDistrict("slums", "Slums"));
        Assert.True(guarded.SafehouseApplied);
        Assert.Equal(30, guarded.Score);                                // 10 + 20
        Assert.Equal(FailureOutcome.CloseCall, guarded.Outcome);        // patrol: Close Call 26 to 60
        Assert.Null(guarded.Affected);
    }

    [Fact]
    public void TheSafehouseScore_IsCappedAtOneHundred()
    {
        var (world, guild) = ResolutionFixtures.World(0, ResolutionFixtures.Member("a"));
        world.AddHolding("player", new Holding("player_safehouse_slums", Holding.SafehouseKind, "Safehouse", "slums"));
        var member = guild.Roster[0].Agent;
        foreach (var roll in new[] { 85, 100 })
        {
            member.Status = CharacterStatus.Available;
            var r = Run(Patrol, Fail(roll), new[] { member }, guild, world, new MissionDistrict("slums", "Slums"));
            Assert.Equal(100, r.Score);
            Assert.Equal(FailureOutcome.CleanGetaway, r.Outcome);
            Assert.True(r.SafehouseApplied);
        }
    }

    [Fact]
    public void OnlyThePlayersSafehouseInThatDistrictCounts()
    {
        var (world, guild) = ResolutionFixtures.World(0, ResolutionFixtures.Member("a"));
        world.AddHolding("player", new Holding("player_safehouse_docks", Holding.SafehouseKind, "Safehouse", "docks"));   // another district
        world.AddHolding("rival", new Holding("rival_safehouse_slums", Holding.SafehouseKind, "Safehouse", "slums"));     // another guild
        world.AddHolding("player", new Holding("player_storehouse_slums", Holding.StorehouseKind, "Storehouse", "slums")); // another kind
        var r = Run(Patrol, Fail(10, 0), new[] { guild.Roster[0].Agent }, guild, world, new MissionDistrict("slums", "Slums"));
        Assert.False(r.SafehouseApplied);
        Assert.Equal(10, r.Score);
    }

    [Fact]
    public void TheScore_IsRolledFromZeroToOneHundred_Inclusive_AndIsDeterministicForASeed()
    {
        var seen = new HashSet<int>();
        for (int seed = 0; seed < 2000; seed++)
            seen.Add(Run(Patrol with { BaseChance = 0 }, new Random(seed), new[] { Agent("a") }).Score);
        Assert.Equal(0, seen.Min());
        Assert.Equal(100, seen.Max());
        Assert.Equal(101, seen.Count);

        string Log(int seed)
        {
            var r = Run(Heist with { BaseChance = 0 }, new Random(seed), new[] { Agent("a", ("Lockpicking", 2), ("Intimidation", 1)), Agent("b") },
                new GuildState(0, new[] { ResolutionFixtures.Member("a"), ResolutionFixtures.Member("b"), ResolutionFixtures.Member("c") }),
                district: new MissionDistrict("pearl", "Noble"));
            return $"{r.Outcome}:{r.Score}:{r.Affected?.CharacterId}:{r.Chance}:{r.Roll:R}:{r.InfamyChange}";
        }
        Assert.Equal(Log(42), Log(42));
        Assert.Contains(Enumerable.Range(0, 20), s => Log(s) != Log(42));
    }

    [Fact]
    public void CleanGetawayAndCloseCall_ChangeNothing_ExceptTheCloseCallMessage()
    {
        var member = ResolutionFixtures.Member("a");
        var guild = new GuildState(0, new[] { member });
        var clean = Run(Patrol, Fail(90), new[] { member.Agent }, guild);
        Assert.Equal(FailureOutcome.CleanGetaway, clean.Outcome);
        Assert.Contains("clean getaway", clean.Summary);
        var close = Run(Patrol, Fail(40), new[] { member.Agent }, guild);
        Assert.Equal(FailureOutcome.CloseCall, close.Outcome);
        Assert.Contains("close call", close.Summary);
        foreach (var r in new[] { clean, close })
        {
            Assert.Equal(0, r.ControlLost);
            Assert.Null(r.Affected);
            Assert.True(member.Agent.Status.IsAvailable);
            Assert.Single(guild.Roster);
        }
    }

    [Fact]
    public void FightBrokeOut_LowersTheDistrictControl_AndHarmsNobody()
    {
        var (world, guild) = ResolutionFixtures.World(0, ResolutionFixtures.Member("a"));
        world.GrantTerritory("player", "slums", 80);
        var r = Run(Patrol, Fail(20), new[] { guild.Roster[0].Agent }, guild, world, new MissionDistrict("slums", "Slums"));
        Assert.Equal(FailureOutcome.FightBrokeOut, r.Outcome);
        Assert.Equal(Settings.ControlLossAmount, r.ControlLost);
        Assert.Equal(80 - Settings.ControlLossAmount, world.ControlOf("player", "slums"));
        Assert.True(guild.Roster[0].Agent.Status.IsAvailable);
    }

    [Fact]
    public void Wounded_AndCaptured_HitExactlyOneRandomParticipant()
    {
        var members = new[] { ResolutionFixtures.Member("a"), ResolutionFixtures.Member("b"), ResolutionFixtures.Member("c") };
        var guild = new GuildState(0, members);
        var team = members.Select(m => m.Agent).ToList();
        var wounded = Run(Patrol, Fail(5, 2), team, guild);   // victim index 2
        Assert.Equal(FailureOutcome.CharacterWounded, wounded.Outcome);
        Assert.Equal("c", wounded.Affected!.CharacterId);
        Assert.Equal(StatusKind.Wounded, members[2].Status.Kind);
        Assert.Equal(1, wounded.Participants.Count(p => p.Outcome == CharacterOutcome.Wounded));
        Assert.Equal(StatusKind.Available, members[0].Status.Kind);
        Assert.Equal(StatusKind.Available, members[1].Status.Kind);
        Assert.Equal(new GameDate(Patrol.DurationDays + Settings.WoundedDays), members[2].Status.Until);

        var heist = Heist;
        var skilled = new[]
        {
            ResolutionFixtures.Member("x", ("Lockpicking", 2), ("Intimidation", 1)), ResolutionFixtures.Member("y"),
        };
        var g2 = new GuildState(0, skilled);
        var captured = Run(heist, Fail(20, 0), skilled.Select(m => m.Agent).ToList(), g2, district: new MissionDistrict("pearl", "Noble"));
        Assert.Equal(FailureOutcome.CharacterCaptured, captured.Outcome);
        Assert.Equal(StatusKind.Imprisoned, skilled[0].Status.Kind);
        Assert.Equal(new GameDate(heist.DurationDays + Settings.ImprisonedDays), skilled[0].Status.Until);
        Assert.Equal(StatusKind.Available, skilled[1].Status.Kind);
    }

    [Fact]
    public void Killed_RemovesOneRandomParticipantFromTheRoster_AndFreesTheOthers()
    {
        var members = new[] { ResolutionFixtures.Member("a"), ResolutionFixtures.Member("b"), ResolutionFixtures.Member("c") };
        var guild = new GuildState(0, members);
        var runner = new MissionRunner(Settings, Fail(0, 1), guild);
        var team = members.Select(m => m.Agent).ToList();
        Assert.True(runner.Start(ResolutionFixtures.AlwaysKills(Patrol), team, Slums, GameDate.Start).Started);
        var finished = new List<MissionResult>();
        runner.MissionFinished += finished.Add;
        var result = Assert.Single(runner.Advance(GameDate.Start.AddDays(Patrol.DurationDays)));

        Assert.Equal(FailureOutcome.CharacterKilled, result.Outcome);
        Assert.Equal(CharacterOutcome.Killed, result.Affected!.Outcome);
        Assert.Equal("b", result.Affected.CharacterId);
        Assert.Equal(new[] { "a", "c" }, guild.Roster.Select(m => m.Id));   // the killed one left the roster for good
        Assert.Null(guild.Find("b"));
        Assert.DoesNotContain(result.Participants, p => p.CharacterId == "b");   // and the mission's participant list
        Assert.Equal(new[] { "a", "c" }, result.Participants.Select(p => p.CharacterId));
        Assert.All(new[] { members[0], members[2] }, m => Assert.True(m.Status.IsAvailable));
        Assert.Empty(runner.Active);
        Assert.False(guild.IsDissolved);
        Assert.Contains("B was killed", result.Summary);
        Assert.Single(finished);
        // nothing brings them back: the clock moving on does not
        runner.Advance(GameDate.Start.AddDays(500));
        Assert.Equal(2, guild.Roster.Count);
    }

    [Fact]
    public void KillingTheLastCharacter_DissolvesTheGuild()
    {
        var only = ResolutionFixtures.Member("a");
        var guild = new GuildState(10, new[] { only });
        var dissolved = 0;
        guild.Dissolved += () => dissolved++;
        var runner = new MissionRunner(Settings, Fail(0, 0), guild);
        Assert.True(runner.Start(ResolutionFixtures.AlwaysKills(Patrol), new[] { only.Agent }, Slums, GameDate.Start).Started);
        var result = Assert.Single(runner.Advance(GameDate.Start.AddDays(Patrol.DurationDays)));
        Assert.Equal(FailureOutcome.CharacterKilled, result.Outcome);
        Assert.True(guild.IsDissolved);
        Assert.Empty(guild.Roster);
        Assert.Equal(1, dissolved);
        Assert.Empty(runner.Active);
        Assert.False(runner.Start(Patrol, new[] { only.Agent }, Slums, GameDate.Start).Started);   // game over: nothing starts
    }

    [Fact]
    public void AKilledCharacter_IsNotAMemberOfAnyRunningMission_AndOtherMissionsGoOn()
    {
        var members = new[] { ResolutionFixtures.Member("a"), ResolutionFixtures.Member("b"), ResolutionFixtures.Member("c") };
        var guild = new GuildState(0, members);
        var runner = new MissionRunner(Settings, Fail(0, 0), guild);
        var kill = ResolutionFixtures.AlwaysKills(Patrol);
        Assert.True(runner.Start(kill, new[] { members[0].Agent }, Slums, GameDate.Start).Started);
        Assert.True(runner.Start(Patrol, new[] { members[1].Agent }, Slums, GameDate.Start.AddDays(5)).Started);   // later
        runner.Advance(GameDate.Start.AddDays(kill.DurationDays));
        Assert.Single(runner.Active);
        Assert.Equal("b", runner.Active[0].Team.Single().Id);
        Assert.Equal(2, guild.Roster.Count);
    }

    [Fact]
    public void TheDistribution_OverManySeededRuns_MatchesTheBandWidths()
    {
        var heist = Heist with { BaseChance = 0 };   // always fails; the scores are uniform over 0..100
        var counts = new Dictionary<FailureOutcome, int>();
        const int runs = 20000;
        for (int seed = 0; seed < runs; seed++)
        {
            var team = new[] { Agent("a", ("Lockpicking", 2), ("Intimidation", 1)), Agent("b") };
            var r = Run(heist, new Random(seed), team, district: new MissionDistrict("pearl", "Noble"));
            counts[r.Outcome!.Value] = counts.GetValueOrDefault(r.Outcome.Value) + 1;
        }
        int previous = -1;
        foreach (var band in heist.FailureBands)
        {
            double expected = (band.UpTo - previous) / 101.0 * 100;   // 101 possible scores
            double actual = counts.GetValueOrDefault(band.Outcome) * 100.0 / runs;
            Assert.True(Math.Abs(expected - actual) < 1.5, $"{band.Outcome}: expected {expected:F1}% got {actual:F1}%");
            previous = band.UpTo;
        }
    }
}

public class InfamyOnFailureTests
{
    static MissionAgent Agent(string id, params (string, int)[] skills) => ResolutionFixtures.Agent(id, skills);
    static MissionSettings Settings => MissionCatalogue.Default.Settings;
    static readonly MissionDistrict Noble = new("pearl", "Noble");

    static (MissionResult result, GuildState guild) RunHeist(Random rng, int startInfamy = 0, int teamSize = 2, WorldState? world = null, GuildState? g = null)
    {
        var members = Enumerable.Range(0, 6).Select(i => ResolutionFixtures.Member("m" + i, ("Lockpicking", 2), ("Intimidation", 1))).ToArray();
        var guild = g ?? new GuildState(0, members);
        guild.ChangeInfamy(startInfamy);
        var runner = new MissionRunner(Settings, rng, guild, world);
        var team = guild.Roster.Take(teamSize).Select(m => m.Agent).ToList();
        Assert.True(runner.Start(ResolutionFixtures.Mock("heist"), team, Noble, GameDate.Start).Started);
        return (Assert.Single(runner.Advance(GameDate.Start.AddDays(30))), guild);
    }

    [Theory]
    [InlineData(3, FailureOutcome.CharacterKilled, 1)]
    [InlineData(20, FailureOutcome.CharacterCaptured, 1)]
    [InlineData(30, FailureOutcome.CharacterWounded, 1)]
    [InlineData(50, FailureOutcome.FightBrokeOut, 1)]
    [InlineData(70, FailureOutcome.CloseCall, 1)]
    [InlineData(90, FailureOutcome.CleanGetaway, 0)]
    public void EachFailureOutcome_AddsOneInfamy_ExceptCleanGetaway(int score, FailureOutcome outcome, int expected)
    {
        var (r, guild) = RunHeist(new ScriptedRandom(new[] { 0.99 }, new[] { score, 0 }));
        Assert.Equal(outcome, r.Outcome);
        Assert.Equal(expected, r.InfamyChange);
        Assert.Equal(expected, guild.Infamy);
    }

    [Fact]
    public void ASuccess_AddsNoInfamy()
    {
        var (r, guild) = RunHeist(new ScriptedRandom(new[] { 0.0 }));
        Assert.True(r.Success);
        Assert.Equal(0, r.InfamyChange);
        Assert.Equal(0, guild.Infamy);
    }

    [Fact]
    public void InfamyIsCapped_AtTheMaximum()
    {
        var (r, guild) = RunHeist(new ScriptedRandom(new[] { 0.99 }, new[] { 70 }), startInfamy: GuildState.InfamyMax);
        Assert.Equal(FailureOutcome.CloseCall, r.Outcome);
        Assert.Equal(0, r.InfamyChange);   // nothing was added: at the cap
        Assert.Equal(GuildState.InfamyMax, guild.Infamy);
        var (r2, g2) = RunHeist(new ScriptedRandom(new[] { 0.99 }, new[] { 70 }), startInfamy: GuildState.InfamyMax - 1);
        Assert.Equal(1, r2.InfamyChange);
        Assert.Equal(GuildState.InfamyMax, g2.Infamy);
    }

    [Fact]
    public void TenFailures_ReachTheCapOfTen_TheEleventhAddsNothing()
    {
        Assert.Equal(10, GuildState.InfamyMax);   // owner 2026-12-30: "Infamy cap at 10."
        var guild = new GuildState(0, Enumerable.Range(0, 6).Select(i => ResolutionFixtures.Member("m" + i, ("Lockpicking", 2), ("Intimidation", 1))).ToArray());
        for (int i = 1; i <= 10; i++)
        {
            var (r, _) = RunHeist(new ScriptedRandom(new[] { 0.99 }, new[] { 70 }), g: guild);   // Close Call
            Assert.Equal(1, r.InfamyChange);
            Assert.Equal(i, guild.Infamy);
        }
        var (eleventh, _) = RunHeist(new ScriptedRandom(new[] { 0.99 }, new[] { 70 }), g: guild);
        Assert.Equal(FailureOutcome.CloseCall, eleventh.Outcome);
        Assert.Equal(0, eleventh.InfamyChange);
        Assert.Equal(10, guild.Infamy);
    }

    [Fact]
    public void OneFailedMission_WithSeveralParticipants_AddsExactlyOne()
    {
        var (r, guild) = RunHeist(new ScriptedRandom(new[] { 0.99 }, new[] { 20, 1 }), teamSize: 5);
        Assert.Equal(5, r.Participants.Count);
        Assert.Equal(1, r.InfamyChange);
        Assert.Equal(1, guild.Infamy);
    }

    [Fact]
    public void ASafehouseThatTurnsTheRollIntoACleanGetaway_AddsNoInfamy()
    {
        var (world, guild) = ResolutionFixtures.World(0,
            ResolutionFixtures.Member("a", ("Lockpicking", 2), ("Intimidation", 1)), ResolutionFixtures.Member("b"));
        world.AddHolding("player", new Holding("player_safehouse_pearl", Holding.SafehouseKind, "Safehouse", "pearl"));
        var (r, g) = RunHeist(new ScriptedRandom(new[] { 0.99 }, new[] { 60 }), world: world, g: guild);   // 60 + 20 = 80: Clean Getaway
        Assert.True(r.SafehouseApplied);
        Assert.Equal(FailureOutcome.CleanGetaway, r.Outcome);
        Assert.Equal(0, r.InfamyChange);
        Assert.Equal(0, g.Infamy);
    }

    [Fact]
    public void InfamyOverASeededRun_IsRepeatable()
    {
        int Total(int seed)
        {
            var members = Enumerable.Range(0, 4).Select(i => ResolutionFixtures.Member("m" + i, ("Thievery", 1))).ToArray();
            var guild = new GuildState(0, members);
            var runner = new MissionRunner(Settings, new Random(seed), guild);
            var pick = ResolutionFixtures.Mock("pickpocket") with { BaseChance = 0 };
            var day = GameDate.Start;
            for (int i = 0; i < 30; i++)
            {
                foreach (var a in MissionCoverage.Assignable(guild.Roster.Select(m => m.Agent))) runner.Start(pick, new[] { a }, new MissionDistrict("slums", "Slums"), day);
                day = day.AddDays(pick.DurationDays);
                runner.Advance(day);
            }
            return guild.Infamy;
        }
        Assert.Equal(Total(3), Total(3));
        Assert.Equal(GuildState.InfamyMax, Total(3));   // every failure but a clean getaway adds one: it reaches the cap
    }
}

public class EstablishMissionTests
{
    static MissionSettings Settings => MissionCatalogue.Default.Settings;
    static MissionDef Safehouse => ResolutionFixtures.Mock("establish_safehouse");
    static MissionDef Storehouse => ResolutionFixtures.Mock("establish_storehouse");

    static (MissionRunner runner, WorldState world, GuildState guild, MissionAgent agent) Setup(int gold, Random rng)
    {
        var (world, guild) = ResolutionFixtures.World(gold,
            ResolutionFixtures.Member("a", ("Streetwise", 1), ("Persuasion", 1)), ResolutionFixtures.Member("b", ("Streetwise", 1), ("Persuasion", 1)));
        // Owner 2026-12-30: Establish needs control of the district, so these fixtures hold every district the tests below use.
        foreach (var id in new[] { "slums", "docks", "citadel", "ironhold", "old_guard" }) world.SetControl(world.Player.Id, id, 60);
        var runner = new MissionRunner(Settings, rng, guild, world);
        return (runner, world, guild, guild.Roster[0].Agent);
    }

    static ScriptedRandom Win => new(new[] { 0.0 });

    [Fact]
    public void WithoutControl_TheEstablishIsRefused_AndListedLocked_AndNothingIsCharged()
    {
        void Check(Action<WorldState, int> arrange, bool allowed)
        {
            var (runner, world, guild, agent) = Setup(120, Win);
            int t = world.Settings.ControlThreshold;
            world.SetControl(world.Player.Id, "docks", 0);
            arrange(world, t);
            var start = runner.Start(Safehouse, new[] { agent }, ResolutionFixtures.District(world, "docks"), GameDate.Start);
            var offer = MissionAvailability.For(MissionCatalogue.Default, world, world.Map.Find("docks")!).Single(o => o.Mission.Id == "establish_safehouse");
            Assert.Equal(allowed, start.Started);
            Assert.Equal(!allowed, offer.Locked);
            if (allowed) { Assert.Equal(70, guild.Gold); return; }
            Assert.Equal("Need control of this district", start.Reason);
            Assert.Equal("Need control of this district", offer.Requirement);
            Assert.Equal(120, guild.Gold);
            Assert.True(agent.Status.IsAvailable);
            Assert.Empty(runner.Active);
        }
        Check((w, t) => { }, false);                                                                         // held by nobody
        Check((w, t) => w.SetControl(w.Player.Id, "docks", t - 1), false);                                  // below the threshold
        Check((w, t) => { w.SetControl("rival", "docks", t + 30); w.SetControl(w.Player.Id, "docks", t + 5); }, false);   // held by another guild
        Check((w, t) => { w.SetControl("rival", "docks", t + 5); w.SetControl(w.Player.Id, "docks", t + 5); }, false);    // a tie holds nobody
        Check((w, t) => w.SetControl(w.Player.Id, "docks", t), true);                                       // exactly the threshold
        Check((w, t) => w.SetControl(w.Player.Id, "docks", t + 20), true);                                  // held
    }

    [Fact]
    public void LosingControlLater_KeepsTheHolding_ButARebuildNeedsControlAgain()
    {
        var (runner, world, guild, agent) = Setup(300, Win);
        var docks = ResolutionFixtures.District(world, "docks");
        Assert.True(runner.Start(Safehouse, new[] { agent }, docks, GameDate.Start).Started);
        runner.Advance(GameDate.Start.AddDays(Safehouse.DurationDays));
        world.SetControl(world.Player.Id, "docks", 0);
        Assert.Contains(world.Player.Holdings, h => h.Kind == Holding.SafehouseKind && h.DistrictId == "docks");   // stays
        Assert.True(world.DestroyHolding(world.Player.Id, Holding.IdFor(world.Player.Id, Holding.SafehouseKind, "docks")));
        var again = runner.Start(Safehouse, new[] { agent }, docks, GameDate.Start.AddDays(60));
        Assert.False(again.Started);
        Assert.Equal("Need control of this district", again.Reason);
        world.SetControl(world.Player.Id, "docks", 60);
        Assert.True(runner.Start(Safehouse, new[] { agent }, docks, GameDate.Start.AddDays(60)).Started);
    }
    static ScriptedRandom Lose => new(new[] { 0.99 }, new[] { 90 });   // a clean getaway

    [Fact]
    public void StartingCharges50Gold_AtOnce()
    {
        var (runner, world, guild, agent) = Setup(120, Win);
        var start = runner.Start(Safehouse, new[] { agent }, ResolutionFixtures.District(world, "slums"), GameDate.Start);
        Assert.True(start.Started, start.Reason);
        Assert.Equal(70, guild.Gold);
        Assert.Equal(StatusKind.Busy, agent.Status.Kind);
        Assert.DoesNotContain(world.Player.Holdings, h => h.Kind == Holding.SafehouseKind);   // nothing yet
    }

    [Fact]
    public void ASuccess_AddsTheHolding_InTheMissionsDistrict_AndTheHeadquartersStays()
    {
        var (runner, world, guild, agent) = Setup(120, Win);
        runner.Start(Safehouse, new[] { agent }, ResolutionFixtures.District(world, "slums"), GameDate.Start);
        var result = Assert.Single(runner.Advance(GameDate.Start.AddDays(Safehouse.DurationDays)));
        Assert.True(result.Success);
        Assert.Equal("Safehouse", result.HoldingAdded);
        Assert.Equal(70, guild.Gold);   // reward 0, cost not returned
        var holding = Assert.Single(world.Player.Holdings, h => h.Kind == Holding.SafehouseKind);
        Assert.Equal("slums", holding.DistrictId);
        Assert.False(string.IsNullOrEmpty(holding.Id));
        Assert.Equal(2, world.Player.Holdings.Count);
        Assert.Equal("slums", world.Player.Headquarters!.DistrictId);

        var store = Setup(120, Win);
        store.runner.Start(Storehouse, new[] { store.agent }, ResolutionFixtures.District(store.world, "docks"), GameDate.Start);
        store.runner.Advance(GameDate.Start.AddDays(Storehouse.DurationDays));
        Assert.Contains(store.world.Player.Holdings, h => h.Kind == Holding.StorehouseKind && h.DistrictId == "docks");
    }

    [Fact]
    public void AFailure_AddsNoHolding_AndTheGoldStaysSpent()
    {
        var (runner, world, guild, agent) = Setup(120, Lose);
        runner.Start(Safehouse, new[] { agent }, ResolutionFixtures.District(world, "slums"), GameDate.Start);
        var result = Assert.Single(runner.Advance(GameDate.Start.AddDays(Safehouse.DurationDays)));
        Assert.False(result.Success);
        Assert.Null(result.HoldingAdded);
        Assert.Single(world.Player.Holdings);   // the headquarters only
        Assert.Equal(70, guild.Gold);           // not refunded
        Assert.True(agent.Status.IsAvailable);
    }

    [Fact]
    public void StartingWithLessThan50Gold_IsRefused_WithTheReason_AndChangesNothing()
    {
        var (runner, world, guild, agent) = Setup(49, Win);
        var start = runner.Start(Safehouse, new[] { agent }, ResolutionFixtures.District(world, "slums"), GameDate.Start);
        Assert.False(start.Started);
        Assert.Equal("Not enough gold (need 50)", start.Reason);
        Assert.Equal(49, guild.Gold);
        Assert.True(agent.Status.IsAvailable);
        Assert.Empty(runner.Active);

        var (r2, w2, g2, a2) = Setup(50, Win);   // exactly 50 is enough
        Assert.True(r2.Start(Safehouse, new[] { a2 }, ResolutionFixtures.District(w2, "slums"), GameDate.Start).Started);
        Assert.Equal(0, g2.Gold);
    }

    [Fact]
    public void ADistrictHoldsAtMostOneOfEachKind_AndTheOfferIsListedLocked()
    {
        var (runner, world, guild, agent) = Setup(300, new ScriptedRandom(Enumerable.Repeat(0.0, 6)));
        var slums = ResolutionFixtures.District(world, "slums");
        var otherAgent = guild.Roster[1].Agent;
        runner.Start(Safehouse, new[] { agent }, slums, GameDate.Start);

        // a second one while the first is running is refused (and costs nothing)
        var during = runner.Start(Safehouse, new[] { otherAgent }, slums, GameDate.Start);
        Assert.False(during.Started);
        Assert.Equal("Already established", during.Reason);
        Assert.Equal(250, guild.Gold);

        runner.Advance(GameDate.Start.AddDays(Safehouse.DurationDays));
        var after = runner.Start(Safehouse, new[] { agent }, slums, GameDate.Start.AddDays(40));
        Assert.False(after.Started);
        Assert.Equal("Already established", after.Reason);
        Assert.Equal(250, guild.Gold);

        var offers = MissionAvailability.For(MissionCatalogue.Default, world, world.Map.Find("slums")!);
        var safe = offers.Single(o => o.Mission.Id == "establish_safehouse");
        Assert.True(safe.Locked);
        Assert.Equal("Already established", safe.Requirement);
        // the other kind is still possible there only if the district allows it; Slums does not allow a Storehouse at all
        Assert.DoesNotContain(offers, o => o.Mission.Id == "establish_storehouse");

        // one of each in the same district: a Safehouse does not block a Storehouse in a Storehouse district
        var docks = ResolutionFixtures.District(world, "docks");
        Assert.True(runner.Start(Safehouse, new[] { otherAgent }, docks, GameDate.Start.AddDays(40)).Started);
        runner.Advance(GameDate.Start.AddDays(80));
        Assert.True(runner.Start(Storehouse, new[] { otherAgent }, docks, GameDate.Start.AddDays(80)).Started);
        runner.Advance(GameDate.Start.AddDays(120));
        Assert.Equal(new[] { "Headquarters", "Safehouse", "Safehouse", "Storehouse" }, world.Player.Holdings.Select(h => h.Kind).OrderBy(k => k, StringComparer.Ordinal));
        var dockOffers = MissionAvailability.For(MissionCatalogue.Default, world, world.Map.Find("docks")!);
        Assert.True(dockOffers.Single(o => o.Mission.Id == "establish_storehouse").Locked);
        Assert.Equal("Already established", dockOffers.Single(o => o.Mission.Id == "establish_storehouse").Requirement);
    }

    [Fact]
    public void ARivalsHolding_DoesNotBlockTheEstablish_AndTheRivalIsUnaffected()
    {
        var (runner, world, guild, agent) = Setup(120, Win);
        world.AddHolding("rival", new Holding("rival_safehouse_slums", Holding.SafehouseKind, "Safehouse", "slums"));
        var rival = world.FindGuild("rival")!;
        var before = rival.Holdings.ToList();
        Assert.True(runner.Start(Safehouse, new[] { agent }, ResolutionFixtures.District(world, "slums"), GameDate.Start).Started);
        runner.Advance(GameDate.Start.AddDays(Safehouse.DurationDays));
        Assert.Equal(before, rival.Holdings);   // rivals do not run missions: nothing of theirs changes
        Assert.Equal(2, world.Player.Holdings.Count);
        Assert.NotNull(rival.State);   // rivals now have gold and a roster of their own (card: rival world rules)
    }

    [Fact]
    public void AStorehouse_CannotBeStartedOutsideItsFiveDistricts()
    {
        var (runner, world, guild, agent) = Setup(120, Win);
        var start = runner.Start(Storehouse, new[] { agent }, ResolutionFixtures.District(world, "slums"), GameDate.Start);
        Assert.False(start.Started);
        Assert.Equal(120, guild.Gold);
    }

    [Fact]
    public void ASafehouse_CannotBeStartedInCitadelIronholdOrOldGuard()
    {
        foreach (var id in new[] { "citadel", "ironhold", "old_guard" })
        {
            var (runner, world, guild, agent) = Setup(120, Win);
            Assert.False(runner.Start(Safehouse, new[] { agent }, ResolutionFixtures.District(world, id), GameDate.Start).Started, id);
            Assert.Equal(120, guild.Gold);
        }
    }

    [Fact]
    public void ANewGame_StillGivesExactlyTheHeadquarters()
    {
        for (int seed = 0; seed < 10; seed++)
        {
            var w = WorldFixtures.NewWorld(seed);
            foreach (var g in w.Guilds)
            {
                Assert.Single(g.Holdings);
                Assert.Equal(Holding.HeadquartersKind, g.Holdings[0].Kind);
            }
        }
    }

    [Fact]
    public void OtherMissions_CostNothing_AndAreUnchangedByTheGoldRule()
    {
        var (world, guild) = ResolutionFixtures.World(0, ResolutionFixtures.Member("a", ("Thievery", 1)));
        var runner = new MissionRunner(Settings, Win, guild, world);
        Assert.True(runner.Start(ResolutionFixtures.Mock("pickpocket"), new[] { guild.Roster[0].Agent }, ResolutionFixtures.District(world, "market"), GameDate.Start).Started);
        Assert.Equal(0, guild.Gold);
    }
}

public class DistrictOfferTableTests
{
    static readonly string[] StorehouseIds = { "warehouse", "docks", "marina", "smugglers_shore", "off_market" };
    static readonly string[] NoSafehouseIds = { "citadel", "ironhold", "old_guard" };

    static IEnumerable<District> Districts => CityMapDataTests.Map.Value.Districts;

    static IEnumerable<string> Offered(string missionId) =>
        Districts.Where(d => MissionAvailability.For(MissionCatalogue.Default, d, 100, 6).Any(o => o.Mission.Id == missionId)).Select(d => d.Id);

    [Fact]
    public void TheShippedMap_HasThirtyFiveDistricts()
    {
        Assert.Equal(35, Districts.Count());
        Assert.All(NoSafehouseIds.Concat(StorehouseIds).Append("academy").Append("temple"), id => Assert.NotNull(CityMapDataTests.Map.Value.Find(id)));
    }

    [Fact]
    public void EstablishSafehouse_IsOfferedInExactlyThe32Districts()
    {
        var offered = Offered("establish_safehouse").ToList();
        Assert.Equal(32, offered.Count);
        Assert.Equal(Districts.Select(d => d.Id).Except(NoSafehouseIds).OrderBy(x => x, StringComparer.Ordinal), offered.OrderBy(x => x, StringComparer.Ordinal));
        Assert.DoesNotContain(offered, id => NoSafehouseIds.Contains(id));
    }

    [Fact]
    public void EstablishStorehouse_IsOfferedInExactlyTheFiveDistricts()
    {
        Assert.Equal(StorehouseIds.OrderBy(x => x, StringComparer.Ordinal), Offered("establish_storehouse").OrderBy(x => x, StringComparer.Ordinal));
        Assert.Equal(5, Offered("establish_storehouse").Count());
    }

    [Fact]
    public void Scry_IsOfferedOnlyInTheAcademyAndTempleDistricts()
    {
        Assert.Equal(new[] { "academy", "temple" }, Offered("scry").OrderBy(x => x, StringComparer.Ordinal));
        // not by type: another district of the same type would not get it
        var scry = ResolutionFixtures.Mock("scry");
        Assert.False(scry.AllowsDistrict("elsewhere", "Academy"));
        Assert.False(scry.AllowsDistrict("elsewhere", "Temple"));
        Assert.True(scry.AllowsDistrict("academy", "Academy"));
    }

    [Fact]
    public void EveryOtherMission_KeepsItsEarlierTypeRule_InEveryDistrict()
    {
        var byId = new[] { "scry", "establish_storehouse", "establish_safehouse" }.Concat(UniqueMissions.ByDistrict.Keys).ToArray();
        foreach (var m in MissionCatalogue.Default.Missions.Where(m => !byId.Contains(m.Id)))
        {
            Assert.Empty(m.DistrictIds);
            Assert.Empty(m.ExcludeDistrictIds);
            foreach (var d in Districts)
                Assert.Equal(m.DistrictTypes.Count == 0 || m.DistrictTypes.Contains(d.DistrictType), m.AllowsDistrict(d.Id, d.DistrictType));
        }
    }

    [Fact]
    public void DistrictAvailability_IsTypeOrId_MinusTheExcludedIds()
    {
        var m = new MissionDef("x", "X", new[] { "Slums" }, Array.Empty<SkillRequirement>(), 1, 5, 0)
        {
            DistrictIds = new[] { "pearl" },
            ExcludeDistrictIds = new[] { "bad_slum" },
        };
        Assert.True(m.AllowsDistrict("some_slum", "Slums"));    // by type
        Assert.True(m.AllowsDistrict("pearl", "Noble"));        // by id
        Assert.False(m.AllowsDistrict("moonstone", "Noble"));   // neither
        Assert.False(m.AllowsDistrict("bad_slum", "Slums"));    // excluded wins over the type
        Assert.True(new MissionDef("y", "Y", Array.Empty<string>(), Array.Empty<SkillRequirement>(), 1, 5, 0).AllowsDistrict("any", "Any"));   // nothing listed: anywhere
    }
}
