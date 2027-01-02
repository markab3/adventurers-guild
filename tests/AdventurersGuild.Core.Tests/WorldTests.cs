using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>Shared test-only fixtures for the world tests. Values are arbitrary and not game data.</summary>
static class WorldFixtures
{
    public static readonly WorldSettings World = new(ControlThreshold: 50, ControlMax: 100, IntelMax: 5);

    static readonly string[] Types = { "Slums", "Market", "Noble", "Docks", "Temple", "Museum" };

    public static CityMap Map(int districts = 12)
    {
        var list = new List<District>();
        for (int i = 0; i < districts; i++)
        {
            var poly = new[] { new MapPoint(i * 10, 0), new MapPoint(i * 10 + 10, 0), new MapPoint(i * 10 + 10, 10), new MapPoint(i * 10, 10) };
            list.Add(new District($"d{i}", $"District {i}", "", Types[i % Types.Length], poly, new MapPoint(i * 10 + 5, 5)));
        }
        return new CityMap(1000, 100, list);
    }

    public static readonly HirePool Pool = new(
        Names: new CharacterNamePool(
            Enumerable.Range(0, 10).Select(i => "M" + i).ToArray(), Enumerable.Range(0, 10).Select(i => "F" + i).ToArray(), Enumerable.Range(0, 10).Select(i => "S" + i).ToArray(), TestGenders.Alternating),
        Roles: new[] { "Pickpocket", "Burglar" },
        Skills: SkillCatalogue.Default.Skills.Select(s => s.Name).ToArray(),
        StatMin: 7, StatMax: 17,
        SkillCountMin: 1, SkillCountMax: 3, SkillLevelMin: 1, SkillLevelMax: 3,
        FeeMin: 60, FeeMax: 130,
        PortraitCount: 54) { Catalogue = SkillCatalogue.Default };

    /// <summary>A map file in the city format with a grid of <paramref name="districts"/> square districts.</summary>
    public static string MapJson(int districts = 12, string? name = "Test Map")
    {
        var items = Enumerable.Range(0, districts).Select(i =>
            $"{{\"id\":\"d{i}\",\"name\":\"District {i}\",\"type\":\"{Types[i % Types.Length]}\",\"label\":[{i * 10 + 5},5]," +
            $"\"polygon\":[[{i * 10},0],[{i * 10 + 10},0],[{i * 10 + 10},10],[{i * 10},10]]}}");
        string nm = name == null ? "" : $"\"name\":\"{name}\",";
        return $"{{{nm}\"width\":1000,\"height\":100,\"districts\":[{string.Join(",", items)}]}}";
    }

    /// <summary>Catalogue with maps "test" (12 districts), "small" (3) and "other" (20, no name field).</summary>
    public static MapCatalogue Maps(int testDistricts = 12) => new(new[]
    {
        ("test", MapJson(testDistricts)),
        ("small", MapJson(3, "Small")),
        ("other", MapJson(20, null)),
    });

    public static NewGameContent Content(int testDistricts = 12) => new(
        Maps(testDistricts), World,
        new[]
        {
            new GuildDefinition("player", "You", "8e44c9"),
            new GuildDefinition("a", "Alpha", "c0392b"),
            new GuildDefinition("b", "Beta", "3f9a52"),
            new GuildDefinition("c", "Gamma", "3d78b8"),
            new GuildDefinition("d", "Delta", "e0a030"),
            new GuildDefinition("e", "Epsilon", "2aa3a3"),
        },
        Pool, StartingControl: 60, ExtraHireCount: 1, ExtraHireSource: "Slums", BaseHireSource: "City")
    {
        // The fixture is independent of the shipped MOCK rival gold (10,000): rivals start with the player's gold unless a test says otherwise.
        Rivals = RivalSettings.Default with { StartingGold = null },
    };

    /// <summary>Defaults (3 enemies, 1,240 gold, 4 recruits) on the "test" map with the given seed.</summary>
    public static NewGameSettings Settings(int seed = 1) => new(3, "test", 1240, 4, seed);

    public static NewGame Generate(int seed) => Generate(Settings(seed));
    public static NewGame Generate(NewGameSettings s, NewGameContent? content = null) => new NewGameGenerator(s, content ?? Content()).Generate();

    public static WorldState NewWorld(int seed = 1) => Generate(seed).World;
}

public class NewGameGeneratorTests
{
    static string Fingerprint(NewGame g)
    {
        var w = g.World;
        var parts = new List<string> { w.Seed.ToString() };
        foreach (var guild in w.Guilds)
        {
            parts.Add($"{guild.Id}|{guild.Name}|{guild.ColorId}|{string.Join(",", guild.Territories)}|{string.Join(",", guild.Holdings.Select(h => h.Name + "@" + h.DistrictId))}");
            foreach (var c in guild.Characters)
                parts.Add($"{c.Id}|{c.Name}|{c.Role}|{c.PortraitId}|{c.Scores}|{c.MonthlyWage}|{string.Join(",", c.Agent.Progress.SkillLevels.OrderBy(k => k.Key))}");
        }
        foreach (var d in w.Districts)
            parts.Add($"{d.Id}:{string.Join(",", w.Guilds.Select(x => w.ControlOf(x.Id, d.Id)))}:{w.IntelOf(d.Id)}");
        foreach (var h in g.Hires) parts.Add($"{h.Name}|{h.PortraitId}|{h.Fee}|{h.Source}");
        return string.Join("\n", parts);
    }

    [Fact]
    public void SameSeed_GivesIdenticalWorld()
    {
        var a = WorldFixtures.Generate(77);
        var b = WorldFixtures.Generate(77);
        Assert.Equal(Fingerprint(a), Fingerprint(b));
    }

    [Fact]
    public void DifferentSeeds_Differ()
    {
        var prints = Enumerable.Range(1, 20).Select(s => Fingerprint(WorldFixtures.Generate(s))).ToList();
        Assert.Equal(20, prints.Distinct().Count());
        Assert.NotEqual(Fingerprint(WorldFixtures.Generate(1)), Fingerprint(WorldFixtures.Generate(2)));
    }

    [Fact]
    public void FourGuilds_PlayerFirst_WithTheGivenNamesAndColours()
    {
        var w = WorldFixtures.NewWorld();
        Assert.Equal(new[] { "player", "a", "b", "c" }, w.Guilds.Select(g => g.Id));
        Assert.True(w.Guilds[0].IsPlayer);
        Assert.Equal(3, w.Rivals.Count());
        Assert.Equal("Alpha", w.FindGuild("a")!.Name);
        Assert.Equal("c0392b", w.FindGuild("a")!.ColorId);
    }

    [Fact]
    public void EveryGuild_StartsTheSameWay_FourCharacters_OneTerritory_OneHeadquarters()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            var w = WorldFixtures.NewWorld(seed);
            foreach (var g in w.Guilds)
            {
                Assert.Equal(4, g.Characters.Count);
                Assert.Single(g.Territories);
                Assert.Single(g.Holdings);
                var hq = g.Headquarters!;
                Assert.Equal("Headquarters", hq.Name);
                Assert.Equal(g.Territories[0], hq.DistrictId);
                Assert.True(w.ControlOf(g.Id, g.Territories[0]) > w.Settings.ControlThreshold);
            }
        }
    }

    [Fact]
    public void NoTwoGuildsShareADistrict_OverManySeeds()
    {
        for (int seed = 0; seed < 300; seed++)
        {
            var w = WorldFixtures.NewWorld(seed);
            var all = w.Guilds.SelectMany(g => g.Territories).ToList();
            Assert.Equal(4, all.Count);
            Assert.Equal(4, all.Distinct().Count());
            foreach (var d in w.Districts)
                Assert.True(w.Guilds.Count(g => w.ControlOf(g.Id, d.Id) > 0) <= 1, $"seed {seed}, district {d.Id}");
        }
    }

    [Fact]
    public void AllOtherDistricts_HaveZeroControl_AndPlayerIntelIsZeroEverywhere()
    {
        var w = WorldFixtures.NewWorld(5);
        var owned = w.Guilds.SelectMany(g => g.Territories).ToHashSet();
        foreach (var d in w.Districts)
        {
            Assert.Equal(0, w.IntelOf(d.Id));
            if (owned.Contains(d.Id)) continue;
            foreach (var g in w.Guilds) Assert.Equal(0, w.ControlOf(g.Id, d.Id));
            Assert.Null(w.SnapshotOf(d.Id));
        }
    }

    [Fact]
    public void EveryStartingCharacter_IsLevelOne_Counts0_AndLegal_OverManySeeds()
    {
        var cat = SkillCatalogue.Default;
        for (int seed = 0; seed < 200; seed++)
        {
            var w = WorldFixtures.NewWorld(seed);
            foreach (var c in w.Guilds.SelectMany(g => g.Characters))
            {
                var p = c.Agent.Progress;
                Assert.Equal(1, p.Level);
                Assert.Equal(0, p.MissionsAttempted);
                Assert.Equal(0, p.MissionsSucceeded);
                Assert.Equal(0, p.SuccessesSinceLevelUp);
                Assert.Equal(0, p.PendingLevelUps);
                foreach (var stat in c.Scores.All) Assert.InRange(stat.Value, 7, 17);
                var skill = Assert.Single(p.SkillLevels);
                Assert.Equal(1, skill.Value);
                Assert.True(cat.TryGet(skill.Key, out var def));
                Assert.True(SkillRules.MaxLevelForStat(c.Scores.Get(def.Stat)) >= 1, $"seed {seed}: {c.Name} cannot hold {skill.Key}");
            }
        }
    }

    [Fact]
    public void NoPortraitRepeats_AcrossAll16Characters_AndHires()
    {
        for (int seed = 0; seed < 100; seed++)
        {
            var g = WorldFixtures.Generate(seed);
            var portraits = g.World.Guilds.SelectMany(x => x.Characters).Select(c => c.PortraitId).ToList();
            Assert.Equal(16, portraits.Count);
            Assert.Equal(16, portraits.Distinct().Count());
            Assert.Empty(g.Hires.Select(h => h.PortraitId).Intersect(portraits));
        }
    }

    [Fact]
    public void CharacterIds_AreUniqueInTheWorld()
    {
        var w = WorldFixtures.NewWorld(3);
        var ids = w.Guilds.SelectMany(g => g.Characters).Select(c => c.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void PlayerHasStartingGold_AndFreshHires()
    {
        var g = WorldFixtures.Generate(9);
        Assert.Equal(1240, g.World.Player.State!.Gold);
        Assert.Equal(4, g.Hires.Count);   // 3 base + 1 extra, as the settings ask
        Assert.All(g.World.Rivals, r => Assert.Equal(1240, r.State!.Gold));   // rivals start with the same gold (rival world rules)
    }

    [Fact]
    public void FewerDistrictsThanGuilds_IsRefused()
    {
        Assert.Throws<ArgumentException>(() => WorldFixtures.Generate(WorldFixtures.Settings() with { MapId = "small" }));
    }

    [Fact]
    public void StartingControl_AtOrBelowThreshold_IsRefused()
    {
        var c = WorldFixtures.Content() with { StartingControl = 50 };
        Assert.Throws<ArgumentException>(() => WorldFixtures.Generate(WorldFixtures.Settings(), c));
    }

    [Fact]
    public void SameSettingsAndSeed_GiveIdenticalWorld_ForEveryEnemyCount()
    {
        for (int enemies = 1; enemies <= 5; enemies++)
        {
            var s = new NewGameSettings(enemies, "other", 500, 6, 4242);
            Assert.Equal(Fingerprint(WorldFixtures.Generate(s)), Fingerprint(WorldFixtures.Generate(s)));
        }
    }

    [Fact]
    public void DefaultSettings_KeepTheFormerWorld()
    {
        // Same seed, 3 enemies, 4 recruits: the guilds and their order are those of the fixed generator.
        var w = WorldFixtures.Generate(WorldFixtures.Settings(5)).World;
        Assert.Equal(new[] { "player", "a", "b", "c" }, w.Guilds.Select(g => g.Id));
        Assert.All(w.Guilds, g => Assert.Equal(4, g.Characters.Count));
        Assert.Equal(1240, w.Player.State!.Gold);
    }

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(2, 4, 10000)]
    [InlineData(5, 8, 777)]
    public void EnemyCount_Recruits_AndGold_AreApplied(int enemies, int recruits, int gold)
    {
        var g = WorldFixtures.Generate(new NewGameSettings(enemies, "other", gold, recruits, 31));
        var w = g.World;
        Assert.Equal(enemies + 1, w.Guilds.Count);
        Assert.Equal(enemies, w.Rivals.Count());
        Assert.All(w.Guilds, x => Assert.Equal(recruits, x.Characters.Count));
        Assert.Equal(gold, w.Player.State!.Gold);
        Assert.Equal(31, w.Seed);
        // Rivals are the first N of the guild list, in order.
        Assert.Equal(new[] { "a", "b", "c", "d", "e" }.Take(enemies), w.Rivals.Select(r => r.Id));
        // One territory each, never shared; every portrait and name is unique, hires avoid them.
        Assert.Equal(w.Guilds.Count, w.Guilds.SelectMany(x => x.Territories).Distinct().Count());
        var portraits = w.Guilds.SelectMany(x => x.Characters).Select(c => c.PortraitId).ToList();
        Assert.Equal(portraits.Count, portraits.Distinct().Count());
        Assert.Empty(g.Hires.Select(h => h.PortraitId).Intersect(portraits));
    }

    [Fact]
    public void TheMapIsChosenById()
    {
        var a = WorldFixtures.Generate(WorldFixtures.Settings() with { MapId = "test" }).World;
        var b = WorldFixtures.Generate(WorldFixtures.Settings() with { MapId = "other" }).World;
        Assert.Equal(12, a.Districts.Count);
        Assert.Equal(20, b.Districts.Count);
    }

    [Fact]
    public void Generator_RefusesInvalidSettings_WithTheReason()
    {
        var ex = Assert.Throws<ArgumentException>(() => WorldFixtures.Generate(new NewGameSettings(6, "test", 1240, 4, 1)));
        Assert.Contains("Enemy guilds", ex.Message);
        ex = Assert.Throws<ArgumentException>(() => WorldFixtures.Generate(new NewGameSettings(3, "nope", 1240, 4, 1)));
        Assert.Contains("Unknown map", ex.Message);
    }
}

public class DistrictVisibilityTests
{
    static DistrictVisibility Vis(WorldState w, string id) => WorldState.VisibleDistrictInfo(w, w.Map.Find(id)!);

    static (WorldState w, string rivalDistrict, string neutralDistrict) Setup()
    {
        var w = WorldFixtures.NewWorld(11);
        var rivalDistrict = w.FindGuild("a")!.Territories[0];
        var neutral = w.Districts.First(d => w.OwnerOf(d.Id) == null).Id;
        return (w, rivalDistrict, neutral);
    }

    [Fact]
    public void OwnTerritory_IsAlwaysKnown_WithZeroIntel()
    {
        var (w, _, _) = Setup();
        var mine = w.Player.Territories[0];
        Assert.Equal(0, w.IntelOf(mine));
        var k = Assert.IsType<DistrictVisibility.Known>(Vis(w, mine));
        Assert.Equal("player", k.OwnerGuildId);
        Assert.Equal(60, k.Control);
        Assert.Equal(0, k.AgeDays);
    }

    [Fact]
    public void IntelZero_RivalDistrict_IsUnknown()
    {
        var (w, rival, neutral) = Setup();
        Assert.IsType<DistrictVisibility.Unknown>(Vis(w, rival));
        Assert.IsType<DistrictVisibility.Unknown>(Vis(w, neutral));   // neutral is hidden too: you cannot tell it is neutral
    }

    [Fact]
    public void IntelOne_RevealsTheRivalOwner()
    {
        var (w, rival, neutral) = Setup();
        w.RaiseIntel(rival, 1, GameDate.Start);
        var k = Assert.IsType<DistrictVisibility.Known>(Vis(w, rival));
        Assert.Equal("a", k.OwnerGuildId);
        Assert.Equal(60, k.Control);
        w.RaiseIntel(neutral, 1, GameDate.Start);
        var n = Assert.IsType<DistrictVisibility.Known>(Vis(w, neutral));
        Assert.Null(n.OwnerGuildId);
        Assert.Equal(0, n.Control);
    }

    [Fact]
    public void IntelOne_ButNoSnapshotYet_IsStillUnknown()
    {
        var (w, rival, _) = Setup();
        w.SetIntel(rival, 1);   // direct set: no snapshot taken
        Assert.Null(w.SnapshotOf(rival));
        Assert.IsType<DistrictVisibility.Unknown>(Vis(w, rival));
        w.RefreshSnapshots(new GameDate(1));   // the next day's refresh creates it
        Assert.IsType<DistrictVisibility.Known>(Vis(w, rival));
    }

    [Fact]
    public void SnapshotDate_IsWhenItWasTaken_AndAgeCountsDaysSince()
    {
        var (w, rival, _) = Setup();
        w.RaiseIntel(rival, 1, new GameDate(5));
        Assert.Equal(new GameDate(5), w.SnapshotOf(rival)!.TakenOn);
        Assert.Equal(0, ((DistrictVisibility.Known)Vis(w, rival)).AgeDays);
        // Today moves on without a refresh (nothing refreshed it): the age shows the gap.
        w.SetIntel(rival, 0);   // simulate losing the ability to refresh (not a rule; exercises the date arithmetic)
        w.RefreshSnapshots(new GameDate(9));
        w.SetIntel(rival, 1);
        var k = (DistrictVisibility.Known)Vis(w, rival);
        Assert.Equal(new GameDate(5), w.SnapshotOf(rival)!.TakenOn);
        Assert.Equal(4, k.AgeDays);
    }

    [Fact]
    public void RefreshOnDayAdvanced_WhileIntelIsOneOrMore_AndNotOtherwise()
    {
        var (w, rival, neutral) = Setup();
        var clock = new GameClock();
        w.Attach(clock);
        w.RaiseIntel(rival, 1, clock.Date);
        clock.Time.Set(TimeSpeed.Play);
        clock.Tick(1.0);
        clock.Tick(1.0);
        Assert.Equal(clock.Date, w.SnapshotOf(rival)!.TakenOn);
        Assert.Equal(0, ((DistrictVisibility.Known)Vis(w, rival)).AgeDays);
        Assert.Null(w.SnapshotOf(neutral));   // intel 0 there: never refreshed
    }

    [Fact]
    public void SnapshotKeepsLastObtainedInformation_NotLiveState()
    {
        var (w, rival, _) = Setup();
        w.RaiseIntel(rival, 1, GameDate.Start);
        w.SetControl("a", rival, 80);   // the world changes; no refresh yet
        Assert.Equal(60, ((DistrictVisibility.Known)Vis(w, rival)).Control);
        w.RefreshSnapshots(new GameDate(1));
        Assert.Equal(80, ((DistrictVisibility.Known)Vis(w, rival)).Control);
    }

    [Fact]
    public void RaiseIntel_CapsAtIntelMax()
    {
        var (w, rival, _) = Setup();
        for (int i = 0; i < 10; i++) w.RaiseIntel(rival, 1, GameDate.Start);
        Assert.Equal(5, w.IntelOf(rival));
    }

    [Fact]
    public void GrantTerritory_RefusesADistrictAnotherGuildHolds()
    {
        var (w, rival, _) = Setup();
        Assert.Throws<InvalidOperationException>(() => w.GrantTerritory("player", rival, 60));
    }
}

public class GatherIntelWiringTests
{
    static (MissionRunner runner, WorldState world, MissionAgent agent) Setup(string missionId, double chance)
    {
        var world = WorldFixtures.NewWorld(21);
        var baseCat = MissionCatalogue.Default;
        var cat = new MissionCatalogue(baseCat.Missions.Select(m => m with { BaseChance = (int)(chance * 100) }), baseCat.Settings);
        var runner = new MissionRunner(cat.Settings, new Random(1), world.Player.State!, world);
        var agent = new MissionAgent("t", "T", CharacterProgression.NewHire(new Dictionary<string, int>
        {
            ["Gather Information"] = 1, ["Thievery"] = 1, ["Persuasion"] = 1,
        }));
        return (runner, world, agent);
    }

    static string Other(WorldState w) => w.Districts.First(d => w.OwnerOf(d.Id) == null).Id;

    [Fact]
    public void SuccessfulGatherIntel_RaisesIntelByOne_AndTakesASnapshot()
    {
        var (runner, world, agent) = Setup("gather_intel", 1.0);
        var cat = MissionCatalogue.Default;
        var d = Other(world);
        var def = cat.Get("gather_intel") with { BaseChance = 100 };
        var r = runner.Start(def, new[] { agent }, new MissionDistrict(d, world.Map.Find(d)!.DistrictType), GameDate.Start);
        Assert.True(r.Started, r.Reason);
        var results = runner.Advance(GameDate.Start.AddDays(def.DurationDays));
        Assert.True(Assert.Single(results).Success);
        Assert.Equal(1, world.IntelOf(d));
        Assert.NotNull(world.SnapshotOf(d));
        Assert.IsType<DistrictVisibility.Known>(WorldState.VisibleDistrictInfo(world, world.Map.Find(d)!));
    }

    [Fact]
    public void SecondSuccess_RaisesToTwo()
    {
        var (runner, world, agent) = Setup("gather_intel", 1.0);
        var d = Other(world);
        var def = MissionCatalogue.Default.Get("gather_intel") with { BaseChance = 100 };
        var dist = new MissionDistrict(d, world.Map.Find(d)!.DistrictType);
        var day = GameDate.Start;
        for (int i = 0; i < 2; i++)
        {
            Assert.True(runner.Start(def, new[] { agent }, dist, day).Started);
            day = day.AddDays(def.DurationDays);
            runner.Advance(day);
        }
        Assert.Equal(2, world.IntelOf(d));
    }

    [Fact]
    public void FailedGatherIntel_DoesNotRaiseIntel()
    {
        var (runner, world, agent) = Setup("gather_intel", 0.0);
        var d = Other(world);
        var def = MissionCatalogue.Default.Get("gather_intel") with { BaseChance = 0 };
        Assert.True(runner.Start(def, new[] { agent }, new MissionDistrict(d, world.Map.Find(d)!.DistrictType), GameDate.Start).Started);
        var res = Assert.Single(runner.Advance(GameDate.Start.AddDays(def.DurationDays)));
        Assert.False(res.Success);
        Assert.Equal(0, world.IntelOf(d));
        Assert.Null(world.SnapshotOf(d));
    }

    [Fact]
    public void OtherMissions_DoNotChangeIntel()
    {
        var (runner, world, agent) = Setup("pickpocket", 1.0);
        var d = Other(world);
        var def = MissionCatalogue.Default.Get("pickpocket") with { BaseChance = 100 };
        Assert.True(runner.Start(def, new[] { agent }, new MissionDistrict(d, world.Map.Find(d)!.DistrictType), GameDate.Start).Started);
        Assert.True(Assert.Single(runner.Advance(GameDate.Start.AddDays(def.DurationDays))).Success);
        Assert.All(world.Districts, x => Assert.Equal(0, world.IntelOf(x.Id)));
    }

    [Fact]
    public void ControlLoss_LowersThePlayersControl_NeverBelowZero()
    {
        var world = WorldFixtures.NewWorld(21);
        var d = world.Player.Territories[0];
        world.LoseControl(d, 5);
        Assert.Equal(55, world.ControlOf("player", d));
        world.LoseControl(d, 500);
        Assert.Equal(0, world.ControlOf("player", d));
    }
}

public class MissionAvailabilityTests
{
    [Fact]
    public void EveryDistrict_OffersGatherIntel_Unlocked()
    {
        var cat = MissionCatalogue.Default;
        var map = WorldFixtures.Map(30);
        foreach (var d in map.Districts)
        {
            var offers = MissionAvailability.For(cat, d, playerControl: 0, playerIntel: 0);
            var gi = Assert.Single(offers, o => o.Mission.Id == "gather_intel");
            Assert.False(gi.Locked);
            Assert.Equal("No minimum", gi.Requirement);
        }
    }

    [Fact]
    public void EveryDistrict_OffersAnUnlockedPatrol_AndPickpocketWhereTheTypeAllowsIt()
    {
        // Changed 2026-12-30 (owner: only the missions allowed for the district): Pickpocket is no longer listed everywhere.
        var cat = MissionCatalogue.Default;
        foreach (var d in WorldFixtures.Map(12).Districts)
        {
            var offers = MissionAvailability.For(cat, d, 0, 0);
            Assert.False(offers.Single(o => o.Mission.Id == "patrol").Locked);
            var pick = offers.SingleOrDefault(o => o.Mission.Id == "pickpocket");
            if (cat.Get("pickpocket").AllowsDistrict(d.Id, d.DistrictType)) Assert.False(pick!.Locked);
            else Assert.Null(pick);
        }
    }

    [Fact]
    public void DistrictTypes_FilterTheList()
    {
        var cat = MissionCatalogue.Default;
        var map = WorldFixtures.Map(12);
        var noble = map.Districts.First(d => d.DistrictType == "Noble");
        var slums = map.Districts.First(d => d.DistrictType == "Slums");
        Assert.Contains(MissionAvailability.For(cat, noble, 0, 0), o => o.Mission.Id == "burglary");
        Assert.DoesNotContain(MissionAvailability.For(cat, slums, 0, 0), o => o.Mission.Id == "burglary");
    }

    [Fact]
    public void ControlAndIntelMinimums_LockUntilMet()
    {
        var cat = MissionCatalogue.Default;
        var d = WorldFixtures.Map(12).Districts[3];   // a Docks district: lists Shakedown
        OfferOf(0, 0, "bribe_guards", out var locked0, out var text0);
        Assert.True(locked0);
        Assert.Equal("Needs Control 10+", text0);
        OfferOf(10, 0, "bribe_guards", out var locked1, out _);
        Assert.False(locked1);
        OfferOf(100, 1, "tail_agent", out var tail1, out var tailText);
        Assert.True(tail1);
        Assert.Equal("Needs Intel 2+", tailText);
        OfferOf(0, 2, "tail_agent", out var tail2, out _);
        Assert.False(tail2);
        OfferOf(100, 6, "shakedown", out var shake, out _);
        Assert.True(shake);   // always locked (MOCK: requirement undecided)

        void OfferOf(int control, int intel, string id, out bool locked, out string text)
        {
            var o = MissionAvailability.For(cat, d, control, intel).Single(x => x.Mission.Id == id);
            locked = o.Locked; text = o.Requirement;
        }
    }

    [Fact]
    public void WorldOverload_UsesThePlayersRealControlAndIntel()
    {
        var w = WorldFixtures.NewWorld(4);
        var mine = w.Map.Find(w.Player.Territories[0])!;   // control 60 at start
        Assert.False(MissionAvailability.For(MissionCatalogue.Default, w, mine).Single(o => o.Mission.Id == "bribe_guards").Locked);   // Bribe Guards: Control 10+, listed in every district
        var other = w.Districts.First(d => w.OwnerOf(d.Id) == null);
        Assert.True(MissionAvailability.For(MissionCatalogue.Default, w, other).Single(o => o.Mission.Id == "bribe_guards").Locked);   // Bribe Guards: Control 10+, listed in every district
    }
}
