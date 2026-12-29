using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

public class CharacterGeneratorTests
{
    // Test-only pool; values are arbitrary and not game data.
    static readonly CharacterNamePool Pool = new(
        new[] { "Ann", "Bo", "Cy", "Di", "Ed" }, new[] { "Fox", "Gray", "the Hare", "Ivy" });

    const int Portraits = 54;

    /// <summary>Creates n characters in a row, each avoiding those before it, like the roster does.</summary>
    static List<CharacterIdentity> Make(int seed, int n, int portraits = Portraits, IEnumerable<int>? used = null)
    {
        var rng = new Random(seed);
        var taken = used == null ? new List<int>() : used.ToList();
        var result = new List<CharacterIdentity>();
        for (int i = 0; i < n; i++)
        {
            var c = CharacterGenerator.Create(rng, Pool, portraits, taken);
            taken.Add(c.PortraitId);
            result.Add(c);
        }
        return result;
    }

    [Fact]
    public void SameSeed_SameResult() => Assert.Equal(Make(42, 20), Make(42, 20));

    [Fact]
    public void DifferentSeeds_GiveDifferentResults()
    {
        int distinct = Enumerable.Range(0, 20).Select(s => string.Join("|", Make(s, 3))).Distinct().Count();
        Assert.True(distinct > 1);
    }

    [Fact]
    public void PortraitIdAlwaysInRange_AndNameFromThePool()
    {
        foreach (var c in Make(1, 300))
        {
            Assert.InRange(c.PortraitId, 1, Portraits);
            var parts = c.Name.Split(' ', 2);
            Assert.Contains(parts[0], Pool.FirstNames);
            Assert.Contains(parts[1], Pool.Surnames);
        }
    }

    [Fact]
    public void NoPortraitRepeats_WhileUnusedOnesRemain()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var ids = Make(seed, Portraits).Select(c => c.PortraitId).ToList();
            Assert.Equal(Portraits, ids.Distinct().Count());
        }
    }

    [Fact]
    public void UsedPortraitsAreAvoided()
    {
        var used = Enumerable.Range(1, 50).ToList(); // 4 free: 51..54
        for (int seed = 0; seed < 30; seed++)
        {
            var c = CharacterGenerator.Create(new Random(seed), Pool, Portraits, used);
            Assert.InRange(c.PortraitId, 51, 54);
        }
    }

    [Fact]
    public void RepeatsAreAllowed_OnceEveryPortraitIsUsed()
    {
        var all = Enumerable.Range(1, Portraits).ToList();
        var ids = Make(5, 200, Portraits, all).Select(c => c.PortraitId).ToList();
        Assert.All(ids, id => Assert.InRange(id, 1, Portraits));
        Assert.True(ids.Distinct().Count() < ids.Count, "more characters than portraits must repeat");
        // Beyond the 54th character in one sequence, repeats happen too.
        Assert.True(Make(5, Portraits + 10).Select(c => c.PortraitId).Distinct().Count() < Portraits + 10);
    }

    [Fact]
    public void SinglePortrait_AlwaysIdOne()
    {
        Assert.All(Make(3, 5, 1), c => Assert.Equal(1, c.PortraitId));
    }

    [Fact]
    public void UsedNamesAreAvoided_WhenPossible()
    {
        var all = from f in Pool.FirstNames from s in Pool.Surnames select f + " " + s;
        var left = "Ed Ivy";
        var used = all.Where(n => n != left).ToList();
        for (int seed = 0; seed < 20; seed++)
            Assert.Equal(left, CharacterGenerator.Create(new Random(seed), Pool, Portraits, null, used).Name);
    }

    [Fact]
    public void UsedCollectionsAreNotChanged()
    {
        var used = new List<int> { 1, 2, 3 };
        CharacterGenerator.Create(new Random(1), Pool, Portraits, used);
        Assert.Equal(new[] { 1, 2, 3 }, used);
    }

    [Fact]
    public void BadInput_Throws()
    {
        var rng = new Random(1);
        Assert.Throws<ArgumentOutOfRangeException>(() => CharacterGenerator.Create(rng, Pool, 0));
        Assert.Throws<ArgumentException>(() => CharacterGenerator.Create(rng, new CharacterNamePool(Array.Empty<string>(), new[] { "x" }), 5));
        Assert.Throws<ArgumentException>(() => CharacterGenerator.Create(rng, new CharacterNamePool(new[] { "x" }, Array.Empty<string>()), 5));
    }

    [Fact]
    public void NamePool_FromJson_ReadsBothLists_AndRejectsMissingOnes()
    {
        var pool = CharacterNamePool.FromJson("{\"mock\":true,\"firstNames\":[\"A\",\"B\"],\"surnames\":[\"x\"]}");
        Assert.Equal(new[] { "A", "B" }, pool.FirstNames);
        Assert.Equal(new[] { "x" }, pool.Surnames);
        Assert.Throws<FormatException>(() => CharacterNamePool.FromJson("{\"firstNames\":[\"A\"]}"));
        Assert.Throws<ArgumentException>(() => CharacterNamePool.FromJson("{\"firstNames\":[],\"surnames\":[\"x\"]}"));
    }
}
