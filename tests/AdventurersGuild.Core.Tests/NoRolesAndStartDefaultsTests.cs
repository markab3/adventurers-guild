using System.Reflection;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// Owner statements of 2027-01-01 ( docs/features/new-game.md and characters.md): the New Game starts with 2 characters
/// (one with Gather Information) and 160 gold, and characters have no role.
/// </summary>
public class NoRolesAndStartDefaultsTests
{
    static NewGameContent Shipped() => PlannerFixtures.ShippedContent();

    [Fact]
    public void TheDefaults_AreTwoRecruitsAnd160Gold()
    {
        Assert.Equal(160, NewGameSettings.DefaultStartingGold);
        Assert.Equal(2, NewGameSettings.DefaultStartingRecruits);
        var s = NewGameSettings.Default(Shipped(), 5);
        Assert.Equal((160, 2), (s.StartingGold, s.StartingRecruits));
        Assert.Empty(s.Problems(Shipped()));
        // The ranges did not move.
        Assert.Equal((1, 8), (NewGameSettings.MinStartingRecruits, NewGameSettings.MaxStartingRecruits));
        Assert.Equal((0, 10000), (NewGameSettings.MinStartingGold, NewGameSettings.MaxStartingGold));
    }

    [Fact]
    public void ADefaultNewGame_GivesThePlayerAndEveryRival_TwoCharactersAnd160Gold()
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            var g = new NewGameGenerator(NewGameSettings.Default(Shipped(), seed), Shipped()).Generate();
            Assert.Equal(4, g.World.Guilds.Count);
            foreach (var guild in g.World.Guilds)
            {
                Assert.Equal(160, guild.State!.Gold);
                Assert.Equal(2, guild.Characters.Count);
            }
            Assert.Contains(g.World.Player.Characters, c => c.Agent.SkillLevel(NewGameGenerator.RequiredStartingSkill) >= 1);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void OneStartingCharacterAlwaysHasGatherInformation_OverManySeeds(int recruits)
    {
        var content = Shipped();
        for (int seed = 1; seed <= 300; seed++)
        {
            var g = new NewGameGenerator(new NewGameSettings(3, content.Maps.DefaultMapId, NewGameSettings.DefaultStartingGold, recruits, seed), content).Generate();
            Assert.Equal(recruits, g.World.Player.Characters.Count);
            Assert.Contains(g.World.Player.Characters, c => c.Agent.SkillLevel(NewGameGenerator.RequiredStartingSkill) >= 1);
        }
    }

    [Fact]
    public void TwoLevelOneCharacters_CostLessPerMonthThanTheHeadquartersPays()
    {
        // Observation in the docs, not a rule: 2 x 20 = 40 a month of wages against the headquarters' 80.
        var g = new NewGameGenerator(NewGameSettings.Default(Shipped(), 3), Shipped()).Generate();
        Assert.Equal(40, g.World.Player.State!.TotalMonthlyWages);
    }

    [Theory]
    [InlineData(typeof(GuildMember))]
    [InlineData(typeof(HireCandidate))]
    [InlineData(typeof(HirePool))]
    [InlineData(typeof(VisibleCharacter))]
    [InlineData(typeof(CharacterIdentity))]
    public void NoCharacterType_HasAMemberNamedRole(System.Type type)
    {
        var members = type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
        Assert.DoesNotContain(members, m => m.Name.Contains("Role", System.StringComparison.OrdinalIgnoreCase));
        foreach (var ctor in type.GetConstructors())
            Assert.DoesNotContain(ctor.GetParameters(), p => p.Name!.Contains("role", System.StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void GeneratedCharactersAndCandidates_CarryNoRoleText()
    {
        var g = new NewGameGenerator(NewGameSettings.Default(Shipped(), 9), Shipped()).Generate();
        var hires = HireGenerator.Generate(4, Shipped().Pool, 2);
        Assert.Equal(5, hires.Count);
        // A candidate's public surface is its plain data; the only strings are the name and the source.
        Assert.All(typeof(HireCandidate).GetProperties(), p => Assert.NotEqual("Role", p.Name));
        Assert.All(g.World.Guilds.SelectMany(x => x.Characters), c => Assert.False(string.IsNullOrWhiteSpace(c.Name)));
    }
}
