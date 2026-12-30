using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>A Random that returns scripted values, so a test can force a roll. Values are MOCK-independent.</summary>
sealed class ScriptedRandom : Random
{
    readonly Queue<double> _doubles;
    readonly Queue<int> _ints;
    public ScriptedRandom(IEnumerable<double> doubles, IEnumerable<int>? ints = null)
    {
        _doubles = new Queue<double>(doubles);
        _ints = new Queue<int>(ints ?? Array.Empty<int>());
    }
    public override double NextDouble() => _doubles.Dequeue();
    public override int Next(int maxValue) => _ints.Dequeue();
}

public class MissionCatalogueTests
{
    static readonly string[] OwnerNames =
    {
        "Gather Intel", "Bribe Guards", "Pickpocket", "Burglary", "Heist", "Blackmail", "Make Contact with Supplier",
        "Purchase Contraband", "Smuggle Contraband", "Fence Items", "Shakedown", "Root Out Enemy Holding", "Patrol",
        "Call in Hit", "Assassinate Official", "Scry", "Tail Agent",
    };

    [Fact]
    public void Default_HasTheSeventeenOwnerMissions_InOrder() =>
        Assert.Equal(OwnerNames, MissionCatalogue.Default.Missions.Select(m => m.Name));

    [Fact]
    public void Default_UsesOnlyKnownSkills() => MissionCatalogue.Default.ValidateSkills(SkillCatalogue.Default);

    [Fact]
    public void MockExamples_HeistAndPickpocket()
    {
        var c = MissionCatalogue.Default;
        Assert.Equal(new[] { new SkillRequirement("Lockpicking", 2), new SkillRequirement("Intimidation", 1) }, c.Get("heist").Requirements);
        Assert.Equal(new[] { new SkillRequirement("Thievery", 1) }, c.Get("pickpocket").Requirements);
        Assert.Empty(c.Get("patrol").Requirements);
    }

    [Fact]
    public void EveryMission_HasConsistentMockValues()
    {
        foreach (var m in MissionCatalogue.Default.Missions)
        {
            Assert.InRange(m.TeamMin, 1, m.TeamMax);
            Assert.True(m.DurationDays >= 1);
            Assert.InRange(m.SuccessChance, 0.0, 1.0);
            Assert.True(m.FailureTable.Sum(f => f.Weight) > 0, m.Id);
        }
    }

    [Fact]
    public void FromJson_RejectsBadData()
    {
        string Wrap(string mission) => "{\"settings\":{\"woundedDays\":1,\"imprisonedDays\":1,\"controlLossAmount\":1,\"extraAgentChanceBonus\":0.1,\"maxSuccessChance\":0.9},\"missions\":[" + mission + "]}";
        const string ok = "{\"id\":\"a\",\"name\":\"A\",\"teamMin\":1,\"teamMax\":1,\"durationDays\":1,\"successChance\":0.5,\"rewardGold\":0,\"failureTable\":[]}";
        Assert.Single(MissionCatalogue.FromJson(Wrap(ok)).Missions);
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(Wrap(ok + "," + ok)));
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(Wrap(ok.Replace("\"teamMax\":1", "\"teamMax\":0"))));
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(Wrap(ok.Replace("\"durationDays\":1", "\"durationDays\":0"))));
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(Wrap(ok.Replace("\"failureTable\":[]", "\"failureTable\":[{\"kind\":\"Doom\",\"weight\":1}]"))));
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson("{\"missions\":[]}"));
    }
}

public class MissionCoverageTests
{
    static MissionAgent Agent(string id, params (string skill, int level)[] skills) =>
        new(id, id.ToUpperInvariant(), CharacterProgression.NewHire(skills.Select(s => new KeyValuePair<string, int>(s.skill, s.level))));

    static MissionDef Heist => MissionCatalogue.Default.Get("heist");

    [Fact]
    public void Levels_AreNotCumulative_TwoLevelOnesAreNotLevelTwo()
    {
        var a = Agent("a", ("Lockpicking", 1), ("Intimidation", 1));
        var b = Agent("b", ("Lockpicking", 1));
        var report = MissionCoverage.Evaluate(Heist, new[] { a, b });
        Assert.False(report.Requirements[0].IsCovered);   // Lockpicking 2: two level-1 do not make it
        Assert.True(report.Requirements[1].IsCovered);
        Assert.False(report.CanStart);
        Assert.Contains("Lockpicking 2+ not covered", report.Problems);
    }

    [Fact]
    public void OneCharacter_CanCoverTwoRequirements()
    {
        var a = Agent("a", ("Lockpicking", 2), ("Intimidation", 1));
        var b = Agent("b");
        var report = MissionCoverage.Evaluate(Heist, new[] { a, b });
        Assert.All(report.Requirements, r => Assert.Equal(new[] { a }, r.CoveredBy));
        Assert.True(report.CanStart);
    }

    [Fact]
    public void TwoCharacters_CanCoverTwoRequirements_AndHigherLevelCounts()
    {
        var a = Agent("a", ("Lockpicking", 3));
        var b = Agent("b", ("Intimidation", 1));
        var report = MissionCoverage.Evaluate(Heist, new[] { a, b });
        Assert.Equal(new[] { a }, report.Requirements[0].CoveredBy);
        Assert.Equal(new[] { b }, report.Requirements[1].CoveredBy);
        Assert.True(report.CanStart);
    }

    [Fact]
    public void ReportsEveryCharacterThatCovers()
    {
        var a = Agent("a", ("Lockpicking", 2));
        var b = Agent("b", ("Lockpicking", 3), ("Intimidation", 2));
        var report = MissionCoverage.Evaluate(Heist, new[] { a, b });
        Assert.Equal(new[] { a, b }, report.Requirements[0].CoveredBy);
        Assert.Equal(new[] { b }, report.Requirements[1].CoveredBy);
    }

    [Fact]
    public void CanStart_TeamSizeEdges()
    {
        var m = MissionCatalogue.Default.Get("bribe_guards"); // MOCK: team 2..3, needs Persuasion 1
        MissionAgent P(string id) => Agent(id, ("Persuasion", 1));
        Assert.False(MissionCoverage.Evaluate(m, new[] { P("a") }).CanStart);                          // below min
        Assert.True(MissionCoverage.Evaluate(m, new[] { P("a"), P("b") }).CanStart);                   // min
        Assert.True(MissionCoverage.Evaluate(m, new[] { P("a"), P("b"), P("c") }).CanStart);           // max
        var over = MissionCoverage.Evaluate(m, new[] { P("a"), P("b"), P("c"), P("d") });              // above max
        Assert.False(over.CanStart);
        Assert.False(over.TeamSizeOk);
        Assert.True(over.AllCovered);
        Assert.False(MissionCoverage.Evaluate(m, Array.Empty<MissionAgent>()).CanStart);               // nobody
    }

    [Fact]
    public void MissionWithoutRequirements_NeedsOnlyTeamSize()
    {
        var m = MissionCatalogue.Default.Get("patrol");
        Assert.True(MissionCoverage.Evaluate(m, new[] { Agent("a") }).CanStart);
        Assert.False(MissionCoverage.Evaluate(m, Array.Empty<MissionAgent>()).CanStart);
    }

    [Theory]
    [InlineData(StatusKind.Busy)]
    [InlineData(StatusKind.Wounded)]
    [InlineData(StatusKind.Imprisoned)]
    public void UnavailableCharacter_BlocksStart_AndIsExcludedFromAssignable(StatusKind kind)
    {
        var m = MissionCatalogue.Default.Get("pickpocket");
        var a = Agent("a", ("Thievery", 1));
        a.Status = new CharacterStatus(kind, kind == StatusKind.Busy ? "x" : null, kind == StatusKind.Busy ? null : new GameDate(5));
        var report = MissionCoverage.Evaluate(m, new[] { a });
        Assert.False(report.CanStart);
        Assert.Equal(new[] { a }, report.Unavailable);
        var free = Agent("b", ("Thievery", 1));
        Assert.Equal(new[] { free }, MissionCoverage.Assignable(new[] { a, free }));
    }

    [Fact]
    public void Contributions_ShowWhichCharacterCouldCoverWhich()
    {
        var a = Agent("a", ("Lockpicking", 1), ("Intimidation", 2));
        var b = Agent("b", ("Lockpicking", 2));
        var c = Agent("c");
        var map = MissionCoverage.Contributions(Heist, new[] { a, b, c });
        Assert.Equal(new[] { new SkillRequirement("Intimidation", 1) }, map["a"]);
        Assert.Equal(new[] { new SkillRequirement("Lockpicking", 2) }, map["b"]);
        Assert.Empty(map["c"]);
        Assert.Equal(3, map.Count);
    }
}

public class MissionRunnerTests
{
    static MissionSettings Settings => MissionCatalogue.Default.Settings;
    static readonly MissionDistrict Market = new("market_square", "Market");
    static readonly MissionDistrict Museum = new("museum_quarter", "Museum");

    static MissionAgent Agent(string id, params (string skill, int level)[] skills) =>
        new(id, id.ToUpperInvariant(), CharacterProgression.NewHire(skills.Select(s => new KeyValuePair<string, int>(s.skill, s.level))));

    static MissionDef Pickpocket => MissionCatalogue.Default.Get("pickpocket"); // MOCK: 1..2 agents, 10 days, 0.75, 40 gold
    static int PD => Pickpocket.DurationDays;   // follows the MOCK duration so the tests do not hard-code it

    static MissionRunner Runner(Random rng, int gold = 100) => new(Settings, rng, new GuildState(gold));

    [Fact]
    public void Start_MarksBusy_AndRecordsFinishDate()
    {
        var a = Agent("a", ("Thievery", 1));
        var r = Runner(new Random(1));
        var start = new GameDate(10);
        var res = r.Start(Pickpocket, new[] { a }, Market, start);
        Assert.True(res.Started);
        Assert.Equal(StatusKind.Busy, a.Status.Kind);
        Assert.Equal("pickpocket", a.Status.MissionId);
        Assert.Equal(new GameDate(10 + PD), res.Active!.FinishDate);
        Assert.Single(r.Active);
    }

    [Fact]
    public void Start_Refusals_ChangeNothing()
    {
        var r = Runner(new Random(1));
        var good = Agent("a", ("Thievery", 1));
        var weak = Agent("w");
        Assert.False(r.Start(Pickpocket, new[] { weak }, Market, GameDate.Start).Started);        // requirement uncovered
        Assert.False(r.Start(Pickpocket, Array.Empty<MissionAgent>(), Market, GameDate.Start).Started);
        Assert.False(r.Start(Pickpocket, new[] { good, good }, Market, GameDate.Start).Started);   // same character twice
        var heist = MissionCatalogue.Default.Get("heist");
        var thief = Agent("t", ("Lockpicking", 2), ("Intimidation", 1));
        var wrong = r.Start(heist, new[] { thief, Agent("u") }, Market, GameDate.Start);           // heist: Museum or Noble only
        Assert.False(wrong.Started);
        Assert.Contains("Market", wrong.Reason);
        Assert.Equal(StatusKind.Available, good.Status.Kind);
        Assert.Equal(StatusKind.Available, thief.Status.Kind);
        Assert.Empty(r.Active);
    }

    [Fact]
    public void BusyCharacter_CannotBeAssignedElsewhere()
    {
        var r = Runner(new Random(1));
        var a = Agent("a", ("Thievery", 1));
        Assert.True(r.Start(Pickpocket, new[] { a }, Market, GameDate.Start).Started);
        var second = r.Start(Pickpocket, new[] { a }, Market, GameDate.Start);
        Assert.False(second.Started);
        Assert.Contains("not available", second.Reason);
        Assert.Single(r.Active);
    }

    [Fact]
    public void Heist_StartsInMuseum_WithTwoCharactersCoveringOneRequirementEach()
    {
        var r = Runner(new Random(1));
        var heist = MissionCatalogue.Default.Get("heist");
        var res = r.Start(heist, new[] { Agent("a", ("Lockpicking", 2)), Agent("b", ("Intimidation", 1)) }, Museum, GameDate.Start);
        Assert.True(res.Started, res.Reason);
    }

    [Fact]
    public void NothingHappens_BeforeTheFinishDate()
    {
        var r = Runner(new ScriptedRandom(new[] { 0.0 }));
        var a = Agent("a", ("Thievery", 1));
        r.Start(Pickpocket, new[] { a }, Market, new GameDate(0));
        Assert.Empty(r.Advance(new GameDate(1)));
        Assert.Equal(StatusKind.Busy, a.Status.Kind);
        Assert.Equal(100, r.Guild.Gold);
        Assert.Single(r.Advance(new GameDate(PD)));
    }

    [Fact]
    public void Success_PaysGold_CountsMissions_FreesCharacter_AndCreatesPendingLevelUp()
    {
        var r = Runner(new ScriptedRandom(new[] { 0.0 }));   // roll 0 < chance: success
        var a = Agent("a", ("Thievery", 1));
        r.Start(Pickpocket, new[] { a }, Market, GameDate.Start);
        var result = Assert.Single(r.Advance(new GameDate(PD)));

        Assert.True(result.Success);
        Assert.Equal(40, result.GoldGained);
        Assert.Equal(140, r.Guild.Gold);
        Assert.Null(result.Failure);
        Assert.Equal(StatusKind.Available, a.Status.Kind);
        Assert.Equal(1, a.Progress.MissionsAttempted);
        Assert.Equal(1, a.Progress.MissionsSucceeded);
        // Level 1 needs 1 success: level 2 and one pending level-up.
        Assert.Equal(2, a.Progress.Level);
        Assert.Equal(1, a.Progress.PendingLevelUps);
        Assert.True(result.Participants[0].GainedLevelUp);
        Assert.Empty(r.Active);
    }

    [Fact]
    public void LevelUps_FollowThresholds_OneSuccessThenTwo()
    {
        var rolls = Enumerable.Repeat(0.0, 3);
        var r = Runner(new ScriptedRandom(rolls));
        var a = Agent("a", ("Thievery", 1));
        var day = GameDate.Start;
        var pending = new List<int>();
        for (int i = 0; i < 3; i++)
        {
            r.Start(Pickpocket, new[] { a }, Market, day);
            day = day.AddDays(PD);
            r.Advance(day);
            pending.Add(a.Progress.PendingLevelUps);
        }
        // success 1 -> level 2 (pending 1); success 2 -> not yet (needs 2); success 3 -> level 3 (pending 2).
        Assert.Equal(new[] { 1, 1, 2 }, pending);
        Assert.Equal(3, a.Progress.Level);
        Assert.Equal(3, a.Progress.MissionsSucceeded);
    }

    [Fact]
    public void Success_CountsForEveryParticipant()
    {
        var r = Runner(new ScriptedRandom(new[] { 0.0 }));
        var a = Agent("a", ("Thievery", 1));
        var b = Agent("b");
        r.Start(Pickpocket, new[] { a, b }, Market, GameDate.Start);
        r.Advance(new GameDate(PD));
        Assert.All(new[] { a, b }, c => { Assert.Equal(1, c.Progress.MissionsAttempted); Assert.Equal(1, c.Progress.MissionsSucceeded); });
    }

    [Fact]
    public void Failure_Imprisoned_PicksVictimByWeight_AndRecoversOnTheClock()
    {
        // pickpocket table (MOCK): Imprisoned 2, Wounded 1. pick 0.0 -> Imprisoned; victim index 1.
        var r = Runner(new ScriptedRandom(new[] { 0.99, 0.0 }, new[] { 1 }));
        var a = Agent("a", ("Thievery", 1));
        var b = Agent("b");
        r.Start(Pickpocket, new[] { a, b }, Market, GameDate.Start);
        var result = Assert.Single(r.Advance(new GameDate(PD)));

        Assert.False(result.Success);
        Assert.Equal(FailureKind.Imprisoned, result.Failure);
        Assert.Equal(0, result.GoldGained);
        Assert.Equal(100, r.Guild.Gold);
        Assert.Equal(StatusKind.Available, a.Status.Kind);
        Assert.Equal(StatusKind.Imprisoned, b.Status.Kind);
        var until = new GameDate(PD + Settings.ImprisonedDays);
        Assert.Equal(until, b.Status.Until);
        Assert.Equal(CharacterOutcome.Imprisoned, result.Participants[1].Outcome);
        Assert.Contains("B is imprisoned", result.Summary);
        // Attempt counted, no success, no level-up.
        Assert.Equal(1, a.Progress.MissionsAttempted);
        Assert.Equal(0, a.Progress.MissionsSucceeded);
        Assert.Equal(1, a.Progress.Level);

        r.Advance(until.AddDays(-1));
        Assert.Equal(StatusKind.Imprisoned, b.Status.Kind);
        r.Advance(until);
        Assert.Equal(StatusKind.Available, b.Status.Kind);
    }

    [Fact]
    public void Failure_Wounded_UsesWoundedDays()
    {
        // pick 0.99 of total 3 -> past Imprisoned (2) -> Wounded
        var r = Runner(new ScriptedRandom(new[] { 0.99, 0.99 }, new[] { 0 }));
        var a = Agent("a", ("Thievery", 1));
        r.Start(Pickpocket, new[] { a }, Market, GameDate.Start);
        var result = Assert.Single(r.Advance(new GameDate(PD)));
        Assert.Equal(FailureKind.Wounded, result.Failure);
        Assert.Equal(StatusKind.Wounded, a.Status.Kind);
        Assert.Equal(new GameDate(PD + Settings.WoundedDays), a.Status.Until);
        // A wounded character cannot be assigned until recovered.
        Assert.False(r.Start(Pickpocket, new[] { a }, Market, new GameDate(3)).Started);
        r.Advance(new GameDate(PD + Settings.WoundedDays));
        Assert.True(r.Start(Pickpocket, new[] { a }, Market, new GameDate(PD + Settings.WoundedDays)).Started);
    }

    [Fact]
    public void Failure_ControlLoss_ReducesDistrictControl_AndHarmsNobody()
    {
        var gather = MissionCatalogue.Default.Get("gather_intel"); // MOCK table: Wounded 1, ControlLoss 1
        var r = Runner(new ScriptedRandom(new[] { 0.99, 0.99 }));   // pick 1.98 of 2 -> ControlLoss
        var a = Agent("a", ("Gather Information", 1));
        r.Start(gather, new[] { a }, Market, GameDate.Start);
        var result = Assert.Single(r.Advance(new GameDate(gather.DurationDays)));
        Assert.Equal(FailureKind.ControlLoss, result.Failure);
        Assert.Equal(Settings.ControlLossAmount, result.ControlLost);
        Assert.Equal(Settings.ControlLossAmount, r.ControlLost("market_square"));
        Assert.Equal(0, r.ControlLost("docks"));
        Assert.Equal(StatusKind.Available, a.Status.Kind);
        Assert.Equal(CharacterOutcome.Unharmed, result.Participants[0].Outcome);
    }

    [Fact]
    public void Failure_WithEmptyTable_HasNoConsequence_AndRollsNothingExtra()
    {
        var def = Pickpocket with { FailureTable = Array.Empty<FailureOption>() };
        var r = Runner(new ScriptedRandom(new[] { 0.99 }));   // a second roll would throw (queue empty)
        var a = Agent("a", ("Thievery", 1));
        r.Start(def, new[] { a }, Market, GameDate.Start);
        var result = Assert.Single(r.Advance(new GameDate(PD)));
        Assert.False(result.Success);
        Assert.Null(result.Failure);
        Assert.Equal(StatusKind.Available, a.Status.Kind);
    }

    [Fact]
    public void ExtraCharacters_RaiseTheChance_ByTheMockBonus_UpToTheCap()
    {
        var r = Runner(new Random(1));
        var m = Pickpocket;   // min 1, base 0.75
        Assert.Equal(0.75, r.ChanceFor(m, 1), 10);
        Assert.Equal(0.75 + Settings.ExtraAgentChanceBonus, r.ChanceFor(m, 2), 10);
        var big = m with { TeamMax = 50 };
        Assert.Equal(Settings.MaxSuccessChance, r.ChanceFor(big, 50), 10);
        var hi = m with { SuccessChance = 0.99 };   // base already above the cap: never lowered
        Assert.Equal(0.99, r.ChanceFor(hi, 2), 10);
    }

    [Fact]
    public void ExtraCharacter_TurnsAMissIntoAHit()
    {
        // chance 0.75 alone, 0.80 with one extra; roll 0.78 fails alone, succeeds with the extra.
        var alone = Runner(new ScriptedRandom(new[] { 0.78, 0.0 }, new[] { 0 }));
        var a1 = Agent("a", ("Thievery", 1));
        alone.Start(Pickpocket, new[] { a1 }, Market, GameDate.Start);
        Assert.False(Assert.Single(alone.Advance(new GameDate(PD))).Success);

        var team = Runner(new ScriptedRandom(new[] { 0.78 }));
        team.Start(Pickpocket, new[] { Agent("a", ("Thievery", 1)), Agent("b") }, Market, GameDate.Start);
        Assert.True(Assert.Single(team.Advance(new GameDate(PD))).Success);
    }

    static (List<string> log, int gold, int control) Simulate(int seed)
    {
        var r = Runner(new Random(seed), 0);
        var mission = MissionCatalogue.Default.Get("heist");
        var agents = Enumerable.Range(0, 4).Select(i => Agent("c" + i, ("Lockpicking", 2), ("Intimidation", 1))).ToList();
        var log = new List<string>();
        r.MissionFinished += x => log.Add($"{x.FinishedOn.DaysSinceStart}:{x.Success}:{x.Roll:R}:{x.Failure}:{string.Join(",", x.Participants.Select(p => p.Outcome))}");
        var day = GameDate.Start;
        for (int i = 0; i < 40; i++)
        {
            var free = MissionCoverage.Assignable(agents);
            if (free.Count >= 2) r.Start(mission, free.Take(2).ToList(), Museum, day);
            day = day.AddDays(1);
            r.Advance(day);
        }
        return (log, r.Guild.Gold, r.ControlLost(Museum.Id));
    }

    [Fact]
    public void SameSeed_GivesTheSameRun_DifferentSeedsDiffer()
    {
        var a = Simulate(7);
        var b = Simulate(7);
        Assert.NotEmpty(a.log);
        Assert.Equal(a.log, b.log);
        Assert.Equal(a.gold, b.gold);
        Assert.Equal(a.control, b.control);
        Assert.Contains(Enumerable.Range(0, 30), s => !Simulate(s).log.SequenceEqual(a.log));
    }

    [Fact]
    public void SeededRun_NeverLeavesAnyoneStuckBusy()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            var r = Runner(new Random(seed));
            var agents = Enumerable.Range(0, 3).Select(i => Agent("c" + i, ("Thievery", 1))).ToList();
            var day = GameDate.Start;
            for (int i = 0; i < 60; i++)
            {
                foreach (var a in MissionCoverage.Assignable(agents)) r.Start(Pickpocket, new[] { a }, Market, day);
                day = day.AddDays(1);
                r.Advance(day);
            }
            r.Advance(day.AddDays(100));
            Assert.All(agents, a => Assert.Equal(StatusKind.Available, a.Status.Kind));
            Assert.Empty(r.Active);
        }
    }

    [Fact]
    public void SameDayFinishers_ResolveInStartOrder()
    {
        var r = Runner(new ScriptedRandom(new[] { 0.0, 0.99, 0.0 }, new[] { 0 }));
        var a = Agent("a", ("Thievery", 1));
        var b = Agent("b", ("Thievery", 1));
        r.Start(Pickpocket, new[] { a }, Market, GameDate.Start);
        r.Start(Pickpocket, new[] { b }, Market, GameDate.Start);
        var results = r.Advance(new GameDate(PD));
        Assert.Equal(new[] { true, false }, results.Select(x => x.Success));
    }

    [Fact]
    public void DrivenByTheClock_DayAdvanced_AtOneXTwoXAndPaused()
    {
        var clock = new GameClock();
        var r = Runner(new ScriptedRandom(new[] { 0.0 }));
        r.Attach(clock);
        var a = Agent("a", ("Thievery", 1));
        Assert.True(r.Start(Pickpocket, new[] { a }, Market, clock.Date).Started);   // PD game days (10 at present)

        clock.Tick(1.0);                                  // paused: nothing
        Assert.Equal(StatusKind.Busy, a.Status.Kind);

        clock.Time.Set(TimeSpeed.Play);
        clock.Tick(1.0);                                  // day 1 of PD
        Assert.Equal(StatusKind.Busy, a.Status.Kind);
        clock.Time.Set(TimeSpeed.Paused);
        clock.Tick(1.0);
        Assert.Equal(StatusKind.Busy, a.Status.Kind);
        clock.Time.Set(TimeSpeed.Double);
        for (int i = 0; i < (PD - 2) / 2; i++) clock.Tick(1.0);   // 2x: two days per second, PD - 1 days in all
        Assert.Equal(StatusKind.Busy, a.Status.Kind);
        clock.Tick(0.5);                                  // 2x: one more day, mission finishes
        Assert.Equal(StatusKind.Available, a.Status.Kind);
        Assert.Equal(140, r.Guild.Gold);
        Assert.Equal(1, a.Progress.MissionsSucceeded);
    }

    [Fact]
    public void FinishedEvent_CarriesTheResult()
    {
        var r = Runner(new ScriptedRandom(new[] { 0.0 }));
        var seen = new List<MissionResult>();
        r.MissionFinished += seen.Add;
        r.Start(Pickpocket, new[] { Agent("a", ("Thievery", 1)) }, Market, GameDate.Start);
        var returned = r.Advance(new GameDate(PD));
        Assert.Equal(returned, seen);
        Assert.Equal("market_square", seen[0].DistrictId);
        Assert.Contains("40 gold", seen[0].Summary);
    }
}
