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
    // Portraits 1-18 male, 19-54 female.
    static readonly PortraitGenderTable Genders = new(
        Enumerable.Range(1, 54).ToDictionary(i => i, i => i <= 18 ? "M" : "F"));

    static readonly CharacterNamePool Pool = new(
        new[] { "Ann", "Bo", "Cy" }, new[] { "Di", "Ed", "Flo" }, new[] { "Fox", "Gray", "the Hare", "Ivy" }, Genders);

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
        Assert.Throws<ArgumentException>(() => CharacterGenerator.Create(rng, new CharacterNamePool(Array.Empty<string>(), new[] { "y" }, new[] { "x" }, Genders), 5));
        Assert.Throws<ArgumentException>(() => CharacterGenerator.Create(rng, new CharacterNamePool(new[] { "y" }, Array.Empty<string>(), new[] { "x" }, Genders), 5));
        Assert.Throws<ArgumentException>(() => CharacterGenerator.Create(rng, new CharacterNamePool(new[] { "x" }, new[] { "y" }, Array.Empty<string>(), Genders), 5));
    }

    const string G = "{\"gender\":{\"1\":\"M\"}}";

    [Fact]
    public void NamePool_FromJson_ReadsAllThreeLists_AndRejectsMissingOnes()
    {
        var pool = CharacterNamePool.FromJson("{\"mock\":true,\"maleFirstNames\":[\"A\",\"B\"],\"femaleFirstNames\":[\"C\"],\"surnames\":[\"x\"]}", G);
        Assert.Equal(new[] { "A", "B" }, pool.MaleFirstNames);
        Assert.Equal(new[] { "C" }, pool.FemaleFirstNames);
        Assert.Equal(new[] { "x" }, pool.Surnames);
        Assert.Equal(CharacterGender.Male, pool.GenderOf(1));
        Assert.Throws<FormatException>(() => CharacterNamePool.FromJson("{\"maleFirstNames\":[\"A\"],\"femaleFirstNames\":[\"B\"],\"surnames\":[\"x\"]}", "{}"));   // no gender table
        Assert.Throws<FormatException>(() => CharacterNamePool.FromJson("{\"maleFirstNames\":[\"A\"],\"surnames\":[\"x\"]}", G));            // no female list
        Assert.Throws<FormatException>(() => CharacterNamePool.FromJson("{\"femaleFirstNames\":[\"A\"],\"surnames\":[\"x\"]}", G));          // no male list
        Assert.Throws<FormatException>(() => CharacterNamePool.FromJson("{\"firstNames\":[\"A\"],\"maleFirstNames\":[\"A\"],\"femaleFirstNames\":[\"B\"]}", G)); // no surnames
        Assert.Throws<FormatException>(() => CharacterNamePool.FromJson("{\"firstNames\":[\"A\"],\"surnames\":[\"x\"]}", G));                // the old single list is gone
        Assert.Throws<ArgumentException>(() => CharacterNamePool.FromJson("{\"maleFirstNames\":[],\"femaleFirstNames\":[\"B\"],\"surnames\":[\"x\"]}", G));
        Assert.Throws<ArgumentException>(() => CharacterNamePool.FromJson("{\"maleFirstNames\":[\"A\"],\"femaleFirstNames\":[],\"surnames\":[\"x\"]}", G));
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
    public void GenderOf_FollowsTheTable_AndAMissingPortraitIsAnError()
    {
        Assert.Equal(CharacterGender.Male, Genders.Of(1));
        Assert.Equal(CharacterGender.Male, Genders.Of(18));
        Assert.Equal(CharacterGender.Female, Genders.Of(19));
        Assert.Equal(CharacterGender.Female, Genders.Of(54));
        Assert.Equal(CharacterGender.Female, Pool.GenderOf(54));
        Assert.Throws<ArgumentException>(() => Genders.Of(999));
        Assert.Throws<ArgumentException>(() => CharacterGenerator.Create(new Random(1), Pool, 60, Enumerable.Range(1, 54)));   // only 55..60 are free, and they have no gender
    }

    [Fact]
    public void PoolWithoutAGenderTable_IsRejected() =>
        Assert.Throws<ArgumentException>(() => CharacterGenerator.Create(new Random(1), Pool with { PortraitGenders = null! }, Portraits));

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
        var t = PortraitGenderTable.FromJson("{\"note\":\"n\",\"gender\":{\"1\":\"M\",\"2\":\"F\"}}");
        Assert.Equal(CharacterGender.Male, t.Of(1));
        Assert.Equal(CharacterGender.Female, t.Of(2));
        Assert.Throws<FormatException>(() => PortraitGenderTable.FromJson("{\"note\":\"n\"}"));
        Assert.Throws<FormatException>(() => PortraitGenderTable.FromJson("{\"gender\":{\"1\":\"X\"}}"));
        Assert.Throws<FormatException>(() => PortraitGenderTable.FromJson("{\"gender\":{\"1\":\"?\"}}"));
        Assert.Throws<FormatException>(() => PortraitGenderTable.FromJson("{\"gender\":{\"1\":\"M?\"}}"));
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
    public void PortraitGenderFile_HasAll54Ids_1To27Female_28To54Male_EverySetOfNineUniform()
    {
        using var doc = JsonDocument.Parse(Read("game/data/portrait_gender.json"));
        var map = doc.RootElement.GetProperty("gender");
        Assert.True(doc.RootElement.TryGetProperty("note", out _));
        Assert.Equal(54, map.EnumerateObject().Count());
        string G(int id) { Assert.True(map.TryGetProperty(id.ToString(), out var v), $"portrait {id} missing"); return v.GetString()!; }
        for (int id = 1; id <= 54; id++) Assert.True(PortraitGenderTable.IsValidValue(G(id)), $"portrait {id}: {G(id)}");   // only M or F
        // Owner, 2027-01-01: every set of 9 is entirely male or female; ChatGPT sets (4, 6) and the Gemini dagger set 5 male;
        // Gemini sets 1, 2 and the dagger set 3 female (which dagger set is which: concierge, owner to confirm).
        for (int id = 1; id <= 27; id++) Assert.Equal("F", G(id));
        for (int id = 28; id <= 54; id++) Assert.Equal("M", G(id));
        for (int set = 0; set < 6; set++)
            Assert.Single(Enumerable.Range(set * 9 + 1, 9).Select(G).Distinct());
    }

    [Fact]
    public void EveryGeneratedCharacter_HasANameFromTheListMatchingItsPortrait_TableDrivenFromTheData()
    {
        var pool = Real();
        var raw = JsonDocument.Parse(Read("game/data/portrait_gender.json")).RootElement.GetProperty("gender");
        var expected = Enumerable.Range(1, 54).ToDictionary(i => i, i => raw.GetProperty(i.ToString()).GetString()!);
        int male = 0, female = 0;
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
                if (expected[c.PortraitId] == "M") { Assert.Contains(first, pool.MaleFirstNames); Assert.Equal(CharacterGender.Male, c.Gender); male++; }
                else { Assert.Contains(first, pool.FemaleFirstNames); Assert.Equal(CharacterGender.Female, c.Gender); female++; }
            }
        }
        Assert.True(male > 0 && female > 0);
    }

    [Fact]
    public void SameSeed_SameCharactersWithTheRealData()
    {
        var pool = Real();
        List<CharacterIdentity> Run(int seed) { var r = new Random(seed); var t = new List<int>(); return Enumerable.Range(0, 30).Select(_ => { var c = CharacterGenerator.Create(r, pool, 54, t); t.Add(c.PortraitId); return c; }).ToList(); }
        Assert.Equal(Run(7).Select(c => (c.Name, c.PortraitId, c.Gender)), Run(7).Select(c => (c.Name, c.PortraitId, c.Gender)));
    }
}

/// <summary>Test-only portrait genders: odd portrait ids male, even female (ids 1 to 54). Not game data.</summary>
internal static class TestGenders
{
    public static readonly PortraitGenderTable Alternating = new(Enumerable.Range(1, 54).ToDictionary(i => i, i => i % 2 == 1 ? "M" : "F"));
}
