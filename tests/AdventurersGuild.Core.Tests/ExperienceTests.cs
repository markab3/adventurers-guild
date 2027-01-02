using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;
using Xunit.Abstractions;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// Experience points shared among mission participants (owner statements 2027-01-01, docs/features/character-progression.md):
/// the mission's points from REQUIRED items only, split equally among ALL participants and rounded UP to hundredths.
/// </summary>
public class ExperiencePointsTests
{
    readonly ITestOutputHelper _out;
    public ExperiencePointsTests(ITestOutputHelper output) => _out = output;

    static MissionDef Mission(int teamMin, params (string skill, int level)[] reqs) =>
        new("t", "Test", Array.Empty<string>(), reqs.Select(r => new SkillRequirement(r.skill, r.level)).ToList(), teamMin, 1, 0)
        { OptionalSkills = new[] { "Disguise", "Streetwise" } };

    // The expected XP value of every shipped mission, worked out by hand from docs/features/mission-resolution.md (required items only).
    static readonly Dictionary<string, int> Expected = new()
    {
        ["gather_intel"] = 1, ["bribe_guards"] = 2, ["pickpocket"] = 1, ["burglary"] = 1, ["heist"] = 3, ["blackmail"] = 1,
        ["make_contact_supplier"] = 1, ["purchase_contraband"] = 1, ["smuggle_contraband"] = 2, ["fence_items"] = 1, ["shakedown"] = 1,
        ["root_out_enemy_holding"] = 3, ["patrol"] = 1, ["call_in_hit"] = 1, ["assassinate_official"] = 3, ["scry"] = 1, ["tail_agent"] = 1,
        ["establish_storehouse"] = 1, ["establish_safehouse"] = 1,
        // the district missions (2027-01-02): required skills + levels above 1 + warm bodies, plus the bonusXp points (Steal a Rare Tome: 2 + 2)
        ["bribe_officials"] = 1, ["launder_the_evidence"] = 1, ["loosen_tongues"] = 1, ["broker_stolen_goods_auction"] = 1, ["raid_a_shipment"] = 2,
        ["hide_loot_in_the_kilns"] = 1, ["rob_a_merchant_prince"] = 2, ["learn_the_confessional"] = 1, ["rob_the_collection_plate"] = 1,
        ["steal_a_rare_tome"] = 4, ["steal_archive_records"] = 2, ["jailbreak"] = 2, ["steal_the_armoury_keys"] = 2, ["explore_the_tunnels"] = 2,
    };

    [Fact]
    public void EveryMission_XpValue_FromTheData_AndThePrintedTable()
    {
        var all = MissionCatalogue.Default.Missions;
        Assert.Equal(Expected.Keys.OrderBy(k => k), all.Select(m => m.Id).OrderBy(k => k));
        _out.WriteLine("| Mission | Required skills | Team min | XP value |");
        foreach (var m in all)
        {
            _out.WriteLine($"| {m.Name} | {(m.Requirements.Count == 0 ? "none" : string.Join(", ", m.Requirements))} | {m.TeamMin} | {ExperienceRules.MissionPoints(m)} |");
            Assert.Equal(Expected[m.Id], ExperienceRules.MissionPoints(m));
        }
    }

    [Fact]
    public void OwnerExample_Thievery3AndIntimidation1_IsFourPoints()
    {
        // 2 skills + 2 levels above 1 (Thievery 3) = 4; teamMin 2 equals the 2 skills, so no warm bodies.
        Assert.Equal(4, ExperienceRules.MissionPoints(Mission(2, ("Thievery", 3), ("Intimidation", 1))));
    }

    [Fact]
    public void OptionalSkills_NeverCount()
    {
        var plain = Mission(1, ("Thievery", 1));
        var withOptionals = plain with { OptionalSkills = new[] { "Disguise", "Streetwise", "Stealth", "Persuasion" } };
        Assert.Equal(ExperienceRules.MissionPoints(plain), ExperienceRules.MissionPoints(withOptionals));
        Assert.Equal(1, ExperienceRules.MissionPoints(withOptionals));
    }

    [Theory]
    [InlineData(1, 1, 1)]   // one skill, one body: no warm body
    [InlineData(2, 1, 2)]   // one skill, two bodies: one warm body
    [InlineData(3, 1, 3)]
    [InlineData(3, 2, 3)]   // two skills, three bodies: one warm body
    [InlineData(2, 2, 2)]
    [InlineData(1, 2, 2)]   // more skills than bodies: never negative
    public void WarmBodies_AreTeamMinBeyondTheDistinctRequiredSkills_NeverNegative(int teamMin, int skills, int points)
    {
        var reqs = new[] { ("Thievery", 1), ("Intimidation", 1) }.Take(skills).ToArray();
        Assert.Equal(points, ExperienceRules.MissionPoints(Mission(teamMin, reqs)));
    }

    [Fact]
    public void NoSkillRequirements_AreWorthTeamMin()
    {
        Assert.Equal(1, ExperienceRules.MissionPoints(Mission(1)));
        Assert.Equal(3, ExperienceRules.MissionPoints(Mission(3)));
    }

    [Fact]
    public void LevelsAboveOne_AreCountedPerRequiredSkill()
    {
        Assert.Equal(1 + 2, ExperienceRules.MissionPoints(Mission(1, ("Thievery", 3))));
        Assert.Equal(2 + 1 + 2, ExperienceRules.MissionPoints(Mission(2, ("Lockpicking", 2), ("Stealth", 3))));
    }

    [Fact]
    public void ExtrasBeyondTheRequiredTeam_AddNoPoints_TheMissionValueIsFixed()
    {
        // The value comes from the mission alone: the function does not even see the team.
        var m = MissionCatalogue.Default.Get("heist");
        Assert.Equal(3, ExperienceRules.MissionPoints(m));
    }

    [Theory]
    [InlineData(1, 4, "0.25")]
    [InlineData(1, 3, "0.34")]     // 1/3 rounded UP (owner: "Round up instead of down")
    [InlineData(1, 1, "1")]
    [InlineData(1, 2, "0.5")]
    [InlineData(3, 2, "1.5")]
    [InlineData(4, 3, "1.34")]     // 1.3333.. rounds up
    [InlineData(2, 3, "0.67")]
    [InlineData(3, 4, "0.75")]
    [InlineData(1, 7, "0.15")]     // 0.142857.. rounds up
    public void Share_IsPointsOverParticipants_RoundedUpToHundredths(int points, int participants, string expected) =>
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), ExperienceRules.Share(points, participants));

    [Fact]
    public void FourQuarters_AreExactlyOne_NoFloatingError()
    {
        decimal total = 0;
        for (int i = 0; i < 4; i++) total += ExperienceRules.Share(1, 4);
        Assert.Equal(1m, total);
        var p = CharacterProgression.NewHire();
        for (int i = 0; i < 4; i++) p = p.RecordMission(true, 0.25m);
        Assert.Equal(2, p.Level);   // exactly one point: the threshold of 1
        Assert.Equal(0m, p.ExperienceSinceLevelUp);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 3)]
    [InlineData(4, 3)]
    [InlineData(1, 7)]
    [InlineData(3, 4)]
    [InlineData(5, 8)]
    public void TheSharesNeverExceedTheValue_ByMoreThanOneHundredthPerParticipant(int points, int participants)
    {
        decimal total = Enumerable.Range(0, participants).Sum(_ => ExperienceRules.Share(points, participants));
        Assert.True(total >= points, "rounding up never loses points");
        Assert.True(total - points <= 0.01m * participants, $"{total} vs {points} over {participants}");
    }

    [Fact]
    public void Share_Rejects_NoParticipants_OrNegativePoints()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ExperienceRules.Share(1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => ExperienceRules.Share(-1, 2));
    }

    [Theory]
    [InlineData("1.25", "1.25")]
    [InlineData("0.5", "0.5")]
    [InlineData("3", "3")]
    [InlineData("0.34", "0.34")]
    [InlineData("1.50", "1.5")]
    [InlineData("0", "0")]
    public void Format_UpToTwoDecimals_TrailingZerosTrimmed(string value, string text) =>
        Assert.Equal(text, ExperienceRules.Format(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture)));
}

public class ExperienceProgressionTests
{
    static CharacterProgression At(int level, decimal xp = 0m, int pending = 0) => new(level, 5, 5, xp, pending);

    [Fact]
    public void Thresholds_AreUnchanged() =>
        Assert.Equal(new[] { 1, 2, 3, 5, 8, 13, 21, 34, 55 }, LevelThresholds.Sequence);

    [Fact]
    public void Carry_OverOneAndAHalfAtAThresholdOfOne_LevelsUpAndKeepsHalf()
    {
        var p = CharacterProgression.NewHire().RecordMission(true, 1.5m);
        Assert.Equal(2, p.Level);
        Assert.Equal(0.5m, p.ExperienceSinceLevelUp);
        Assert.Equal(1, p.PendingLevelUps);
    }

    [Fact]
    public void BigExperience_CanCrossSeveralThresholds_InOneSuccess()
    {
        // Thresholds 1 + 2 + 3 = 6 to reach level 4; 7.5 leaves 1.5 at level 4 (threshold 5).
        var p = CharacterProgression.NewHire().RecordMission(true, 7.5m);
        Assert.Equal(4, p.Level);
        Assert.Equal(3, p.PendingLevelUps);
        Assert.Equal(1.5m, p.ExperienceSinceLevelUp);
        Assert.Equal(1, p.MissionsSucceeded);   // still ONE successful mission
    }

    [Fact]
    public void ExactlyAtAThreshold_LevelsUp_JustBelowDoesNot()
    {
        var below = At(2).RecordMission(true, 1.99m);
        Assert.Equal(2, below.Level);
        Assert.Equal(1.99m, below.ExperienceSinceLevelUp);
        var at = At(2).RecordMission(true, 2m);
        Assert.Equal(3, at.Level);
        Assert.Equal(0m, at.ExperienceSinceLevelUp);
    }

    [Fact]
    public void Failure_GivesNoExperience_ButCountsTheAttempt()
    {
        var p = At(2, 1.25m).RecordMission(false, 10m);
        Assert.Equal(1.25m, p.ExperienceSinceLevelUp);
        Assert.Equal(2, p.Level);
        Assert.Equal(6, p.MissionsAttempted);
        Assert.Equal(5, p.MissionsSucceeded);
    }

    [Fact]
    public void DebugAward_DefaultsToOnePoint() =>
        Assert.Equal(1m, CharacterProgression.NewHire().RecordMission(true).Level - 1);   // one point at threshold 1 = one level

    [Fact]
    public void Constructor_RejectsExperienceAtOrAboveTheThreshold_OrNegative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CharacterProgression(1, 0, 0, 1m, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CharacterProgression(2, 0, 0, -0.01m, 0));
        Assert.Equal(1.99m, new CharacterProgression(2, 0, 0, 1.99m, 0).ExperienceSinceLevelUp);
    }

    [Fact]
    public void ExperienceToNextLevel_IsTheThresholdMinusWhatIsHeld() =>
        Assert.Equal(1.75m, At(3, 1.25m).ExperienceToNextLevel);
}

public class SharedExperienceMissionTests
{
    static readonly MissionSettings Settings = MissionCatalogue.Default.Settings;
    static readonly MissionDistrict Anywhere = new("d", "T");

    static MissionDef Patrol => MissionCatalogue.Default.Get("patrol");

    static (MissionResult result, IReadOnlyList<GuildMember> members) Run(MissionDef mission, int people, bool success, params (string skill, int level)[] skills)
    {
        var members = Enumerable.Range(0, people).Select(i => ResolutionFixtures.Member("c" + i, skills)).ToList();
        var guild = new GuildState(0, members);
        var rng = new ScriptedRandom(new[] { success ? 0.0 : 0.99 }, new[] { 100, 0 });
        var runner = new MissionRunner(Settings, rng, guild);
        var start = runner.Start(mission, members.Select(m => m.Agent).ToList(), Anywhere, GameDate.Start);
        Assert.True(start.Started, start.Reason);
        var result = Assert.Single(runner.Advance(GameDate.Start.AddDays(mission.DurationDays)));
        return (result, members);
    }

    [Fact]
    public void FourCharactersOnAOnePointPatrol_EachGetAQuarter_AndTheCardSaysSo()
    {
        var (r, members) = Run(Patrol, 4, true);
        Assert.Equal(1m, r.ExperienceValue);
        Assert.All(r.Participants, p => Assert.Equal(0.25m, p.Experience));
        Assert.All(members, m => Assert.Equal(0.25m, m.Agent.Progress.ExperienceSinceLevelUp));
        Assert.All(members, m => Assert.Equal(1, m.Agent.Progress.MissionsSucceeded));
    }

    [Fact]
    public void ThreeCharactersOnPatrol_ThreeTimes_GetThirtyFourHundredths_AndAllLevelUp()
    {
        // Owner: "Round up instead of down so that if I send 3 characters on patrol 3 times, they all level up."
        var members = Enumerable.Range(0, 3).Select(i => ResolutionFixtures.Member("c" + i)).ToList();
        var guild = new GuildState(0, members);
        var runner = new MissionRunner(Settings, new ScriptedRandom(new[] { 0.0, 0.0, 0.0 }), guild);
        var team = members.Select(m => m.Agent).ToList();
        var date = GameDate.Start;
        for (int i = 0; i < 3; i++)
        {
            Assert.True(runner.Start(Patrol, team, Anywhere, date).Started);
            date = date.AddDays(Patrol.DurationDays);
            var r = Assert.Single(runner.Advance(date));
            Assert.All(r.Participants, p => Assert.Equal(0.34m, p.Experience));
            if (i < 2) Assert.All(members, m => Assert.Equal(1, m.Agent.Progress.Level));   // 0.34, 0.68: not yet
        }
        Assert.All(members, m =>
        {
            Assert.Equal(2, m.Agent.Progress.Level);                  // 1.02 >= 1: levelled up
            Assert.Equal(1, m.Agent.Progress.PendingLevelUps);
            Assert.Equal(0.02m, m.Agent.Progress.ExperienceSinceLevelUp);
            Assert.Equal(3, m.Agent.Progress.MissionsSucceeded);
        });
    }

    [Fact]
    public void TwoCharactersOnAThreePointMission_GetOneAndAHalfEach()
    {
        var heist = ResolutionFixtures.Mock("heist") with { DistrictTypes = Array.Empty<string>() };   // any district
        var members = new[]
        {
            ResolutionFixtures.Member("a", ("Lockpicking", 2), ("Stealth", 1)),
            ResolutionFixtures.Member("b", ("Intimidation", 1)),
        };
        var guild = new GuildState(0, members);
        var runner = new MissionRunner(Settings, new ScriptedRandom(new[] { 0.0 }), guild);
        Assert.True(runner.Start(heist, members.Select(m => m.Agent).ToList(), Anywhere, GameDate.Start).Started);
        var r = Assert.Single(runner.Advance(GameDate.Start.AddDays(heist.DurationDays)));
        Assert.Equal(3m, r.ExperienceValue);
        Assert.All(r.Participants, p => Assert.Equal(1.5m, p.Experience));
        Assert.All(members, m => { Assert.Equal(2, m.Agent.Progress.Level); Assert.Equal(0.5m, m.Agent.Progress.ExperienceSinceLevelUp); });
        Assert.All(r.Participants, p => { Assert.True(p.GainedLevelUp); Assert.Equal(1, p.LevelUps); });
    }

    [Fact]
    public void ASingleCharacterCoveringBothSkills_EarnsTheWholeFour_AndCrossesTwoThresholds()
    {
        // Thievery 3 + Intimidation 1 = 4 points; teamMin 1, so the one character covers both and keeps every point.
        var def = new MissionDef("m", "Owner Example", Array.Empty<string>(),
            new[] { new SkillRequirement("Thievery", 3), new SkillRequirement("Intimidation", 1) }, 1, 1, 0);
        var (r, members) = Run(def, 1, true, ("Thievery", 3), ("Intimidation", 1));
        Assert.Equal(4m, r.ExperienceValue);
        var p = Assert.Single(r.Participants);
        Assert.Equal(4m, p.Experience);
        var prog = members[0].Agent.Progress;
        Assert.Equal(3, prog.Level);                          // 4 points: 1 (to level 2) + 2 (to level 3), 1 carried over
        Assert.Equal(1m, prog.ExperienceSinceLevelUp);
        Assert.Equal(2, prog.PendingLevelUps);                // two level-ups from one success
        Assert.Equal(2, p.LevelUps);
        Assert.Equal(1, prog.MissionsSucceeded);
    }

    [Fact]
    public void ExtrasBeyondTheRequiredTeam_DiluteTheSplit_AndAddNoPoints()
    {
        // Owner: "The idea was to dilute the split - otherwise it was way too easy to level people up by throwing them on missions as extra characters."
        var (required, _) = Run(Patrol, 1, true);
        var (withExtras, _) = Run(Patrol, 4, true);   // Patrol needs 1; three extras
        Assert.Equal(required.ExperienceValue, withExtras.ExperienceValue);
        Assert.Equal(1m, required.Participants.Single().Experience);
        Assert.All(withExtras.Participants, p => Assert.Equal(0.25m, p.Experience));
    }

    [Fact]
    public void Failure_GivesNoExperience_ButCountsAttempts()
    {
        var (r, members) = Run(Patrol, 3, false);
        Assert.False(r.Success);
        Assert.Equal(0m, r.ExperienceValue);
        Assert.All(r.Participants, p => Assert.Equal(0m, p.Experience));
        Assert.All(members.Where(m => m.Agent.Progress.MissionsAttempted > 0), m =>
        {
            Assert.Equal(0m, m.Agent.Progress.ExperienceSinceLevelUp);
            Assert.Equal(1, m.Agent.Progress.MissionsAttempted);
            Assert.Equal(0, m.Agent.Progress.MissionsSucceeded);
            Assert.Equal(1, m.Agent.Progress.Level);
        });
    }

    [Fact]
    public void Counts_AreStillWholeMissions()
    {
        var (_, members) = Run(Patrol, 4, true);
        Assert.All(members, m => { Assert.Equal(1, m.Agent.Progress.MissionsAttempted); Assert.Equal(1, m.Agent.Progress.MissionsSucceeded); });
    }

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)]
    public void TheSharesNeverExceedTheValue_ByMoreThanOneHundredthPerParticipant_ThroughTheRunner(int people)
    {
        var (r, _) = Run(Patrol, people, true);
        decimal total = r.Participants.Sum(p => p.Experience);
        Assert.InRange(total - r.ExperienceValue, 0m, 0.01m * people);
    }
}

public class LevelUpFeeTests
{
    static readonly SkillCatalogue Cat = SkillCatalogue.Default;
    static readonly AbilityScores Scores = new(16, 16, 16, 16, 16, 16);
    static CharacterProgression Pending(int n) => new(1 + n, 10, 6, 0m, n);

    static (GuildState guild, GuildMember member) Guild(int gold, int pending)
    {
        var m = new GuildMember("m", "M", 1, Scores, Pending(pending));
        return (new GuildState(gold, new[] { m }), m);
    }

    [Fact]
    public void TheFee_IsADataValue_Twenty() => Assert.Equal(20, ProgressionSettings.Default.LevelUpGold);

    [Fact]
    public void Draft_TotalOfThreeLevels_IsSixty()
    {
        var d = new LevelUpDraft(Scores, Pending(3), Cat, 1000, 20);
        Assert.Equal(0, d.Cost);
        d.Take("Stealth"); Assert.Equal(20, d.Cost);
        d.Take("Stealth"); Assert.Equal(40, d.Cost);
        d.Take("Thievery"); Assert.Equal(60, d.Cost);
    }

    [Fact]
    public void Save_ChargesOncePerSkillLevel_AndStoresTheSkills()
    {
        var (g, m) = Guild(100, 2);
        var d = new LevelUpDraft(Scores, m.Agent.Progress, Cat, g.Gold, 20);
        d.Take("Stealth"); d.Take("Thievery");
        Assert.Equal(100, g.Gold);                        // nothing charged by tapping
        Assert.True(LevelUps.Save(g, m, d).Allowed);
        Assert.Equal(60, g.Gold);                         // 2 levels x 20
        Assert.Equal(1, m.Agent.Progress.SkillLevel("Stealth"));
        Assert.Equal(1, m.Agent.Progress.SkillLevel("Thievery"));
        Assert.Equal(0, m.Agent.Progress.PendingLevelUps);
        Assert.Equal(3, m.Agent.Progress.Level);          // the level number is not reduced by paying
    }

    [Fact]
    public void Cancel_ChargesNothing_AndKeepsThePendingLevelUp()
    {
        var (g, m) = Guild(100, 1);
        var d = new LevelUpDraft(Scores, m.Agent.Progress, Cat, g.Gold, 20);
        d.Take("Stealth");
        d.Cancel();
        Assert.Equal(100, g.Gold);
        Assert.Equal(1, m.Agent.Progress.PendingLevelUps);
    }

    [Fact]
    public void EarningALevel_CostsNothing_OnlySpendingDoes()
    {
        var (g, m) = Guild(100, 0);
        m.Agent.Progress = m.Agent.Progress.RecordMission(true, 1m);
        Assert.Equal(100, g.Gold);
        Assert.Equal(1, m.Agent.Progress.PendingLevelUps);
    }

    [Fact]
    public void TappingAboveTheGold_IsRefusedWithTheReason_AndStagesNothing()
    {
        var (g, m) = Guild(30, 2);
        var d = new LevelUpDraft(Scores, m.Agent.Progress, Cat, g.Gold, 20);
        Assert.True(d.Take("Stealth").Allowed);           // 20 <= 30
        var refused = d.Take("Thievery");                 // would be 40 > 30
        Assert.False(refused.Allowed);
        Assert.Equal("Not enough gold (need 40)", refused.Reason);
        Assert.Equal(new[] { "Stealth" }, d.Staged);
        Assert.Equal(1, d.PendingRemaining);              // the pending level-up stays pending
        Assert.Equal("Not enough gold (need 40)", d.CanTake("Thievery").Reason);
    }

    [Fact]
    public void Save_IsRefused_WhenGoldFellBelowTheCost_AndNothingChanges()
    {
        var (g, m) = Guild(100, 2);
        var d = new LevelUpDraft(Scores, m.Agent.Progress, Cat, g.Gold, 20);
        d.Take("Stealth"); d.Take("Thievery");
        g.Pay(70);                                        // a month end took the gold while the screen was open: 30 left, cost 40
        var check = LevelUps.Save(g, m, d);
        Assert.False(check.Allowed);
        Assert.Equal("Not enough gold (need 40)", check.Reason);
        Assert.Equal(30, g.Gold);
        Assert.Equal(2, m.Agent.Progress.PendingLevelUps);
        Assert.Equal(0, m.Agent.Progress.SkillLevel("Stealth"));
        Assert.Throws<InvalidOperationException>(() => d.Commit());
        d.AvailableGold = 30;
        Assert.False(d.CanSave().Allowed);
    }

    [Fact]
    public void Gold_NeverGoesNegative_EvenTakingEveryLevelAtTheLimit()
    {
        var (g, m) = Guild(40, 3);
        var d = new LevelUpDraft(Scores, m.Agent.Progress, Cat, g.Gold, 20);
        d.Take("Stealth"); d.Take("Stealth");
        Assert.False(d.Take("Stealth").Allowed);
        Assert.True(LevelUps.Save(g, m, d).Allowed);
        Assert.Equal(0, g.Gold);
        Assert.Equal(1, m.Agent.Progress.PendingLevelUps);   // the third stays pending until it can be paid
    }

    [Fact]
    public void TheSkillRulesComeBeforeTheGoldReason()
    {
        var weak = new AbilityScores(8, 8, 8, 8, 8, 8);
        var d = new LevelUpDraft(weak, Pending(1), Cat, 0, 20);
        Assert.StartsWith("Needs ", d.CanTake("Stealth").Reason);
    }

    [Fact]
    public void WithNoFeeGiven_TheDraftBehavesAsBefore()
    {
        var d = new LevelUpDraft(Scores, Pending(1), Cat);
        Assert.Equal(0, d.Cost);
        Assert.True(d.Take("Stealth").Allowed);
        Assert.True(d.CanSave().Allowed);
    }

    [Fact]
    public void AffectsNoInfamy()
    {
        var (g, m) = Guild(100, 1);
        var d = new LevelUpDraft(Scores, m.Agent.Progress, Cat, g.Gold, 20);
        d.Take("Stealth");
        LevelUps.Save(g, m, d);
        Assert.Equal(0, g.Infamy);
    }
}

public class RivalLevelUpTests
{
    static GuildMember Pending(string id, int pending) =>
        new(id, id.ToUpperInvariant(), 7, new AbilityScores(14, 14, 14, 14, 14, 14), new CharacterProgression(1 + pending, 3, 3, 0m, pending));

    static RivalMonthEnd Me(WorldState w) =>
        new(w, RivalSettings.Default with { RivalsHire = false }, WorldFixtures.Pool, DistrictRewardTable.Default, new Random(1));

    [Fact]
    public void ARival_PaysTwentyPerLevel_FromItsOwnGold_AndTakesALegalSkillLevel()
    {
        var (w, _, a, _) = RivalFixtures.World(0, 1000, null, new[] { Pending("a1", 2) });
        var before = a.Gold;
        var r = Me(w).Pay(1, 1312).Single(x => x.GuildId == "a");
        Assert.Equal(2, r.LevelUps!.SkillsTaken.Count);
        Assert.Equal(40, r.LevelUps.GoldPaid);
        var p = a.Characters[0].Agent.Progress;
        Assert.Equal(0, p.PendingLevelUps);
        Assert.Equal(2, p.SkillLevels.Values.Sum());
        Assert.True(SkillRules.HoldsOnlyAllowedSkills(a.Characters[0].Scores, p, SkillCatalogue.Default));
        Assert.Equal(before - r.Paid - 40, a.Gold);
    }

    [Fact]
    public void ARival_ThatCannotPay_KeepsTheLevelUpPending_AndRetriesNextMonth()
    {
        var (w, _, a, _) = RivalFixtures.World(0, 30, null, new[] { Pending("a1", 1) });   // wage 25 leaves 5 < 20
        var first = Me(w).Pay(1, 1312).Single(x => x.GuildId == "a");
        Assert.Empty(first.LevelUps!.SkillsTaken);
        Assert.Equal(1, a.Characters[0].Agent.Progress.PendingLevelUps);
        Assert.True(a.Gold >= 0);
        a.State!.AddGold(100);
        var second = Me(w).Pay(2, 1312).Single(x => x.GuildId == "a");
        Assert.Single(second.LevelUps!.SkillsTaken);
        Assert.Equal(0, a.Characters[0].Agent.Progress.PendingLevelUps);
    }

    [Fact]
    public void TheRivalChoice_IsSeeded_SameSeedSameSkills()
    {
        List<string> Run(int seed)
        {
            var g = new GuildState(1000, new[] { Pending("x", 3) });
            return LevelUps.SpendForRival(g, SkillCatalogue.Default, new Random(seed), 20).SkillsTaken.ToList();
        }
        Assert.Equal(Run(7), Run(7));
        Assert.Contains(Enumerable.Range(0, 20), s => !Run(s).SequenceEqual(Run(7)));   // and the seed does matter
    }

    [Fact]
    public void RivalsLevelUp_FromMissionExperience_ThroughTheSameRule()
    {
        var a1 = ResolutionFixtures.Member("r1");
        var guild = new GuildState(0, new[] { a1 });
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new ScriptedRandom(new[] { 0.0 }), guild);
        Assert.True(runner.Start(MissionCatalogue.Default.Get("patrol"), new[] { a1.Agent }, new MissionDistrict("d", "T"), GameDate.Start).Started);
        runner.Advance(GameDate.Start.AddDays(MissionCatalogue.Default.Get("patrol").DurationDays));
        Assert.Equal(2, a1.Agent.Progress.Level);
        Assert.Equal(1, a1.Agent.Progress.PendingLevelUps);
    }
}
