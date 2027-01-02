using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

public class CharacterGeneratorTests
{
    // Test-only pool; values are arbitrary and not game data.
    // Portraits 1-18 male, 19-36 female, 37-54 unspecified.
    static readonly PortraitGenderTable Genders = new(
        Enumerable.Range(1, 54).ToDictionary(i => i, i => i <= 18 ? (i % 2 == 0 ? "M" : "M?") : i <= 36 ? (i % 2 == 0 ? "F" : "F?") : "?"));

    static readonly CharacterNamePool Pool = new(
        new[] { "Ann", "Bo", "Cy" }, new[] { "Di", "Ed", "Flo" }, new[] { "Fox", "Gray", "the Hare", "Ivy" })
    { PortraitGenders = Genders };

    static string First(CharacterIdentity c) => c.Name.Split(' ', 2)[0];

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
            Assert.Contains(parts[0], Pool.MaleFirstNames.Concat(Pool.FemaleFirstNames));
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
        // A single portrait (1, male), so the only list in play is the male one.
        var all = from f in Pool.MaleFirstNames from s in Pool.Surnames select f + " " + s;
        var left = "Cy Ivy";
        var used = all.Where(n => n != left).ToList();
        for (int seed = 0; seed < 20; seed++)
            Assert.Equal(left, CharacterGenerator.Create(new Random(seed), Pool, 1, null, used).Name);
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
        Assert.Throws<ArgumentException>(() => CharacterGenerator.Create(rng, new CharacterNamePool(Array.Empty<string>(), new[] { "y" }, new[] { "x" }), 5));
        Assert.Throws<ArgumentException>(() => CharacterGenerator.Create(rng, new CharacterNamePool(new[] { "y" }, Array.Empty<string>(), new[] { "x" }), 5));
        Assert.Throws<ArgumentException>(() => CharacterGenerator.Create(rng, new CharacterNamePool(new[] { "x" }, new[] { "y" }, Array.Empty<string>()), 5));
    }

    [Fact]
    public void NamePool_FromJson_ReadsAllThreeLists_AndRejectsMissingOnes()
    {
        var pool = CharacterNamePool.FromJson("{\"mock\":true,\"maleFirstNames\":[\"A\",\"B\"],\"femaleFirstNames\":[\"C\"],\"surnames\":[\"x\"]}");
        Assert.Equal(new[] { "A", "B" }, pool.MaleFirstNames);
        Assert.Equal(new[] { "C" }, pool.FemaleFirstNames);
        Assert.Equal(new[] { "x" }, pool.Surnames);
        Assert.Null(pool.PortraitGenders);
        Assert.Throws<FormatException>(() => CharacterNamePool.FromJson("{\"maleFirstNames\":[\"A\"],\"surnames\":[\"x\"]}"));            // no female list
        Assert.Throws<FormatException>(() => CharacterNamePool.FromJson("{\"femaleFirstNames\":[\"A\"],\"surnames\":[\"x\"]}"));          // no male list
        Assert.Throws<FormatException>(() => CharacterNamePool.FromJson("{\"firstNames\":[\"A\"],\"maleFirstNames\":[\"A\"],\"femaleFirstNames\":[\"B\"]}")); // no surnames
        Assert.Throws<FormatException>(() => CharacterNamePool.FromJson("{\"firstNames\":[\"A\"],\"surnames\":[\"x\"]}"));                // the old single list is gone
        Assert.Throws<ArgumentException>(() => CharacterNamePool.FromJson("{\"maleFirstNames\":[],\"femaleFirstNames\":[\"B\"],\"surnames\":[\"x\"]}"));
        Assert.Throws<ArgumentException>(() => CharacterNamePool.FromJson("{\"maleFirstNames\":[\"A\"],\"femaleFirstNames\":[],\"surnames\":[\"x\"]}"));
    }

    // ---- Names match the portrait's gender (owner statement 2027-01-01) ----

    [Fact]
    public void FirstName_MatchesThePortraitsGender_OverManySeeds()
    {
        int male = 0, female = 0;
        for (int seed = 0; seed < 100; seed++)
            foreach (var c in Make(seed, Portraits))
            {
                var g = Genders.Of(c.PortraitId);
                Assert.Equal(g, c.Gender);
                if (g == CharacterGender.Male) { Assert.Contains(First(c), Pool.MaleFirstNames); male++; }
                else if (g == CharacterGender.Female) { Assert.Contains(First(c), Pool.FemaleFirstNames); female++; }
            }
        Assert.True(male > 0 && female > 0);
    }

    [Fact]
    public void UnsureValues_CountAsMaleAndFemale_AndQuestionMarkIsUnspecified()
    {
        Assert.Equal(CharacterGender.Male, Genders.Of(1));          // M?
        Assert.Equal(CharacterGender.Male, Genders.Of(2));          // M
        Assert.Equal(CharacterGender.Female, Genders.Of(19));       // F?
        Assert.Equal(CharacterGender.Female, Genders.Of(20));       // F
        Assert.Equal(CharacterGender.Unspecified, Genders.Of(40));  // ?
        Assert.Equal(CharacterGender.Unspecified, Genders.Of(999)); // not in the table
        Assert.Equal("M?", Genders.RawValue(1));
    }

    [Fact]
    public void UnspecifiedPortraits_GetNamesFromEitherList_AcrossSeeds()
    {
        var firsts = new List<string>();
        for (int seed = 0; seed < 200; seed++)
        {
            // Only portrait 40 (unspecified) is free.
            var c = CharacterGenerator.Create(new Random(seed), Pool, Portraits, Enumerable.Range(1, Portraits).Where(i => i != 40));
            Assert.Equal(40, c.PortraitId);
            Assert.Equal(CharacterGender.Unspecified, c.Gender);
            Assert.Contains(First(c), Pool.MaleFirstNames.Concat(Pool.FemaleFirstNames));
            firsts.Add(First(c));
        }
        Assert.Contains(firsts, f => Pool.MaleFirstNames.Contains(f));
        Assert.Contains(firsts, f => Pool.FemaleFirstNames.Contains(f));
    }

    [Fact]
    public void NoTable_EveryPortraitIsUnspecified()
    {
        var bare = Pool with { PortraitGenders = null };
        Assert.Equal(CharacterGender.Unspecified, bare.GenderOf(1));
        Assert.Equal(CharacterGender.Unspecified, CharacterGenerator.Create(new Random(1), bare, Portraits).Gender);
    }

    [Fact]
    public void GenderedPortraitsStillDoNotRepeat_WhenTheirNameListIsSmall()
    {
        // 54 characters in a row take 54 distinct portraits even though the name lists hold only 3 each.
        for (int seed = 0; seed < 20; seed++)
            Assert.Equal(Portraits, Make(seed, Portraits).Select(c => c.PortraitId).Distinct().Count());
    }

    [Fact]
    public void AllPortraitsUsed_AllowsRepeats_AndStillMatchesGender()
    {
        var all = Enumerable.Range(1, Portraits).ToList();
        foreach (var c in Make(9, 120, Portraits, all))
            if (c.Gender == CharacterGender.Male) Assert.Contains(First(c), Pool.MaleFirstNames);
            else if (c.Gender == CharacterGender.Female) Assert.Contains(First(c), Pool.FemaleFirstNames);
    }

    [Fact]
    public void PortraitGenderTable_FromJson_ReadsValues_AndRejectsBadOnes()
    {
        var t = PortraitGenderTable.FromJson("{\"note\":\"n\",\"gender\":{\"1\":\"M\",\"2\":\"F?\",\"3\":\"?\"}}");
        Assert.Equal(CharacterGender.Male, t.Of(1));
        Assert.Equal(CharacterGender.Female, t.Of(2));
        Assert.Equal(CharacterGender.Unspecified, t.Of(3));
        Assert.Throws<FormatException>(() => PortraitGenderTable.FromJson("{\"note\":\"n\"}"));
        Assert.Throws<FormatException>(() => PortraitGenderTable.FromJson("{\"gender\":{\"1\":\"X\"}}"));
        Assert.Throws<FormatException>(() => PortraitGenderTable.FromJson("{\"gender\":{\"one\":\"M\"}}"));
        Assert.Throws<FormatException>(() => PortraitGenderTable.FromJson("{\"gender\":{\"1\":5}}"));
    }
}

/// <summary>The shipped data files: game/data/mock_character_names.json and game/data/portrait_gender.json.</summary>
public class CharacterDataFileTests
{
    static string Read(string rel) => File.ReadAllText(CityMapDataTests.FindUp(rel));

    static CharacterNamePool Real() => CharacterNamePool.FromJson(Read("game/data/mock_character_names.json"), Read("game/data/portrait_gender.json"));

    [Fact]
    public void NamesFile_HasAtLeast40OfEachGender_NoDuplicatesAnywhere_AndIsMockLabelled()
    {
        var pool = Real();
        Assert.True(pool.MaleFirstNames.Count >= 40);
        Assert.True(pool.FemaleFirstNames.Count >= 40);
        var all = pool.MaleFirstNames.Concat(pool.FemaleFirstNames).ToList();
        Assert.Equal(all.Count, all.Distinct().Count());               // none repeated within or across the two lists
        Assert.Empty(pool.MaleFirstNames.Intersect(pool.FemaleFirstNames));
        Assert.Equal(pool.Surnames.Count, pool.Surnames.Distinct().Count());
        using var doc = JsonDocument.Parse(Read("game/data/mock_character_names.json"));
        Assert.True(doc.RootElement.GetProperty("mock").GetBoolean());
        Assert.Contains("MOCK", doc.RootElement.GetProperty("note").GetString());
        Assert.False(doc.RootElement.TryGetProperty("firstNames", out _));
    }

    [Fact]
    public void PortraitGenderFile_HasAll54Ids_WithValidValues_AndTheOwnerStatedMaleSets()
    {
        using var doc = JsonDocument.Parse(Read("game/data/portrait_gender.json"));
        var map = doc.RootElement.GetProperty("gender");
        Assert.True(doc.RootElement.TryGetProperty("note", out _));
        Assert.Equal(54, map.EnumerateObject().Count());
        for (int id = 1; id <= 54; id++)
        {
            Assert.True(map.TryGetProperty(id.ToString(), out var v), $"portrait {id} missing");
            Assert.True(PortraitGenderTable.IsValidValue(v.GetString()), $"portrait {id}: {v}");
        }
        // Owner, 2026-12-28: the ChatGPT sets (28-36 and 46-54) are all male.
        foreach (int id in Enumerable.Range(28, 9).Concat(Enumerable.Range(46, 9)))
            Assert.Equal("M", map.GetProperty(id.ToString()).GetString());
    }

    [Fact]
    public void EveryGeneratedCharacter_HasANameFromTheListMatchingItsPortrait_TableDrivenFromTheData()
    {
        var pool = Real();
        var raw = JsonDocument.Parse(Read("game/data/portrait_gender.json")).RootElement.GetProperty("gender");
        var expected = Enumerable.Range(1, 54).ToDictionary(i => i, i => raw.GetProperty(i.ToString()).GetString()!);
        var seenUnspecifiedLists = new HashSet<string>();
        for (int seed = 0; seed < 150; seed++)
        {
            var rng = new Random(seed);
            var taken = new List<int>();
            var takenNames = new List<string>();
            for (int n = 0; n < 60; n++)   // past 54, so repeats are covered too
            {
                var c = CharacterGenerator.Create(rng, pool, 54, taken, takenNames);
                taken.Add(c.PortraitId); takenNames.Add(c.Name);
                string first = c.Name.Split(' ', 2)[0];
                switch (expected[c.PortraitId])
                {
                    case "M": case "M?": Assert.Contains(first, pool.MaleFirstNames); Assert.Equal(CharacterGender.Male, c.Gender); break;
                    case "F": case "F?": Assert.Contains(first, pool.FemaleFirstNames); Assert.Equal(CharacterGender.Female, c.Gender); break;
                    default:
                        Assert.Equal(CharacterGender.Unspecified, c.Gender);
                        seenUnspecifiedLists.Add(pool.MaleFirstNames.Contains(first) ? "male" : pool.FemaleFirstNames.Contains(first) ? "female" : "neither");
                        break;
                }
            }
        }
        Assert.Equal(new[] { "female", "male" }, seenUnspecifiedLists.OrderBy(s => s).ToArray());
    }

    [Fact]
    public void SameSeed_SameCharactersWithTheRealData()
    {
        var pool = Real();
        List<CharacterIdentity> Run(int seed) { var r = new Random(seed); var t = new List<int>(); return Enumerable.Range(0, 30).Select(_ => { var c = CharacterGenerator.Create(r, pool, 54, t); t.Add(c.PortraitId); return c; }).ToList(); }
        Assert.Equal(Run(7).Select(c => (c.Name, c.PortraitId, c.Gender)), Run(7).Select(c => (c.Name, c.PortraitId, c.Gender)));
    }
}
