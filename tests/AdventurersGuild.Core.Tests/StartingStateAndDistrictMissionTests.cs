using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>Infamy on the guild state (owner 2026-12-30: starts at 0; the cap is 10, owner 2026-12-30: "Infamy cap at 10.").</summary>
public class InfamyTests
{
    [Fact]
    public void ANewGuild_StartsAtZeroInfamy() => Assert.Equal(0, new GuildState(100).Infamy);

    [Fact]
    public void ANewGame_StartsAtZeroInfamy_ForEverySeed()
    {
        for (int seed = 1; seed <= 40; seed++)
            Assert.Equal(0, WorldFixtures.NewWorld(seed).Player.State!.Infamy);
    }

    [Fact]
    public void ChangeInfamy_RaisesAndLowers_AndRaisesChanged()
    {
        var g = new GuildState(0);
        int changed = 0;
        g.Changed += () => changed++;
        Assert.Equal(2, g.ChangeInfamy(2));
        Assert.Equal(1, g.ChangeInfamy(-1));
        Assert.Equal(1, g.Infamy);
        Assert.Equal(2, changed);
    }

    [Fact]
    public void ChangeInfamy_IsClampedToTheScale_WithoutAChangedEventWhenNothingMoves()
    {
        var g = new GuildState(0);
        int changed = 0;
        g.Changed += () => changed++;
        Assert.Equal(0, g.ChangeInfamy(-5));
        Assert.Equal(0, changed);
        Assert.Equal(GuildState.InfamyMax, g.ChangeInfamy(int.MaxValue));
        Assert.Equal(10, GuildState.InfamyMax);
        Assert.Equal(GuildState.InfamyMax, g.ChangeInfamy(1));
        Assert.Equal(1, changed);
        Assert.Equal(0, g.ChangeInfamy(int.MinValue));
    }
}

/// <summary>The starting characters of every guild include Gather Information (owner 2026-12-30).</summary>
public class StartingGatherInformationTests
{
    const string Skill = NewGameGenerator.RequiredStartingSkill;

    static IEnumerable<GuildRecord> Guilds(NewGame g) => g.World.Guilds;

    [Fact]
    public void ThePlayersGuild_AlwaysStartsWithGatherInformation_OverManySeedsAndRecruitCounts()
    {
        for (int recruits = 1; recruits <= 8; recruits++)
            for (int seed = 1; seed <= 150; seed++)
            {
                var g = WorldFixtures.Generate(new NewGameSettings(3, "test", 1240, recruits, seed));
                var player = g.World.Player;
                Assert.Equal(recruits, player.Characters.Count);
                Assert.Contains(player.Characters, c => c.Agent.SkillLevel(Skill) == 1);
            }
    }

    [Fact]
    public void EveryGuild_StartsTheSameWay()
    {
        for (int seed = 1; seed <= 100; seed++)
        {
            var g = WorldFixtures.Generate(new NewGameSettings(5, "other", 1240, 4, seed));
            foreach (var guild in Guilds(g))
                Assert.Contains(guild.Characters, c => c.Agent.SkillLevel(Skill) == 1);
        }
    }

    [Fact]
    public void EveryStartingCharacter_IsLegal_Level1_WithZeroCounts_AndOneSkill()
    {
        var cat = SkillCatalogue.Default;
        for (int seed = 1; seed <= 100; seed++)
        {
            var g = WorldFixtures.Generate(new NewGameSettings(3, "test", 1240, 1 + seed % 8, seed));
            foreach (var c in Guilds(g).SelectMany(x => x.Characters))
            {
                var p = c.Agent.Progress;
                Assert.Equal(1, p.Level);
                Assert.Equal(0, p.MissionsAttempted);
                Assert.Equal(0, p.MissionsSucceeded);
                Assert.Equal(0, p.ExperienceSinceLevelUp);
                Assert.Equal(0, p.PendingLevelUps);
                Assert.Single(p.SkillLevels);
                Assert.True(SkillRules.HoldsOnlyAllowedSkills(c.Scores, p, cat), $"{c.Id} seed {seed}");
                foreach (var s in c.Scores.All) Assert.InRange(s.Value, 7, 17);
            }
        }
    }

    [Fact]
    public void GatherInformationLevel1_NeedsCha10_EvenForTheCharacterGivenIt()
    {
        for (int seed = 1; seed <= 200; seed++)
        {
            var g = WorldFixtures.Generate(new NewGameSettings(2, "test", 1240, 3, seed));
            foreach (var guild in Guilds(g))
                foreach (var c in guild.Characters.Where(c => c.Agent.SkillLevel(Skill) > 0))
                    Assert.True(c.Scores.Cha >= 10, $"{c.Id} seed {seed} has Cha {c.Scores.Cha}");
        }
    }

    [Fact]
    public void WhenNobodyRollsTheSkill_TheHighestChaCharacterGetsIt_AsTheirOnlySkill()
    {
        // Find guilds whose raw (pre-rule) roll had no Gather Information: the rule's pick is then the highest Cha.
        // The rule does not reorder or rename anyone, so compare a generation with the rule's trigger to the roster.
        int fixedUp = 0;
        for (int seed = 1; seed <= 300 && fixedUp < 20; seed++)
        {
            var g = WorldFixtures.Generate(new NewGameSettings(1, "test", 1240, 4, seed));
            var chars = g.World.Player.Characters;
            var holders = chars.Where(c => c.Agent.SkillLevel(Skill) == 1).ToList();
            Assert.NotEmpty(holders);
            if (holders.Count == 1 && holders[0].Scores.Cha == chars.Max(c => c.Scores.Cha)) fixedUp++;
            foreach (var h in holders) Assert.Single(h.Agent.Progress.SkillLevels);
        }
        Assert.True(fixedUp > 0, "never saw the highest-Cha character holding the skill");
    }

    [Fact]
    public void ARecruitCountOfOne_StillGetsGatherInformation()
    {
        for (int seed = 1; seed <= 100; seed++)
        {
            var g = WorldFixtures.Generate(new NewGameSettings(1, "test", 1240, 1, seed));
            var only = Assert.Single(g.World.Player.Characters);
            Assert.Equal(1, only.Agent.SkillLevel(Skill));
            Assert.True(only.Scores.Cha >= 10);
        }
    }

    [Fact]
    public void ALowChaStatRange_IsRerolledDeterministically_UntilChaIs10()
    {
        // Stats 3..11: most characters start below Cha 10, so the re-roll path runs often.
        var content = WorldFixtures.Content() with { Pool = WorldFixtures.Pool with { StatMin = 3, StatMax = 11 } };
        for (int seed = 1; seed <= 100; seed++)
        {
            var settings = new NewGameSettings(1, "test", 1240, 2, seed);
            var a = WorldFixtures.Generate(settings, content);
            var b = WorldFixtures.Generate(settings, content);
            var holders = a.World.Player.Characters.Where(c => c.Agent.SkillLevel(Skill) == 1).ToList();
            Assert.NotEmpty(holders);
            foreach (var h in holders) Assert.InRange(h.Scores.Cha, 10, 11);
            Assert.Equal(
                a.World.Player.Characters.Select(c => (c.Name, c.Scores)).ToList(),
                b.World.Player.Characters.Select(c => (c.Name, c.Scores)).ToList());
        }
    }

    [Fact]
    public void AStatRangeThatCannotReachCha10_LeavesTheRandomRollAlone()
    {
        var content = WorldFixtures.Content() with { Pool = WorldFixtures.Pool with { StatMin = 3, StatMax = 9 } };
        var g = WorldFixtures.Generate(new NewGameSettings(1, "test", 1240, 3, 5), content);
        Assert.All(g.World.Player.Characters, c => Assert.Equal(0, c.Agent.SkillLevel(Skill)));
    }

    [Fact]
    public void TheSameSettings_GiveTheSameStartingCharacters()
    {
        for (int seed = 1; seed <= 30; seed++)
        {
            var s = new NewGameSettings(3, "test", 1240, 5, seed);
            string P(NewGame g) => string.Join(";", Guilds(g).SelectMany(x => x.Characters)
                .Select(c => $"{c.Id}|{c.Name}|{c.Scores}|{string.Join(",", c.Agent.Progress.SkillLevels)}"));
            Assert.Equal(P(WorldFixtures.Generate(s)), P(WorldFixtures.Generate(s)));
        }
    }
}

/// <summary>Missions listed per district (owner 2026-12-30: "only the ones allowed for the district").</summary>
public class DistrictMissionListTests
{
    static readonly string[] Anywhere =
        { "gather_intel", "bribe_guards", "patrol", "root_out_enemy_holding", "call_in_hit", "tail_agent" };

    // The expected table, written out (docs/features/missions.md). Owner-stated: the anywhere trio, Slums, Market, Docks, gates.
    static readonly Dictionary<string, string[]> Chosen = new()
    {
        ["pickpocket"] = new[] { "Market", "BlackMarket", "Slums", "Inns", "Park", "Temple", "Gate", "Docks" },
        ["burglary"] = new[] { "Noble", "Residential" },
        ["heist"] = new[] { "Museum", "Noble", "Civic", "Temple", "Academy" },
        ["blackmail"] = new[] { "Noble", "Civic", "Market", "Temple", "Academy", "Military" },
        ["make_contact_supplier"] = new[] { "Docks", "Gate", "Coast" },
        ["purchase_contraband"] = new[] { "BlackMarket", "Docks", "Gate", "Coast" },
        ["smuggle_contraband"] = new[] { "Docks", "Gate", "Coast" },
        ["fence_items"] = new[] { "BlackMarket", "Slums" },
        ["shakedown"] = new[] { "Market", "Craft", "Inns", "Docks", "Warehouses" },
        ["assassinate_official"] = new[] { "Noble", "Civic" },
    };

    static District OfType(string type) =>
        new("t_" + type, type, "", type, new[] { new MapPoint(0, 0), new MapPoint(10, 0), new MapPoint(10, 10) }, new MapPoint(5, 3));

    static HashSet<string> Listed(string type, int control = 0, int intel = 0) =>
        MissionAvailability.For(MissionCatalogue.Default, OfType(type), control, intel).Select(o => o.Mission.Id).ToHashSet();

    static HashSet<string> ExpectedFor(string type, string? id = null) =>
        Anywhere.Concat(Chosen.Where(kv => kv.Value.Contains(type)).Select(kv => kv.Key)).Concat(ByDistrictId(id ?? "t_" + type)).ToHashSet();


    static readonly string[] StorehouseIds = { "warehouse", "docks", "marina", "smugglers_shore", "off_market" };
    static readonly string[] NoSafehouseIds = { "citadel", "ironhold", "old_guard" };

    /// <summary>The missions offered by district id rather than type (owner 2026-12-30): Scry, Establish Storehouse, Establish Safehouse.</summary>
    static IEnumerable<string> ByDistrictId(string id)
    {
        if (id is "academy" or "temple") yield return "scry";
        if (StorehouseIds.Contains(id)) yield return "establish_storehouse";
        if (!NoSafehouseIds.Contains(id)) yield return "establish_safehouse";
        foreach (var (mission, districts) in UniqueMissions.ByDistrict) if (districts.Contains(id)) yield return mission;   // the district missions (card "Unique district missions")
    }
    public static IEnumerable<object[]> AllTypes() => DistrictTypeCatalogue.Default.Types.Select(t => new object[] { t.Id });

    [Fact]
    public void TheCatalogue_MatchesTheDocumentedTable()
    {
        var cat = MissionCatalogue.Default;
        foreach (var id in Anywhere) Assert.Empty(cat.Get(id).DistrictTypes);
        foreach (var (id, types) in Chosen)
            Assert.Equal(types.OrderBy(x => x, StringComparer.Ordinal), cat.Get(id).DistrictTypes.OrderBy(x => x, StringComparer.Ordinal));
        Assert.Equal(Anywhere.Length + Chosen.Count + 3 + UniqueMissions.ByDistrict.Count, cat.Missions.Count);   // plus Scry and the two Establish missions (by district id) and the district missions (by district id)
    }

    [Theory]
    [MemberData(nameof(AllTypes))]
    public void EachDistrictType_ListsExactlyItsMissions(string type)
    {
        Assert.Equal(ExpectedFor(type).OrderBy(x => x), Listed(type).OrderBy(x => x));
        // and the same derived from the data itself
        var fromData = MissionCatalogue.Default.Missions.Where(m => m.AllowsDistrict("t_" + type, type)).Select(m => m.Id);
        Assert.Equal(fromData.OrderBy(x => x), Listed(type).OrderBy(x => x));
    }

    [Theory]
    [MemberData(nameof(AllTypes))]
    public void EveryDistrictType_KeepsGatherIntelPatrolAndBribeGuards(string type)
    {
        var l = Listed(type);
        Assert.Contains("gather_intel", l);
        Assert.Contains("patrol", l);
        Assert.Contains("bribe_guards", l);
    }

    [Fact]
    public void AResidentialDistrict_DoesNotListSmuggleContraband()
    {
        var l = Listed("Residential", 100, 6);
        Assert.DoesNotContain("smuggle_contraband", l);
        Assert.Contains("burglary", l);
    }

    [Fact]
    public void Slums_ListPickpocketFenceAndTheAnywhereMissions_AndNothingSpecial()
    {
        var l = Listed("Slums", 100, 6);
        Assert.Contains("pickpocket", l);
        foreach (var id in Anywhere) Assert.Contains(id, l);
        Assert.DoesNotContain("scry", l);
        Assert.DoesNotContain("smuggle_contraband", l);
        Assert.DoesNotContain("shakedown", l);
        Assert.DoesNotContain("burglary", l);
    }

    [Fact]
    public void Docks_ListMakeContactAndSmuggle()
    {
        var l = Listed("Docks");
        Assert.Contains("make_contact_supplier", l);
        Assert.Contains("smuggle_contraband", l);
    }

    [Fact]
    public void Market_ListsPickpocketAndShakedown_ButNotSmuggle()
    {
        var l = Listed("Market");
        Assert.Contains("pickpocket", l);
        Assert.Contains("shakedown", l);
        Assert.DoesNotContain("smuggle_contraband", l);
        Assert.DoesNotContain("make_contact_supplier", l);
    }

    [Fact]
    public void GatesAreLikeTheDocks()
    {
        var l = Listed("Gate");
        Assert.Contains("make_contact_supplier", l);
        Assert.Contains("smuggle_contraband", l);
    }

    [Fact]
    public void AllowedButNotYetUnlockedMissions_AreListedLocked_WithTheReason()
    {
        var offers = MissionAvailability.For(MissionCatalogue.Default, OfType("Docks"), 0, 0);
        var smuggle = offers.Single(o => o.Mission.Id == "smuggle_contraband");
        Assert.True(smuggle.Locked);
        Assert.Equal("Needs a supplier contact", smuggle.Requirement);
        var contact = offers.Single(o => o.Mission.Id == "make_contact_supplier");
        Assert.True(contact.Locked);
        Assert.Equal("Needs Control 20+", contact.Requirement);
        Assert.False(MissionAvailability.For(MissionCatalogue.Default, OfType("Docks"), 20, 0).Single(o => o.Mission.Id == "make_contact_supplier").Locked);
        var shake = MissionAvailability.For(MissionCatalogue.Default, OfType("Market"), 100, 6).Single(o => o.Mission.Id == "shakedown");
        Assert.True(shake.Locked);
    }

    [Fact]
    public void TheShippedMap_EveryDistrictListsOnlyItsTypesMissions()
    {
        var cat = MissionCatalogue.Default;
        foreach (var d in CityMapDataTests.Map.Value.Districts)
        {
            var listed = MissionAvailability.For(cat, d, 100, 6).Select(o => o.Mission.Id).ToHashSet();
            Assert.Equal(ExpectedFor(d.DistrictType, d.Id).OrderBy(x => x), listed.OrderBy(x => x));
        }
    }

    [Fact]
    public void OffMarket_IsABlackMarketDistrict_AndIsAcceptedByTheValidator()
    {
        var map = CityMapDataTests.Map.Value;
        Assert.Equal("BlackMarket", map.Find("off_market")!.DistrictType);
        Assert.Equal("Market", map.Find("market")!.DistrictType);
        Assert.True(DistrictTypeCatalogue.Default.Contains("BlackMarket"));
        Assert.False(string.IsNullOrWhiteSpace(DistrictTypeCatalogue.Default.Types.Single(t => t.Id == "BlackMarket").Description));
        string json = System.IO.File.ReadAllText(CityMapDataTests.FindUp(CityMapDataTests.MapFile));
        Assert.DoesNotContain(CityFile.Validate(json).Errors, e => e.Code == "UnknownType");
    }

    [Fact]
    public void EveryLegalType_WorksInANewGame()
    {
        var types = DistrictTypeCatalogue.Default.Types.Select(t => t.Id).ToList();
        string D(int i) => $"{{\"id\":\"d{i}\",\"name\":\"D{i}\",\"type\":\"{types[i]}\",\"label\":[{i * 10 + 5},5],\"polygon\":[[{i * 10},0],[{i * 10 + 10},0],[{i * 10 + 10},10],[{i * 10},10]]}}";
        string json = $"{{\"name\":\"All Types\",\"width\":1000,\"height\":100,\"districts\":[{string.Join(",", Enumerable.Range(0, types.Count).Select(D))}]}}";
        var content = WorldFixtures.Content() with { Maps = new MapCatalogue(new[] { ("all", json) }) };
        var g = new NewGameGenerator(new NewGameSettings(1, "all", 1240, 4, 3), content).Generate();
        Assert.Equal(types.Count, g.World.Districts.Count);
    }
}
