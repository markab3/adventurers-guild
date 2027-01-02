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
        Assert.Equal(OwnerNames, MissionCatalogue.Default.Missions.Take(17).Select(m => m.Name));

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
    public void Default_HasTheTwoEstablishMissionsAfterTheSeventeen()
    {
        var all = MissionCatalogue.Default.Missions;
        Assert.Equal(19 + UniqueMissions.ByDistrict.Count, all.Count);   // the 17, the two Establish missions, then the district missions (2027-01-02)
        Assert.Equal(new[] { "Establish Storehouse", "Establish Safehouse" }, all.Skip(17).Take(2).Select(m => m.Name));
    }

    [Fact]
    public void EveryMission_HasConsistentMockValues()
    {
        foreach (var m in MissionCatalogue.Default.Missions)
        {
            Assert.Equal(m.TeamMin + 3, m.TeamMax);
            Assert.True(m.DurationDays >= 1);
            Assert.Equal(m.Id == "gather_intel" ? 80 : 50, m.BaseChance);
            Assert.NotEmpty(m.OptionalSkills);
            Assert.Equal(m.Id.StartsWith("establish_") ? 50 : m.Id switch { "bribe_officials" => 40, "launder_the_evidence" => 20, _ => 0 }, m.Cost);
            Assert.Equal(m.Id switch { "establish_storehouse" => "Storehouse", "establish_safehouse" => "Safehouse", _ => null }, m.ProducesHolding);
        }
    }

    [Fact]
    public void EveryMission_HasAValidBandTable_ContiguousFromZeroToOneHundred_MostSevereFirst()
    {
        foreach (var m in MissionCatalogue.Default.Missions)
        {
            Assert.Equal(100, m.FailureBands[^1].UpTo);
            Assert.Equal(FailureOutcome.CleanGetaway, m.FailureBands[^1].Outcome);
            Assert.Equal(m.FailureBands.Select(b => b.Outcome).OrderBy(o => o), m.FailureBands.Select(b => b.Outcome));
            Assert.Equal(m.FailureBands.Select(b => b.UpTo).Distinct().OrderBy(x => x), m.FailureBands.Select(b => b.UpTo));
            // every score 0..100 lands in exactly one band
            for (int s = 0; s <= 100; s++) Assert.Contains(m.OutcomeFor(s), m.FailureBands.Select(b => b.Outcome));
        }
    }

    [Fact]
    public void LowRiskMissions_NeverKill_ViolentOnesHaveAllSixOutcomes_AndTablesDiffer()
    {
        var c = MissionCatalogue.Default;
        foreach (var id in new[] { "gather_intel", "patrol", "pickpocket", "purchase_contraband" })
            Assert.DoesNotContain(c.Get(id).FailureBands, b => b.Outcome == FailureOutcome.CharacterKilled);
        foreach (var id in new[] { "root_out_enemy_holding", "call_in_hit", "assassinate_official", "heist" })
            Assert.Equal(6, c.Get(id).FailureBands.Count);
        Assert.True(c.Missions.Select(m => string.Join(",", m.FailureBands)).Distinct().Count() > 10);
    }

    [Fact]
    public void Heist_Bands_MatchTheDocumentedTable()
    {
        var heist = MissionCatalogue.Default.Get("heist");
        Assert.Equal(new[] { 5, 25, 40, 55, 75, 100 }, heist.FailureBands.Select(b => b.UpTo));
    }

    const string OkMission = "{\"id\":\"a\",\"stealthy\":false,\"name\":\"A\",\"teamMin\":1,\"durationDays\":1,\"baseChance\":50,\"rewardGold\":0,\"failureBands\":[{\"outcome\":\"CharacterWounded\",\"upTo\":40},{\"outcome\":\"CleanGetaway\",\"upTo\":100}]}";

    static string Wrap(string mission) => "{\"settings\":{\"woundedDays\":1,\"imprisonedDays\":1,\"controlLossAmount\":1,\"infamyPerPoint\":2,\"intelPerLevel\":4},\"missions\":[" + mission + "]}";

    [Fact]
    public void FromJson_RejectsBadData()
    {
        Assert.Single(MissionCatalogue.FromJson(Wrap(OkMission)).Missions);
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(Wrap(OkMission + "," + OkMission)));
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(Wrap(OkMission.Replace("\"teamMin\":1", "\"teamMin\":0"))));
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(Wrap(OkMission.Replace("\"durationDays\":1", "\"durationDays\":0"))));
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(Wrap(OkMission.Replace("CharacterWounded", "Doom"))));
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(Wrap(OkMission.Replace("\"baseChance\":50", "\"baseChance\":101"))));
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson("{\"missions\":[]}"));
    }

    [Theory]
    [InlineData("[{\"outcome\":\"CharacterWounded\",\"upTo\":40}]")]                                                                   // does not reach 100
    [InlineData("[{\"outcome\":\"CleanGetaway\",\"upTo\":50},{\"outcome\":\"CharacterWounded\",\"upTo\":100}]")]                      // least severe first
    [InlineData("[{\"outcome\":\"CharacterWounded\",\"upTo\":60},{\"outcome\":\"CloseCall\",\"upTo\":60},{\"outcome\":\"CleanGetaway\",\"upTo\":100}]")]   // bounds do not rise
    [InlineData("[{\"outcome\":\"CharacterWounded\",\"upTo\":30},{\"outcome\":\"CharacterWounded\",\"upTo\":60},{\"outcome\":\"CleanGetaway\",\"upTo\":100}]")]   // outcome twice
    [InlineData("[{\"outcome\":\"CharacterWounded\",\"upTo\":-1},{\"outcome\":\"CleanGetaway\",\"upTo\":100}]")]                      // below 0
    [InlineData("[{\"outcome\":\"CleanGetaway\",\"upTo\":101}]")]                                                                      // above 100
    [InlineData("[]")]                                                                                                                 // empty
    public void FromJson_RejectsAnInvalidBandTable(string bands)
    {
        const string good = "[{\"outcome\":\"CharacterWounded\",\"upTo\":40},{\"outcome\":\"CleanGetaway\",\"upTo\":100}]";
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(Wrap(OkMission.Replace(good, bands))));
    }

    [Fact]
    public void FromJson_AcceptsABandAtZero_AndAMissionWithoutKilled()
    {
        var cat = MissionCatalogue.FromJson(Wrap(OkMission.Replace("\"upTo\":40", "\"upTo\":0")));
        Assert.Equal(FailureOutcome.CharacterWounded, cat.Get("a").OutcomeFor(0));
        Assert.Equal(FailureOutcome.CleanGetaway, cat.Get("a").OutcomeFor(1));
    }

    [Fact]
    public void FromJson_RejectsAnUnknownHolding_AndAnUnknownOptionalSkill()
    {
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(Wrap(OkMission.Replace("\"rewardGold\":0", "\"rewardGold\":0,\"producesHolding\":\"Castle\""))));
        var cat = MissionCatalogue.FromJson(Wrap(OkMission.Replace("\"rewardGold\":0", "\"rewardGold\":0,\"optionalSkills\":[\"Flying\"]")));
        Assert.Throws<FormatException>(() => cat.ValidateSkills(SkillCatalogue.Default));
    }

    [Fact]
    public void TheOldFieldsAreGone_FromTheDataFile()
    {
        string json = System.IO.File.ReadAllText(CityMapDataTests.FindUp("src/AdventurersGuild.Core/Data/mock_missions.json"));
        foreach (var gone in new[] { "\"successChance\"", "\"extraAgentChanceBonus\"", "\"maxSuccessChance\"", "\"failureTable\"", "\"teamMax\"" })
            Assert.DoesNotContain(gone, json);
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
        var m = MissionCatalogue.Default.Get("bribe_guards"); // MOCK: team 2, so at most 5 (teamMin + 3); needs Persuasion 1
        MissionAgent P(string id) => Agent(id, ("Persuasion", 1));
        Assert.False(MissionCoverage.Evaluate(m, new[] { P("a") }).CanStart);                          // below min
        Assert.True(MissionCoverage.Evaluate(m, new[] { P("a"), P("b") }).CanStart);                   // min
        Assert.True(MissionCoverage.Evaluate(m, new[] { P("a"), P("b"), P("c"), P("d"), P("e") }).CanStart);   // max = min + 3
        var over = MissionCoverage.Evaluate(m, new[] { P("a"), P("b"), P("c"), P("d"), P("e"), P("f") });      // above max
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
        Assert.Null(result.Outcome);
        Assert.Equal(0, result.InfamyChange);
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
    public void Failure_Captured_ImprisonsOneRandomParticipant_AndRecoversOnTheClock()
    {
        // pickpocket bands (MOCK): Captured to 15. Score 10 -> Captured; victim index 1.
        var r = Runner(new ScriptedRandom(new[] { 0.99 }, new[] { 10, 1 }));
        var a = Agent("a", ("Thievery", 1));
        var b = Agent("b");
        r.Start(Pickpocket, new[] { a, b }, Market, GameDate.Start);
        var result = Assert.Single(r.Advance(new GameDate(PD)));

        Assert.False(result.Success);
        Assert.Equal(FailureOutcome.CharacterCaptured, result.Outcome);
        Assert.Equal(10, result.Score);
        Assert.False(result.SafehouseApplied);
        Assert.Equal(60, result.Chance);   // base 50 + one extra (+10)
        Assert.Equal("b", result.Affected!.CharacterId);
        Assert.Equal(0, result.GoldGained);
        Assert.Equal(100, r.Guild.Gold);
        Assert.Equal(StatusKind.Available, a.Status.Kind);
        Assert.Equal(StatusKind.Imprisoned, b.Status.Kind);
        var until = new GameDate(PD + Settings.ImprisonedDays);
        Assert.Equal(until, b.Status.Until);
        Assert.Equal(CharacterOutcome.Imprisoned, result.Participants[1].Outcome);
        Assert.Contains("B is captured and imprisoned", result.Summary);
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
        // pickpocket bands (MOCK): Wounded 16 to 25. Score 20 -> Wounded.
        var r = Runner(new ScriptedRandom(new[] { 0.99 }, new[] { 20, 0 }));
        var a = Agent("a", ("Thievery", 1));
        r.Start(Pickpocket, new[] { a }, Market, GameDate.Start);
        var result = Assert.Single(r.Advance(new GameDate(PD)));
        Assert.Equal(FailureOutcome.CharacterWounded, result.Outcome);
        Assert.Equal(StatusKind.Wounded, a.Status.Kind);
        Assert.Equal(new GameDate(PD + Settings.WoundedDays), a.Status.Until);
        // A wounded character cannot be assigned until recovered.
        Assert.False(r.Start(Pickpocket, new[] { a }, Market, new GameDate(3)).Started);
        r.Advance(new GameDate(PD + Settings.WoundedDays));
        Assert.True(r.Start(Pickpocket, new[] { a }, Market, new GameDate(PD + Settings.WoundedDays)).Started);
    }

    [Fact]
    public void Failure_FightBrokeOut_ReducesDistrictControl_AndHarmsNobody()
    {
        var gather = MissionCatalogue.Default.Get("gather_intel"); // MOCK bands: Wounded to 10, Fight Broke Out 11 to 20
        var r = Runner(new ScriptedRandom(new[] { 0.99 }, new[] { 15 }));
        var a = Agent("a", ("Gather Information", 1));
        r.Start(gather, new[] { a }, Market, GameDate.Start);
        var result = Assert.Single(r.Advance(new GameDate(gather.DurationDays)));
        Assert.Equal(FailureOutcome.FightBrokeOut, result.Outcome);
        Assert.Equal(Settings.ControlLossAmount, result.ControlLost);
        Assert.Equal(Settings.ControlLossAmount, r.ControlLost("market_square"));
        Assert.Equal(0, r.ControlLost("docks"));
        Assert.Equal(StatusKind.Available, a.Status.Kind);
        Assert.Equal(CharacterOutcome.Unharmed, result.Participants[0].Outcome);
    }

    [Fact]
    public void Failure_CloseCallAndCleanGetaway_HaveNoLastingEffect_AndRollNoVictim()
    {
        foreach (var (score, outcome) in new[] { (40, FailureOutcome.CloseCall), (90, FailureOutcome.CleanGetaway) })
        {
            var r = Runner(new ScriptedRandom(new[] { 0.99 }, new[] { score }));   // a victim roll would throw (queue empty)
            var a = Agent("a", ("Thievery", 1));
            r.Start(Pickpocket, new[] { a }, Market, GameDate.Start);
            var result = Assert.Single(r.Advance(new GameDate(PD)));
            Assert.False(result.Success);
            Assert.Equal(outcome, result.Outcome);
            Assert.Null(result.Affected);
            Assert.Equal(0, result.ControlLost);
            Assert.Equal(StatusKind.Available, a.Status.Kind);
            Assert.Equal(100, r.Guild.Gold);
        }
    }

    [Fact]
    public void ExtraCharacter_TurnsAMissIntoAHit()
    {
        // chance 50 alone, 60 with one extra; roll 55 fails alone, succeeds with the extra.
        var alone = Runner(new ScriptedRandom(new[] { 0.55 }, new[] { 90 }));
        var a1 = Agent("a", ("Thievery", 1));
        alone.Start(Pickpocket, new[] { a1 }, Market, GameDate.Start);
        var lost = Assert.Single(alone.Advance(new GameDate(PD)));
        Assert.False(lost.Success);
        Assert.Equal(50, lost.Chance);
        Assert.Equal(55.0, lost.Roll, 6);

        var team = Runner(new ScriptedRandom(new[] { 0.55 }));
        team.Start(Pickpocket, new[] { Agent("a", ("Thievery", 1)), Agent("b") }, Market, GameDate.Start);
        var won = Assert.Single(team.Advance(new GameDate(PD)));
        Assert.True(won.Success);
        Assert.Equal(60, won.Chance);
    }

    [Fact]
    public void ChanceOfOneHundred_AlwaysSucceeds_AndZeroNeverDoes()
    {
        var sure = Runner(new ScriptedRandom(new[] { 0.9999999 }));
        sure.Start(Pickpocket with { BaseChance = 100 }, new[] { Agent("a", ("Thievery", 1)) }, Market, GameDate.Start);
        Assert.True(Assert.Single(sure.Advance(new GameDate(PD))).Success);
        var never = Runner(new ScriptedRandom(new[] { 0.0 }, new[] { 90 }));
        never.Start(Pickpocket with { BaseChance = 0 }, new[] { Agent("a", ("Thievery", 1)) }, Market, GameDate.Start);
        Assert.False(Assert.Single(never.Advance(new GameDate(PD))).Success);
    }

    static (List<string> log, int gold, int control) Simulate(int seed)
    {
        var r = Runner(new Random(seed), 0);
        var mission = MissionCatalogue.Default.Get("heist");
        var agents = Enumerable.Range(0, 4).Select(i => Agent("c" + i, ("Lockpicking", 2), ("Intimidation", 1))).ToList();
        var log = new List<string>();
        r.MissionFinished += x => log.Add($"{x.FinishedOn.DaysSinceStart}:{x.Success}:{x.Roll:R}:{x.Outcome}:{x.Score}:{string.Join(",", x.Participants.Select(p => p.Outcome))}");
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
        var r = Runner(new ScriptedRandom(new[] { 0.0, 0.99, 0.0 }, new[] { 90 }));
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
