using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

public class GeneratedSkillsTests
{
    // Test-only pool shaped like the MOCK one in game/scripts/mock/MockData.cs (values are arbitrary, not rules).
    static HirePool Pool(int statMin = 7, int statMax = 17) => new(
        Names: new CharacterNamePool(new[] { "A", "B", "C", "D" }, new[] { "E", "F", "G" }, new[] { "x", "y", "z" }, TestGenders.Alternating),
        Roles: new[] { "R1" },
        Skills: SkillCatalogue.Default.Skills.Select(s => s.Name).ToArray(),
        StatMin: statMin, StatMax: statMax,
        SkillCountMin: 1, SkillCountMax: 3,
        SkillLevelMin: 1, SkillLevelMax: 3,
        FeeMin: 30, FeeMax: 40,
        PortraitCount: 54) { Catalogue = SkillCatalogue.Default };

    [Fact]
    public void EveryGeneratedCandidate_OnlyHoldsSkillLevelsItsStatsAllow()
    {
        var cat = SkillCatalogue.Default;
        int checkedCandidates = 0;
        for (int seed = 0; seed < 300; seed++)
            foreach (var c in HireGenerator.Generate(seed, Pool(), extraCandidates: 2))
            {
                var p = CharacterProgression.NewHire(c.Skills);
                Assert.True(SkillRules.HoldsOnlyAllowedSkills(c.Scores, p, cat), $"seed {seed}, {c.Name}");
                Assert.All(c.Skills.Keys, k => Assert.True(cat.Contains(k), $"unknown skill {k}"));
                // Owner (2026-12-28): one random skill at level 1 (none only when no stat reaches 10).
                // Con has no skill, so only the other five stats count.
                bool anyLegal = c.Scores.All.Where(s => s.Label != "CON").Any(s => s.Value >= 10);
                Assert.Equal(anyLegal ? 1 : 0, c.Skills.Count);
                Assert.All(c.Skills.Values, v => Assert.Equal(1, v));
                Assert.Equal(1, p.Level);
                Assert.Equal(0, p.MissionsAttempted);
                Assert.Equal(0, p.MissionsSucceeded);
                checkedCandidates++;
            }
        Assert.Equal(300 * 5, checkedCandidates);
    }

    [Fact]
    public void LowStats_GiveNoSkills_RatherThanIllegalOnes()
    {
        // Every stat 5..9: no skill level is allowed at all.
        var hires = HireGenerator.Generate(1, Pool(5, 9));
        Assert.All(hires, c => Assert.Empty(c.Skills));
    }

    [Fact]
    public void GeneratedSkill_IsRandom_NotAlwaysTheSame()
    {
        var seen = new HashSet<string>();
        for (int seed = 0; seed < 200; seed++)
            foreach (var c in HireGenerator.Generate(seed, Pool()))
                foreach (var k in c.Skills.Keys) seen.Add(k);
        Assert.True(seen.Count > 10, $"only {seen.Count} distinct skills seen");
    }

    [Fact]
    public void Stats_AreStatic_AfterGeneration()
    {
        // Owner (2026-12-28): no stat growth. Scores are init-only, and levelling or buying skills never touches them.
        Assert.All(typeof(AbilityScores).GetProperties().Where(p => p.CanWrite),
            p => Assert.True(p.SetMethod!.ReturnParameter.GetRequiredCustomModifiers()
                .Contains(typeof(System.Runtime.CompilerServices.IsExternalInit)), $"{p.Name} has a public setter"));

        var hire = HireGenerator.Generate(5, Pool())[0];
        var scoresBefore = hire.Scores;
        var snapshot = scoresBefore.All.ToArray();
        var p = CharacterProgression.NewHire(hire.Skills);
        for (int i = 0; i < 30; i++) p = p.RecordMission(true);
        var draft = new LevelUpDraft(hire.Scores, p, SkillCatalogue.Default);
        foreach (var s in SkillCatalogue.Default.Skills) draft.Take(s.Name);
        draft.Commit();
        Assert.Same(scoresBefore, hire.Scores);
        Assert.Equal(snapshot, hire.Scores.All.ToArray());
    }

    [Fact]
    public void CataloguePool_IsDeterministic()
    {
        var a = HireGenerator.Generate(77, Pool(), 1);
        var b = HireGenerator.Generate(77, Pool(), 1);
        for (int i = 0; i < a.Count; i++)
        {
            Assert.Equal(a[i].Scores, b[i].Scores);
            Assert.Equal(a[i].Skills.OrderBy(k => k.Key), b[i].Skills.OrderBy(k => k.Key));
        }
    }
}

public class PickpocketThieveryTests
{
    [Theory]
    [InlineData("Pickpocketing")]
    [InlineData("Stealth")]
    [InlineData("Lockpicking")]
    public void Pickpocket_OtherSkillsDoNotCount(string skill)
    {
        var agent = new AgentState(false, null, false, null, new Dictionary<string, int> { [skill] = 3 });
        var r = MissionEligibility.Check(agent, "Pickpocket");
        Assert.False(r.IsEligible);
        Assert.Equal("Needs Thievery 1+ (has 0)", r.Reason);
    }

    [Fact]
    public void Pickpocket_UsesThievery() => Assert.Equal("Thievery", MissionEligibility.PickpocketSkill);

    [Fact]
    public void Pickpocket_ThieveryOne_IsEligible()
    {
        var agent = new AgentState(false, null, false, null, new Dictionary<string, int> { ["Thievery"] = 1 });
        Assert.True(MissionEligibility.Check(agent, "Pickpocket").IsEligible);
    }

    [Fact]
    public void Pickpocket_SkillFromProgression_IsEligible()
    {
        var p = CharacterProgression.NewHire(new Dictionary<string, int> { ["Thievery"] = 2 });
        var agent = new AgentState(false, null, false, null, p.SkillLevels);
        Assert.True(MissionEligibility.Check(agent, "Pickpocket").IsEligible);
    }
}
