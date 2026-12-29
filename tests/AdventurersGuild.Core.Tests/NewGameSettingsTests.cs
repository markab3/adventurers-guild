using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

public class NewGameSettingsTests
{
    static readonly NewGameContent Content = WorldFixtures.Content();

    [Fact]
    public void Defaults_AreThreeEnemies_TheDefaultMap_1240Gold_FourRecruits()
    {
        var s = NewGameSettings.Default(Content, 99);
        Assert.Equal(3, s.EnemyGuildCount);
        Assert.Equal("other", s.MapId);   // first map in id order
        Assert.Equal(1240, s.StartingGold);
        Assert.Equal(4, s.StartingRecruits);
        Assert.Equal(99, s.Seed);
        Assert.Empty(s.Problems(Content));
    }

    [Fact]
    public void DefaultWithoutASeed_DrawsARandomNonNegativeSeed()
    {
        var seeds = Enumerable.Range(0, 20).Select(_ => NewGameSettings.Default(Content).Seed).ToList();
        Assert.All(seeds, x => Assert.True(x >= 0));
        Assert.True(seeds.Distinct().Count() > 1);
    }

    [Theory]
    [InlineData(1, 0, 1)]
    [InlineData(5, 10000, 8)]
    [InlineData(3, 1240, 4)]
    public void TheLimitsThemselves_AreValid(int enemies, int gold, int recruits)
    {
        Assert.Empty(new NewGameSettings(enemies, "other", gold, recruits, 1).Problems(Content));
    }

    [Theory]
    [InlineData(0, 1240, 4, "Enemy guilds")]
    [InlineData(6, 1240, 4, "Enemy guilds")]
    [InlineData(3, -1, 4, "Starting gold")]
    [InlineData(3, 10001, 4, "Starting gold")]
    [InlineData(3, 1240, 0, "Starting recruits")]
    [InlineData(3, 1240, 9, "Starting recruits")]
    public void OutOfRange_IsRejected_WithAReason(int enemies, int gold, int recruits, string reason)
    {
        var problems = new NewGameSettings(enemies, "other", gold, recruits, 1).Problems(Content);
        Assert.Contains(problems, p => p.Contains(reason));
    }

    [Fact]
    public void UnknownMap_IsRejected()
    {
        Assert.Contains(new NewGameSettings(3, "nowhere", 1240, 4, 1).Problems(Content), p => p.Contains("Unknown map"));
    }

    [Fact]
    public void MoreEnemiesThanTheMapHasDistrictsFor_IsRejected()
    {
        // "small" has 3 districts: the player and at most 2 enemies fit.
        Assert.Equal(2, NewGameSettings.MaxEnemiesFor(Content, "small"));
        Assert.Empty(new NewGameSettings(2, "small", 1240, 4, 1).Problems(Content));
        Assert.Contains(new NewGameSettings(3, "small", 1240, 4, 1).Problems(Content), p => p.Contains("fit this map"));
    }

    [Fact]
    public void MoreEnemiesThanGuildDefinitions_IsRejected()
    {
        var few = Content with { Guilds = Content.Guilds.Take(3).ToList() };
        Assert.Contains(new NewGameSettings(3, "other", 1240, 4, 1).Problems(few), p => p.Contains("fit this map"));
    }

    [Fact]
    public void StartingCharactersPlusCandidates_MustStayWithinThe54Portraits()
    {
        // The settings range tops out at 6 guilds x 8 recruits = 48; with 3 base + 1 extra candidates that is 52 <= 54.
        Assert.Empty(new NewGameSettings(5, "other", 1240, 8, 1).Problems(Content));
        // A smaller portrait set shows the check: 6 x 8 + 4 = 52 > 50.
        var small = Content with { Pool = Content.Pool with { PortraitCount = 50 } };
        Assert.Contains(new NewGameSettings(5, "other", 1240, 8, 1).Problems(small), p => p.Contains("portraits"));
        Assert.Empty(new NewGameSettings(5, "other", 1240, 7, 1).Problems(small));
    }

    [Fact]
    public void AMaxedGame_ReallyGenerates_WithEveryCharacterAPortrait()
    {
        var g = WorldFixtures.Generate(new NewGameSettings(5, "other", 10000, 8, 123));
        var portraits = g.World.Guilds.SelectMany(x => x.Characters).Select(c => c.PortraitId).ToList();
        Assert.Equal(48, portraits.Count);
        Assert.Equal(48, portraits.Distinct().Count());
        Assert.Empty(g.Hires.Select(h => h.PortraitId).Intersect(portraits));
    }

    [Fact]
    public void Clamped_MovesEveryValueIntoRange_AndKeepsTheSeed()
    {
        var c = new NewGameSettings(99, "nowhere", 99999, 99, 7).Clamped(Content);
        Assert.Equal(new NewGameSettings(5, "other", 10000, 8, 7), c);
        var d = new NewGameSettings(-4, "test", -50, -1, 8).Clamped(Content);
        Assert.Equal(new NewGameSettings(1, "test", 0, 1, 8), d);
        Assert.Empty(c.Problems(Content));
        Assert.Empty(d.Problems(Content));
    }

    [Fact]
    public void Clamped_LimitsEnemiesToTheMap_AndRecruitsToThePortraits()
    {
        Assert.Equal(2, new NewGameSettings(5, "small", 1240, 4, 1).Clamped(Content).EnemyGuildCount);
        var small = Content with { Pool = Content.Pool with { PortraitCount = 40 } };
        var c = new NewGameSettings(5, "other", 1240, 8, 1).Clamped(small);
        Assert.Empty(c.Problems(small));
        Assert.Equal(6, c.StartingRecruits);   // (40 - 4) / 6 guilds
    }

    [Fact]
    public void Clamped_LeavesValidSettingsAlone()
    {
        var s = new NewGameSettings(2, "test", 500, 3, 11);
        Assert.Equal(s, s.Clamped(Content));
    }
}

public class SeedTextTests
{
    [Theory]
    [InlineData("0", 0)]
    [InlineData("42", 42)]
    [InlineData("  1234 ", 1234)]
    [InlineData("007", 7)]
    [InlineData("2147483647", int.MaxValue)]
    public void Digits_ParseAsThatNumber(string text, int expected) => Assert.Equal(expected, SeedText.ToSeed(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_MeansUseTheSeedShown(string? text) => Assert.Null(SeedText.ToSeed(text));

    [Theory]
    [InlineData("dragon")]
    [InlineData("Old City 2026")]
    [InlineData("12abc")]
    [InlineData("-5")]
    [InlineData("2147483648")]    // too big for an int: treated as text
    [InlineData("99999999999999999999")]
    [InlineData("ünïcode ⚔")]
    public void OtherText_IsHashed_SameTextSameNumber_NeverNegative(string text)
    {
        int? a = SeedText.ToSeed(text);
        int? b = SeedText.ToSeed(text);
        Assert.NotNull(a);
        Assert.Equal(a, b);
        Assert.True(a >= 0);
    }

    [Fact]
    public void DifferentWords_GiveDifferentNumbers()
    {
        var words = new[] { "dragon", "Dragon", "dragons", "thief", "guild", "old city", "a", "b" };
        Assert.Equal(words.Length, words.Select(w => SeedText.ToSeed(w)).Distinct().Count());
    }

    [Fact]
    public void LeadingAndTrailingSpaces_AreIgnored() => Assert.Equal(SeedText.ToSeed("dragon"), SeedText.ToSeed("  dragon\t"));

    [Fact]
    public void HashIsFixed_SoSavedSeedsKeepWorking()
    {
        // FNV-1a 32 bit of "a" is 0xE40C292C; masked to 31 bits.
        Assert.Equal(unchecked((int)(0xE40C292Cu & 0x7FFFFFFFu)), SeedText.Hash("a"));
    }

    [Fact]
    public void TypedSeed_GivesTheSameWorldAsTheNumber()
    {
        var byText = WorldFixtures.Generate(WorldFixtures.Settings(SeedText.ToSeed("4711")!.Value));
        var byNumber = WorldFixtures.Generate(WorldFixtures.Settings(4711));
        Assert.Equal(byNumber.World.Player.Characters.Select(c => c.Name), byText.World.Player.Characters.Select(c => c.Name));
    }
}
