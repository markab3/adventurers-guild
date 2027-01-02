using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

public class SkillCatalogueTests
{
    static readonly (string, Stat)[] Expected =
    {
        ("Alchemy", Stat.Int), ("Acrobatics", Stat.Dex), ("Arcane Spellcasting", Stat.Int),
        ("Combat: Ranged Weapons", Stat.Dex), ("Combat: Melee Weapons", Stat.Str), ("Deception", Stat.Cha),
        ("Disguise", Stat.Cha), ("Divine Spellcasting", Stat.Wis), ("Gather Information", Stat.Cha),
        ("History", Stat.Int), ("Intimidation", Stat.Str), ("Lockpicking", Stat.Dex), ("Magic Items", Stat.Int),
        ("Medicine", Stat.Wis), ("Nature", Stat.Wis), ("Persuasion", Stat.Cha), ("Poisons", Stat.Int),
        ("Politics", Stat.Cha), ("Religion", Stat.Wis), ("Stealth", Stat.Dex), ("Streetwise", Stat.Cha),
        ("Thievery", Stat.Dex), ("Tracking", Stat.Wis), ("Traps", Stat.Dex),
    };

    [Fact]
    public void Default_HasTheOwnersTwentyFourSkillsInOrderWithTheirStats()
    {
        var cat = SkillCatalogue.Default;
        Assert.Equal(24, cat.Skills.Count);
        Assert.Equal(Expected, cat.Skills.Select(s => (s.Name, s.Stat)).ToArray());
    }

    [Fact]
    public void Get_UnknownSkill_Throws()
    {
        Assert.Throws<ArgumentException>(() => SkillCatalogue.Default.Get("Pickpocketing"));
        Assert.False(SkillCatalogue.Default.Contains("Pickpocketing"));
    }

    [Fact]
    public void FromJson_ReadsData_AndRejectsBadStat()
    {
        var cat = SkillCatalogue.FromJson("{\"skills\":[{\"name\":\"X\",\"stat\":\"Con\"}]}");
        Assert.Equal(Stat.Con, cat.Get("X").Stat);
        Assert.Throws<FormatException>(() => SkillCatalogue.FromJson("{\"skills\":[{\"name\":\"X\",\"stat\":\"Luck\"}]}"));
        Assert.Throws<FormatException>(() => SkillCatalogue.FromJson("{}"));
    }

    [Fact]
    public void AbilityScores_Get_MapsEveryStat()
    {
        var s = new AbilityScores(1, 2, 3, 4, 5, 6);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, Enum.GetValues<Stat>().Select(s.Get).ToArray());
    }
}

public class LevelProgressionTests
{
    static readonly int[] Thresholds = { 1, 2, 3, 5, 8, 13, 21, 34, 55 };

    [Fact]
    public void NewHire_IsLevelOneWithZeroCounts()
    {
        var p = CharacterProgression.NewHire();
        Assert.Equal(1, p.Level);
        Assert.Equal(0, p.MissionsAttempted);
        Assert.Equal(0, p.MissionsSucceeded);
        Assert.Equal(0, p.ExperienceSinceLevelUp);
        Assert.Equal(0, p.PendingLevelUps);
        Assert.Empty(p.SkillLevels);
    }

    [Theory]
    [InlineData(1, 1)] [InlineData(2, 2)] [InlineData(3, 3)] [InlineData(4, 5)] [InlineData(5, 8)]
    [InlineData(6, 13)] [InlineData(7, 21)] [InlineData(8, 34)] [InlineData(9, 55)]
    [InlineData(10, 55)] [InlineData(11, 55)] [InlineData(50, 55)]
    public void ExperienceNeeded_PerLevel_FollowsTheSequenceThenRepeats55(int level, int needed) =>
        Assert.Equal(needed, LevelThresholds.ExperienceNeeded(level));

    [Fact]
    public void ExperienceNeeded_LevelBelowOne_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => LevelThresholds.ExperienceNeeded(0));

    [Fact]
    public void EveryThreshold_AndTheRepeatAt55_LevelsUpOnExactlyTheNthSuccess()
    {
        var p = CharacterProgression.NewHire();
        int total = 0;
        // Nine sequence levels, then three more at the repeating 55.
        var needs = Thresholds.Concat(new[] { 55, 55, 55 }).ToArray();
        for (int i = 0; i < needs.Length; i++)
        {
            for (int s = 1; s <= needs[i]; s++)
            {
                p = p.RecordMission(true);
                total++;
                if (s < needs[i])
                {
                    Assert.Equal(i + 1, p.Level);
                    Assert.Equal(s, p.ExperienceSinceLevelUp);
                    Assert.Equal(i, p.PendingLevelUps);
                }
            }
            Assert.Equal(i + 2, p.Level);          // gained exactly on the last success
            Assert.Equal(0, p.ExperienceSinceLevelUp); // count restarts
            Assert.Equal(i + 1, p.PendingLevelUps);
            Assert.Equal(total, p.MissionsSucceeded);
            Assert.Equal(total, p.MissionsAttempted);
        }
        Assert.Equal(1 + 2 + 3 + 5 + 8 + 13 + 21 + 34 + 55 * 4, total);
    }

    [Fact]
    public void Failure_CountsAnAttemptOnly()
    {
        var p = CharacterProgression.NewHire().RecordMission(false);
        Assert.Equal(1, p.MissionsAttempted);
        Assert.Equal(0, p.MissionsSucceeded);
        Assert.Equal(1, p.Level);
        Assert.Equal(0, p.PendingLevelUps);
    }

    [Fact]
    public void Failure_DoesNotResetProgressTowardsTheNextLevel()
    {
        var p = CharacterProgression.NewHire().RecordMission(true); // level 2
        p = p.RecordMission(true).RecordMission(false);             // 1 of 2 successes
        Assert.Equal(2, p.Level);
        Assert.Equal(1, p.ExperienceSinceLevelUp);
        Assert.Equal(1, p.ExperienceToNextLevel);
        p = p.RecordMission(true);
        Assert.Equal(3, p.Level);
    }

    [Fact]
    public void OneSuccess_NeverGivesMoreThanOneLevel()
    {
        var p = CharacterProgression.NewHire();
        for (int i = 0; i < 40; i++)
        {
            var next = p.RecordMission(true);
            Assert.InRange(next.Level - p.Level, 0, 1);
            Assert.InRange(next.PendingLevelUps - p.PendingLevelUps, 0, 1);
            p = next;
        }
    }

    [Fact]
    public void PendingLevelUps_AccumulateWhenNotSpent()
    {
        var p = CharacterProgression.NewHire();
        for (int i = 0; i < 1 + 2 + 3; i++) p = p.RecordMission(true);
        Assert.Equal(4, p.Level);
        Assert.Equal(3, p.PendingLevelUps);
    }

    [Fact]
    public void RecordMission_ReturnsNewInstance_OriginalUnchanged_AndKeepsSkills()
    {
        var p = new CharacterProgression(1, 0, 0, 0, 0, new Dictionary<string, int> { ["Stealth"] = 2 });
        var q = p.RecordMission(true);
        Assert.NotSame(p, q);
        Assert.Equal(0, p.MissionsAttempted);
        Assert.Equal(1, p.Level);
        Assert.Equal(2, q.SkillLevel("Stealth"));
    }

    [Fact]
    public void Deterministic_SameResultsGiveSameProgression()
    {
        var results = new[] { true, false, true, true, false, true, true, true, false, true };
        CharacterProgression Run() => results.Aggregate(CharacterProgression.NewHire(), (p, r) => p.RecordMission(r));
        var a = Run();
        var b = Run();
        Assert.Equal((a.Level, a.MissionsAttempted, a.MissionsSucceeded, a.ExperienceSinceLevelUp, a.PendingLevelUps),
                     (b.Level, b.MissionsAttempted, b.MissionsSucceeded, b.ExperienceSinceLevelUp, b.PendingLevelUps));
    }

    [Fact]
    public void Constructor_RejectsInconsistentValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CharacterProgression(0, 0, 0, 0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CharacterProgression(1, 0, 1, 0, 0));      // successes > attempts
        Assert.Throws<ArgumentOutOfRangeException>(() => new CharacterProgression(2, 5, 1, 2, 0));      // since > succeeded
        Assert.Throws<ArgumentOutOfRangeException>(() => new CharacterProgression(1, 1, 1, 1, 0));      // would already be level 2
        Assert.Throws<ArgumentOutOfRangeException>(() => new CharacterProgression(1, 0, 0, 0, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CharacterProgression(1, 0, 0, 0, 0, new Dictionary<string, int> { ["Stealth"] = 4 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CharacterProgression(1, 0, 0, 0, 0, new Dictionary<string, int> { ["Stealth"] = -1 }));
    }

    [Fact]
    public void Constructor_DropsLevelZeroSkills()
    {
        var p = new CharacterProgression(1, 0, 0, 0, 0, new Dictionary<string, int> { ["Stealth"] = 0, ["Traps"] = 1 });
        Assert.Equal(new[] { "Traps" }, p.SkillLevels.Keys.ToArray());
    }
}

public class SkillPurchaseTests
{
    static readonly SkillCatalogue Cat = SkillCatalogue.Default;

    static AbilityScores All(int v) => new(v, v, v, v, v, v);
    static CharacterProgression WithPending(int pending, params (string, int)[] skills) =>
        new(1 + pending, 100, 50, 0, pending, skills.ToDictionary(s => s.Item1, s => s.Item2));

    [Theory]
    [InlineData(9, 0)] [InlineData(10, 1)] [InlineData(12, 1)] [InlineData(13, 2)]
    [InlineData(15, 2)] [InlineData(16, 3)] [InlineData(30, 3)] [InlineData(0, 0)]
    public void MaxLevelForStat_Boundaries(int stat, int expected) =>
        Assert.Equal(expected, SkillRules.MaxLevelForStat(stat));

    [Fact]
    public void EveryLevelOfEverySkill_StatBoundaries_9_10_12_13_15_16()
    {
        // For each of the 24 skills and each skill level 1..3: allowed exactly when the stat is at least 10 / 13 / 16.
        var needs = new[] { 10, 13, 16 };
        foreach (var skill in Cat.Skills)
        foreach (int stat in new[] { 9, 10, 12, 13, 15, 16 })
        foreach (int level in new[] { 1, 2, 3 })
        {
            var scores = StatSetTo(skill.Stat, stat);
            // Hold the lower levels so only the stat decides; plenty pending.
            var held = level == 1 ? Array.Empty<(string, int)>() : new[] { (skill.Name, level - 1) };
            var p = WithPending(5, held);
            var check = SkillRules.CanTake(scores, p, Cat, skill.Name);
            bool expected = stat >= needs[level - 1];
            Assert.True(expected == check.Allowed, $"{skill.Name} level {level} with {skill.Stat} {stat}: {check.Reason}");
            if (!expected) Assert.Equal($"Needs {skill.Stat} {needs[level - 1]} (has {stat})", check.Reason);
            else Assert.Null(check.Reason);
        }
    }

    static AbilityScores StatSetTo(Stat stat, int value)
    {
        int[] v = { 8, 8, 8, 8, 8, 8 };
        v[(int)stat] = value;
        return new AbilityScores(v[0], v[1], v[2], v[3], v[4], v[5]);
    }

    [Fact]
    public void OnlyTheSkillsOwnStatCounts()
    {
        // Dex 18 does not help a Cha skill.
        var scores = new AbilityScores(8, 18, 8, 8, 8, 9);
        var check = SkillRules.CanTake(scores, WithPending(1), Cat, "Persuasion");
        Assert.False(check.Allowed);
        Assert.Equal("Needs Cha 10 (has 9)", check.Reason);
        Assert.True(SkillRules.CanTake(scores, WithPending(1), Cat, "Thievery").Allowed);
    }

    [Fact]
    public void NoPendingLevelUp_IsRefusedWithReason()
    {
        var check = SkillRules.CanTake(All(16), WithPending(0), Cat, "Stealth");
        Assert.False(check.Allowed);
        Assert.Equal("No pending level-up", check.Reason);
    }

    [Fact]
    public void AlreadyAtThree_IsRefusedWithReason()
    {
        var check = SkillRules.CanTake(All(18), WithPending(2, ("Stealth", 3)), Cat, "Stealth");
        Assert.False(check.Allowed);
        Assert.Equal("Already at level 3", check.Reason);
    }

    [Fact]
    public void ReasonOrder_MaxLevel_ThenStat_ThenPending()
    {
        // At 3 beats a (hypothetical) stat failure and no pending.
        Assert.Equal("Already at level 3", SkillRules.CanTake(All(8), WithPending(0, ("Stealth", 3)), Cat, "Stealth").Reason);
        // Stat beats no pending.
        Assert.Equal("Needs Dex 10 (has 8)", SkillRules.CanTake(All(8), WithPending(0), Cat, "Stealth").Reason);
        // Unknown skill first of all.
        Assert.Equal("Unknown skill 'Pickpocketing'", SkillRules.CanTake(All(8), WithPending(0), Cat, "Pickpocketing").Reason);
    }

    [Fact]
    public void Ordering_PreviousLevelNotHeld_IsRefused_ForAnExplicitLevel()
    {
        var p = WithPending(3);
        var c2 = SkillRules.CanTakeLevel(All(16), p, Cat, "Stealth", 2);
        Assert.False(c2.Allowed);
        Assert.Equal("Needs Stealth 1 first", c2.Reason);
        Assert.Equal("Needs Stealth 2 first", SkillRules.CanTakeLevel(All(16), WithPending(3, ("Stealth", 1)), Cat, "Stealth", 3).Reason);
        Assert.True(SkillRules.CanTakeLevel(All(16), p, Cat, "Stealth", 1).Allowed);
        Assert.True(SkillRules.CanTakeLevel(All(16), WithPending(3, ("Stealth", 1)), Cat, "Stealth", 2).Allowed);
    }

    [Fact]
    public void CanTakeLevel_AlreadyHeldAndOutOfRange()
    {
        var p = WithPending(3, ("Stealth", 2));
        Assert.Equal("Already has Stealth 2", SkillRules.CanTakeLevel(All(16), p, Cat, "Stealth", 2).Reason);
        Assert.False(SkillRules.CanTakeLevel(All(16), p, Cat, "Stealth", 0).Allowed);
        Assert.False(SkillRules.CanTakeLevel(All(16), p, Cat, "Stealth", 4).Allowed);
    }

    [Fact]
    public void Take_SpendsOnePendingLevelUp_RaisesTheSkillOneLevel_AndLeavesTheOriginal()
    {
        var p = WithPending(2, ("Stealth", 1));
        var q = SkillRules.Take(All(13), p, Cat, "Stealth");
        Assert.Equal(2, q.SkillLevel("Stealth"));
        Assert.Equal(1, q.PendingLevelUps);
        Assert.Equal(p.Level, q.Level);
        Assert.Equal(p.MissionsSucceeded, q.MissionsSucceeded);
        Assert.Equal(1, p.SkillLevel("Stealth"));
        Assert.Equal(2, p.PendingLevelUps);
    }

    [Fact]
    public void Take_WhenNotAllowed_ThrowsWithTheReason()
    {
        var ex = Assert.Throws<InvalidOperationException>(() => SkillRules.Take(All(9), WithPending(1), Cat, "Stealth"));
        Assert.Equal("Needs Dex 10 (has 9)", ex.Message);
    }

    [Fact]
    public void HoldsOnlyAllowedSkills_FlagsASkillAboveWhatTheStatAllows()
    {
        var p = new CharacterProgression(1, 0, 0, 0, 0, new Dictionary<string, int> { ["Thievery"] = 3 });
        Assert.True(SkillRules.HoldsOnlyAllowedSkills(new AbilityScores(8, 16, 8, 8, 8, 8), p, Cat));
        Assert.False(SkillRules.HoldsOnlyAllowedSkills(new AbilityScores(8, 15, 8, 8, 8, 8), p, Cat));
    }
}

public class LevelUpDraftTests
{
    static readonly SkillCatalogue Cat = SkillCatalogue.Default;
    static readonly AbilityScores Scores = new(8, 16, 10, 12, 11, 10);

    static CharacterProgression Start(int pending = 2) =>
        new(1 + pending, 10, 6, 0, pending, new Dictionary<string, int> { ["Stealth"] = 1 });

    static (int, int, int, decimal, int, string) Snapshot(CharacterProgression p) =>
        (p.Level, p.MissionsAttempted, p.MissionsSucceeded, p.ExperienceSinceLevelUp, p.PendingLevelUps,
         string.Join(",", p.SkillLevels.OrderBy(k => k.Key).Select(k => $"{k.Key}={k.Value}")));

    [Fact]
    public void NewDraft_HasNoChanges_AndEqualsTheCharacter()
    {
        var p = Start();
        var d = new LevelUpDraft(Scores, p, Cat);
        Assert.False(d.HasChanges);
        Assert.Same(p, d.Current);
        Assert.Equal(2, d.PendingRemaining);
    }

    [Fact]
    public void Take_StagesWithoutChangingTheCharacter()
    {
        var p = Start();
        var before = Snapshot(p);
        var d = new LevelUpDraft(Scores, p, Cat);
        Assert.True(d.Take("Thievery").Allowed);
        Assert.Equal(before, Snapshot(p));
        Assert.Equal(1, d.Current.SkillLevel("Thievery"));
        Assert.Equal(1, d.PendingRemaining);
        Assert.True(d.HasChanges);
        Assert.Equal(new[] { "Thievery" }, d.Staged);
    }

    [Fact]
    public void Cancel_LeavesTheCharacterUnchanged_AndDropsStagedChoices()
    {
        var p = Start();
        var before = Snapshot(p);
        var d = new LevelUpDraft(Scores, p, Cat);
        d.Take("Thievery");
        d.Take("Stealth");
        var result = d.Cancel();
        Assert.Same(p, result);
        Assert.Equal(before, Snapshot(result));
        Assert.Equal(before, Snapshot(d.Current));
        Assert.Empty(d.Staged);
        Assert.False(d.HasChanges);
    }

    [Fact]
    public void Commit_AppliesEveryStagedChoice_AndSpendsPendingLevelUps()
    {
        var p = Start();
        var d = new LevelUpDraft(Scores, p, Cat);
        d.Take("Thievery");
        d.Take("Stealth");
        var saved = d.Commit();
        Assert.Equal(1, saved.SkillLevel("Thievery"));
        Assert.Equal(2, saved.SkillLevel("Stealth"));
        Assert.Equal(0, saved.PendingLevelUps);
        Assert.Equal(p.Level, saved.Level);
        Assert.Equal(p.MissionsAttempted, saved.MissionsAttempted);
        Assert.Equal(2, p.PendingLevelUps); // original untouched
    }

    [Fact]
    public void CannotStageMoreThanPending()
    {
        var d = new LevelUpDraft(Scores, Start(2), Cat);
        Assert.True(d.Take("Thievery").Allowed);
        Assert.True(d.Take("Thievery").Allowed);
        var third = d.Take("Stealth");
        Assert.False(third.Allowed);
        Assert.Equal("No pending level-up", third.Reason);
        Assert.Equal(2, d.Staged.Count);
        Assert.Equal(2, d.Commit().SkillLevel("Thievery"));
    }

    [Fact]
    public void StagedChoices_FollowTheOrderRule()
    {
        // Thievery 1 then 2 in one session works (Dex 16); the draft sees its own staged level 1.
        var d = new LevelUpDraft(Scores, Start(3), Cat);
        d.Take("Thievery");
        d.Take("Thievery");
        d.Take("Thievery");
        Assert.Equal(3, d.Current.SkillLevel("Thievery"));
        Assert.Equal("Already at level 3", d.CanTake("Thievery").Reason);
    }

    [Fact]
    public void RefusedTake_StagesNothing()
    {
        var d = new LevelUpDraft(Scores, Start(2), Cat);
        var r = d.Take("Persuasion"); // Cha 10 allows level 1; make it fail with a Str skill instead
        Assert.True(r.Allowed);
        var bad = d.Take("Combat: Melee Weapons"); // Str 8
        Assert.False(bad.Allowed);
        Assert.Equal("Needs Str 10 (has 8)", bad.Reason);
        Assert.Single(d.Staged);
        Assert.Equal(1, d.PendingRemaining);
    }

    [Fact]
    public void ClosedDraft_RefusesFurtherChoices_AndSecondCommitThrows()
    {
        var d = new LevelUpDraft(Scores, Start(), Cat);
        d.Take("Thievery");
        d.Commit();
        Assert.False(d.Take("Stealth").Allowed);
        Assert.Throws<InvalidOperationException>(() => d.Commit());

        var d2 = new LevelUpDraft(Scores, Start(), Cat);
        d2.Cancel();
        Assert.False(d2.Take("Stealth").Allowed);
        Assert.Throws<InvalidOperationException>(() => d2.Commit());
    }

    [Fact]
    public void Deterministic_SameChoicesGiveSameResult()
    {
        CharacterProgression Run()
        {
            var d = new LevelUpDraft(Scores, Start(3), Cat);
            d.Take("Thievery"); d.Take("Stealth"); d.Take("Thievery");
            return d.Commit();
        }
        Assert.Equal(Snapshot(Run()), Snapshot(Run()));
    }
}
