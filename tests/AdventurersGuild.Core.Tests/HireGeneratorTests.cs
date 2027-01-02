using System;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

public class HireGeneratorTests
{
    // Test-only pool; values are arbitrary and not game data.
    static readonly HirePool Pool = new(
        Names: new CharacterNamePool(new[] { "A", "B", "C", "D" }, new[] { "E", "F", "G" }, new[] { "x", "y", "z" }, TestGenders.Alternating),
        Roles: new[] { "R1", "R2" },
        Skills: new[] { "S1", "S2", "S3", "S4" },
        StatMin: 5, StatMax: 9,
        SkillCountMin: 1, SkillCountMax: 3,
        SkillLevelMin: 1, SkillLevelMax: 3,
        FeeMin: 30, FeeMax: 40,
        PortraitCount: 6);

    [Fact]
    public void SameSeed_SameCandidates()
    {
        var a = HireGenerator.Generate(42, Pool, 2);
        var b = HireGenerator.Generate(42, Pool, 2);
        Assert.Equal(a.Count, b.Count);
        for (int i = 0; i < a.Count; i++)
        {
            Assert.Equal(a[i].Name, b[i].Name);
            Assert.Equal(a[i].Role, b[i].Role);
            Assert.Equal(a[i].Scores, b[i].Scores);
            Assert.Equal(a[i].Wage, b[i].Wage);
            Assert.Equal(a[i].Fee, b[i].Fee);
            Assert.Equal(a[i].Source, b[i].Source);
            Assert.Equal(a[i].PortraitId, b[i].PortraitId);
            Assert.Equal(a[i].Skills.OrderBy(k => k.Key), b[i].Skills.OrderBy(k => k.Key));
        }
    }

    [Fact]
    public void DifferentSeeds_GiveDifferentCandidates()
    {
        var seen = Enumerable.Range(0, 20)
            .Select(s => string.Join("|", HireGenerator.Generate(s, Pool).Select(c => c.Name + c.Scores)))
            .Distinct().Count();
        Assert.True(seen > 1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(7)]
    public void AlwaysThreeBaseCandidates_PlusExtras(int extra)
    {
        var list = HireGenerator.Generate(1, Pool, extra, "Slums");
        Assert.Equal(HireGenerator.BaseCandidateCount + extra, list.Count);
        Assert.Equal(3, list.Count(c => c.Source == "City"));
        Assert.Equal(extra, list.Count(c => c.Source == "Slums"));
        Assert.All(list.Take(3), c => Assert.Equal("City", c.Source));
    }

    [Fact]
    public void BaseCount_IsThree() => Assert.Equal(3, HireGenerator.BaseCandidateCount);

    [Fact]
    public void ExtrasDoNotChangeTheBaseCandidates()
    {
        var plain = HireGenerator.Generate(9, Pool, 0);
        var more = HireGenerator.Generate(9, Pool, 2);
        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(plain[i].Name, more[i].Name);
            Assert.Equal(plain[i].Scores, more[i].Scores);
        }
    }

    [Fact]
    public void ValuesStayInsidePoolRanges()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            foreach (var c in HireGenerator.Generate(seed, Pool, 3))
            {
                Assert.All(c.Scores.All, s => Assert.InRange(s.Value, 5, 9));
                Assert.Equal(20, c.Wage);   // a new recruit is level 1: 20 gold a month (WagePolicy)
                Assert.InRange(c.Fee, 30, 40);
                Assert.InRange(c.Skills.Count, 1, 3);
                Assert.All(c.Skills.Values, v => Assert.InRange(v, 1, 3));
                Assert.Contains(c.Name.Split(' ')[0], Pool.Names.MaleFirstNames.Concat(Pool.Names.FemaleFirstNames));
                Assert.Contains(c.Name.Split(' ')[1], Pool.Names.Surnames);
                Assert.Contains(c.Role, Pool.Roles);
                Assert.InRange(c.PortraitId, 1, 6);
            }
        }
    }

    [Fact]
    public void NamesDoNotRepeatWhileThePoolLasts()
    {
        var list = HireGenerator.Generate(3, Pool, 3); // 6 candidates, 21 name combinations
        Assert.Equal(list.Count, list.Select(c => c.Name).Distinct().Count());
    }

    [Fact]
    public void PortraitsDoNotRepeatWhileUnusedOnesRemain_AndAvoidTheRoster()
    {
        for (int seed = 0; seed < 30; seed++)
        {
            var list = HireGenerator.Generate(seed, Pool, 1, usedPortraits: new[] { 1, 2 }); // 4 candidates, 4 free of 6
            var ids = list.Select(c => c.PortraitId).ToList();
            Assert.Equal(4, ids.Distinct().Count());
            Assert.DoesNotContain(1, ids);
            Assert.DoesNotContain(2, ids);
        }
    }

    [Fact]
    public void SmallNamePool_StillProducesCandidates()
    {
        var tiny = Pool with { Names = new CharacterNamePool(new[] { "Only" }, new[] { "Lone" }, new[] { "One" }, TestGenders.Alternating) };
        var list = HireGenerator.Generate(3, tiny, 1);
        Assert.Equal(4, list.Count);
    }

    [Fact]
    public void NegativeExtras_Throw() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => HireGenerator.Generate(1, Pool, -1));

    [Fact]
    public void BadPool_Throws()
    {
        Assert.Throws<ArgumentException>(() => HireGenerator.Generate(1, Pool with { Names = new CharacterNamePool(Array.Empty<string>(), new[] { "y" }, new[] { "x" }, TestGenders.Alternating) }));
        Assert.Throws<ArgumentException>(() => HireGenerator.Generate(1, Pool with { StatMin = 10, StatMax = 5 }));
        Assert.Throws<ArgumentException>(() => HireGenerator.Generate(1, Pool with { SkillCountMax = 9 }));
    }

    [Fact]
    public void AbilityScores_ListSixInOrder()
    {
        var s = new AbilityScores(1, 2, 3, 4, 5, 6);
        Assert.Equal(new[] { "STR", "DEX", "CON", "INT", "WIS", "CHA" }, s.All.Select(x => x.Label));
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, s.All.Select(x => x.Value));
    }
}
