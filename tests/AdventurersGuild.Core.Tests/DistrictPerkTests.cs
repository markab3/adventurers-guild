using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// Card "Perk engine A" (docs/features/district-rewards.md, mission-resolution.md): the data-driven district perks that change missions.
/// Data: <c>game/data/district_perks.json</c>. A perk belongs to the district HELD (control at or above the threshold, 50 in these tests, and
/// the highest there), is read at resolution for the acting guild (player or rival) and is never stored.
/// </summary>
public class DistrictPerkTests
{
    static CityMap Map => CityMapDataTests.Map.Value;
    static DistrictPerkTable Perks => DistrictPerkTable.Default;
    const int Threshold = RivalFixtures.Threshold;

    static string TypeOf(string id) => Map.Find(id)!.DistrictType;
    static MissionDistrict In(string id) => new(id, TypeOf(id));

    static WorldState NewWorld(out GuildRecord player, out GuildRecord rival)
    {
        var (w, p, a, _) = RivalFixtures.World(500, 500,
            new[] { RivalFixtures.Member("p1"), RivalFixtures.Member("p2") },
            new[] { RivalFixtures.Member("a1"), RivalFixtures.Member("a2") });
        player = p;
        rival = a;
        return w;
    }

    static void Hold(WorldState w, string guildId, string districtId, int control = Threshold) => w.SetControl(guildId, districtId, control);

    /// <summary>A shipped mission with every requirement removed and a certain success, so a test can run it anywhere with one roll.</summary>
    static MissionDef Mission(string id, int teamMin = 1) =>
        MissionCatalogue.Default.Get(id) with
        {
            Requirements = Array.Empty<SkillRequirement>(), OptionalSkills = Array.Empty<string>(), BaseChance = 100, TeamMin = teamMin,
            DistrictTypes = Array.Empty<string>(), DistrictIds = Array.Empty<string>(), ExcludeDistrictIds = Array.Empty<string>(),
            NeedsTarget = null, ProducesHolding = null,
        };

    static MissionRunner RunnerFor(WorldState w, GuildRecord g, Random rng, DistrictPerkTable? perks = null)
    {
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, rng, g.State!, w, g.IsPlayer ? null : g.Id);
        if (perks != null) runner.Perks = perks;
        return runner;
    }

    static MissionResult Run(WorldState w, GuildRecord g, MissionDef mission, string districtId, Random rng, int team = 1, DistrictPerkTable? perks = null)
    {
        var runner = RunnerFor(w, g, rng, perks);
        var members = g.Characters.Take(team).Select(c => c.Agent).ToList();
        var start = runner.Start(mission, members, In(districtId), GameDate.Start);
        Assert.True(start.Started, start.Reason);
        return Assert.Single(runner.Advance(GameDate.Start.AddDays(mission.DurationDays)));
    }

    static Random Succeeds() => new ScriptedRandom(new[] { 0.0 });
    static Random Fails(int score) => new ScriptedRandom(new[] { 0.999 }, new[] { score, 0, 0 });

    // ---- neighbours (CityMap adjacency from shared borders) ----

    static CityMap Squares(params (string id, double x0, double y0, double x1, double y1)[] cells) =>
        new(100, 100, cells.Select(c => new District(c.id, c.id, c.id, "Market",
            new[] { new MapPoint(c.x0, c.y0), new MapPoint(c.x1, c.y0), new MapPoint(c.x1, c.y1), new MapPoint(c.x0, c.y1) }, new MapPoint(c.x0, c.y0))));

    [Fact]
    public void Neighbours_AreDistrictsThatShareABorderSegment_NotACornerOrADistance()
    {
        var map = Squares(("a", 0, 0, 10, 10), ("b", 10, 0, 20, 10), ("c", 10, 10, 20, 20), ("d", 40, 40, 50, 50), ("e", 0, 10, 5, 20));
        Assert.Equal(new[] { "b", "e" }, map.Neighbours("a"));   // b shares the edge x=10; e shares part of y=10 (a T-junction overlap)
        Assert.Equal(new[] { "a", "c" }, map.Neighbours("b"));
        Assert.DoesNotContain("a", map.Neighbours("c"));        // a and c touch at the corner (10,10) only
        Assert.Empty(map.Neighbours("d"));                       // far away
        Assert.Empty(map.Neighbours("nowhere"));
    }

    [Fact]
    public void Neighbours_OnTheShippedMap_AreSymmetric_NeverSelf_AndEveryDistrictHasOne()
    {
        foreach (var d in Map.Districts)
        {
            var n = Map.Neighbours(d.Id);
            Assert.NotEmpty(n);
            Assert.DoesNotContain(d.Id, n);
            foreach (var other in n)
                Assert.Contains(d.Id, Map.Neighbours(other));
        }
    }

    [Fact]
    public void Neighbours_IsDeterministic_AndInFileOrder()
    {
        foreach (var d in Map.Districts)
        {
            var order = Map.Neighbours(d.Id).Select(id => Map.Districts.ToList().FindIndex(x => x.Id == id)).ToList();
            Assert.Equal(order.OrderBy(i => i), order);
        }
        Assert.Equal(Map.Neighbours("bridge"), CityMap.FromJson(File.ReadAllText(FindMap())).Neighbours("bridge"));
    }

    static string FindMap()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "game", "data", "maps", "tor_caelis.json"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, "game", "data", "maps", "tor_caelis.json");
    }

    // ---- the shipped table ----

    static readonly string[] ExpectedDistricts =
    {
        "artisans_district", "smiths", "pearl", "moonstone", "the_heights", "off_market", "docks", "watch_cliffs", "south_gate",
        "ironhold", "mist_view", "marina", "the_brambles", "bridge", "citadel", "big_hill",
        // card "Perk engine B"
        "warehouse", "potters_rise", "temple", "commons", "old_guard", "south_shore", "academy", "northreach", "the_stretch", "basin", "main_gate", "north_lighthouse",
    };

    [Fact]
    public void TheShippedTable_HasTheAcceptedEntries_AndValidatesAgainstTheShippedMapAndMissions()
    {
        Assert.Equal(ExpectedDistricts.OrderBy(x => x), Perks.Entries.Select(e => e.DistrictId).OrderBy(x => x));
        var text = File.ReadAllText(Path.Combine(Path.GetDirectoryName(FindMap())!, "..", "district_perks.json"));
        var validated = DistrictPerkTable.FromJson(text, new PerkValidation(Map.Districts.Select(d => d.Id),
            MissionCatalogue.Default.Missions.Select(m => m.Id), DistrictTypeCatalogue.Default.Types.Select(t => t.Id)));
        Assert.Equal(Perks.Entries.Count, validated.Entries.Count);
        foreach (var e in Perks.Entries) Assert.False(string.IsNullOrWhiteSpace(e.Label));
        // Washer District has no perk until the owner says (its proposed mission Launder the Evidence is not built).
        Assert.Null(Perks.For("washer_district"));
    }

    [Fact]
    public void TheAmountsLiveInTheFile_ADifferentFileChangesThem()
    {
        var json = "{\"entries\":[{\"districtId\":\"smiths\",\"label\":\"Smiths\",\"perks\":[{\"kind\":\"chanceBonus\",\"missions\":\"any\",\"where\":\"anywhere\",\"amount\":7}]}]}";
        var table = DistrictPerkTable.FromJson(json);
        var w = NewWorld(out _, out _);
        Hold(w, "player", "smiths");
        var line = Assert.Single(table.ChanceEffects(w, "player", "patrol", In("market")));
        Assert.Equal("Perk: Smiths +7", line.Text);
    }

    [Theory]
    [InlineData("{\"entries\":[{\"districtId\":\"nowhere\",\"perks\":[]}]}", "entries[0].districtId")]
    [InlineData("{\"entries\":[{\"districtId\":\"smiths\",\"perks\":[{\"kind\":\"chanceBonus\",\"missions\":[\"burglary\",\"nope\"],\"where\":\"anywhere\",\"amount\":1}]}]}", "entries[0].perks[0].missions[1]")]
    [InlineData("{\"entries\":[{\"districtId\":\"smiths\",\"perks\":[{\"kind\":\"chanceBonus\",\"missions\":\"any\",\"where\":\"districts\",\"districts\":[\"docks\",\"atlantis\"],\"amount\":1}]}]}", "entries[0].perks[0].districts[1]")]
    [InlineData("{\"entries\":[{\"districtId\":\"smiths\",\"perks\":[{\"kind\":\"chanceBonus\",\"missions\":\"any\",\"where\":\"types\",\"amount\":1}]}]}", "entries[0].perks[0].where")]
    [InlineData("{\"entries\":[{\"districtId\":\"smiths\",\"perks\":[{\"kind\":\"chanceBonus\",\"missions\":\"any\",\"where\":\"districtTypes\",\"districtTypes\":[\"Moon\"],\"amount\":1}]}]}", "entries[0].perks[0].districtTypes[0]")]
    [InlineData("{\"entries\":[{\"districtId\":\"smiths\",\"perks\":[{\"kind\":\"teleport\",\"amount\":1}]}]}", "entries[0].perks[0].kind")]
    [InlineData("{\"entries\":[{\"districtId\":\"smiths\",\"perks\":[{\"kind\":\"payoutScale\",\"missions\":\"any\",\"where\":\"anywhere\"}]}]}", "entries[0].perks[0].factor")]
    [InlineData("{\"entries\":[{\"districtId\":\"smiths\",\"perks\":[{\"kind\":\"xpScale\",\"where\":\"thisDistrict\",\"percent\":5}]}]}", "entries[0].perks[0].where")]
    [InlineData("{\"entries\":[{\"districtId\":\"smiths\",\"perks\":[]},{\"districtId\":\"smiths\",\"perks\":[]}]}", "entries[1].districtId")]
    [InlineData("{\"entries\":[{\"districtId\":\"smiths\",\"perks\":[{\"kind\":\"chanceBonus\",\"missions\":[],\"where\":\"anywhere\",\"amount\":1}]}]}", "entries[0].perks[0].missions")]
    public void TheTable_IsValidatedAtLoad_AndTheErrorNamesThePath(string json, string path)
    {
        var validation = new PerkValidation(Map.Districts.Select(d => d.Id), MissionCatalogue.Default.Missions.Select(m => m.Id),
            DistrictTypeCatalogue.Default.Types.Select(t => t.Id));
        var ex = Assert.Throws<FormatException>(() => DistrictPerkTable.FromJson(json, validation));
        Assert.Contains(path, ex.Message);
    }

    [Fact]
    public void AMalformedFile_IsRejected()
    {
        Assert.Throws<FormatException>(() => DistrictPerkTable.FromJson("{}"));
        Assert.Throws<FormatException>(() => DistrictPerkTable.FromJson("{\"entries\":[{\"perks\":[]}]}"));
    }

    // ---- holding: on and off at the threshold boundary, every perk ----

    [Fact]
    public void EveryPerk_AppliesAtTheThreshold_AndNotOneBelow()
    {
        foreach (var e in Perks.Entries)
        {
            foreach (var probe in Probes(e))
            {
                var w = NewWorld(out _, out _);
                Hold(w, "player", e.DistrictId, Threshold - 1);
                Assert.False(probe(w), $"{e.DistrictId}: the perk applies at control {Threshold - 1}");
                Hold(w, "player", e.DistrictId, Threshold);
                Assert.True(probe(w), $"{e.DistrictId}: the perk does not apply at control {Threshold}");
            }
        }
    }

    /// <summary>One check per perk of the entry: does the perk show up for the player at a district and mission where it must apply.</summary>
    static IEnumerable<Func<WorldState, bool>> Probes(PerkEntry e)
    {
        foreach (var p in e.Perks)
        {
            string mission = p.Missions?.FirstOrDefault() ?? "patrol";
            string where = ProbeDistrict(e, p);
            switch (p.Kind)
            {
                case PerkKinds.ChanceBonus: yield return w => Perks.ChanceEffects(w, "player", mission, In(where)).Any(x => x.DistrictId == e.DistrictId); break;
                case PerkKinds.FailureScoreBonus: yield return w => Perks.FailureEffects(w, "player", In(where)).Any(x => x.DistrictId == e.DistrictId); break;
                case PerkKinds.PayoutScale: yield return w => Perks.PayoutEffects(w, "player", mission, In(where)).Any(x => x.DistrictId == e.DistrictId); break;
                case PerkKinds.ControlGainBonus: yield return w => Perks.ControlEffects(w, "player", mission, In(where)).Any(x => x.DistrictId == e.DistrictId); break;
                case PerkKinds.XpScale: yield return w => Perks.XpEffects(w, "player", where).Any(x => x.DistrictId == e.DistrictId); break;
                case PerkKinds.SafehouseBonus: yield return w => Perks.SafehouseEffect(w, "player", e.DistrictId) != null; break;
                // part B (card "Perk engine B"): each kind has its own reader
                case PerkKinds.CostScale: yield return w => Perks.CostEffects(w, "player", p.Subject!).Any(x => x.DistrictId == e.DistrictId); break;
                case PerkKinds.RecoveryScale: yield return w => Perks.RecoveryEffects(w, "player", p.Subject!).Any(x => x.DistrictId == e.DistrictId); break;
                case PerkKinds.ExtraRecruits:
                case PerkKinds.ExtraCandidates: yield return w => Perks.Recruits(w, "player").Any(x => x.DistrictId == e.DistrictId); break;
                case PerkKinds.FreeNotices: yield return w => Perks.FreeNoticeLevel(w, "player", p.DistrictTypes.First()) == p.Level; break;
                default: throw new InvalidOperationException(p.Kind);
            }
        }
    }

    /// <summary>A district inside the perk's scope (chosen from the data, not hard coded per district).</summary>
    static string ProbeDistrict(PerkEntry e, PerkDef p) => p.Where switch
    {
        "anywhere" => Map.Districts.First(d => d.Id != e.DistrictId).Id,
        "thisDistrict" or "charactersAtDistrict" => e.DistrictId,
        "neighbours" or "thisAndNeighbours" => Map.Neighbours(e.DistrictId).First(),
        "districtTypes" or "types" => Map.Districts.First(d => p.DistrictTypes.Contains(d.DistrictType)).Id,
        "districts" => p.Districts.First(),
        _ => throw new InvalidOperationException(p.Where),
    };

    [Fact]
    public void ATie_HoldsNobody_SoThePerkIsOff()
    {
        var w = NewWorld(out _, out _);
        Hold(w, "player", "artisans_district", 60);
        Hold(w, "a", "artisans_district", 60);
        Assert.Empty(Perks.ChanceEffects(w, "player", "burglary", In("market")));
        Assert.Empty(Perks.ChanceEffects(w, "a", "burglary", In("market")));
    }

    [Fact]
    public void APerk_BelongsToTheHolderOnly_NotToAnotherGuild()
    {
        var w = NewWorld(out _, out _);
        Hold(w, "a", "artisans_district", 70);
        Assert.Empty(Perks.ChanceEffects(w, "player", "burglary", In("market")));
        Assert.Single(Perks.ChanceEffects(w, "a", "burglary", In("market")));
    }

    // ---- chanceBonus ----

    [Fact]
    public void ChanceBonus_Artisans_AddsTenToBurglaryAndHeistAnywhere_AndShowsAsAPerkLine()
    {
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "artisans_district");
        var burglary = Mission("burglary");
        var runner = RunnerFor(w, player, Succeeds());
        var perks = runner.ChancePerks(burglary, In("pearl"));
        var line = Assert.Single(perks);
        Assert.Equal("Perk: Artisans District +10", line.Text);
        var b = MissionChance.SuccessChance(MissionCatalogue.Default.Get("burglary"), new[] { player.Characters.First().Agent }, In("pearl"), perks);
        Assert.Equal(b.Base + b.RequirementsBonus + b.OptionalBonusTotal + b.ExtrasBonus + 10, b.Raw);
        Assert.Equal(10, b.PerksBonus);
        Assert.Equal("Perk: Artisans District +10", Assert.Single(b.Perks).Text);
        Assert.Single(runner.ChancePerks(Mission("heist"), In("market")));
        Assert.Empty(runner.ChancePerks(Mission("pickpocket"), In("market")));   // another mission
    }

    [Fact]
    public void ChanceBonus_IsAddedBeforeTheClamp()
    {
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "artisans_district");
        var def = MissionCatalogue.Default.Get("burglary") with { Requirements = Array.Empty<SkillRequirement>(), OptionalSkills = Array.Empty<string>(), BaseChance = 95 };
        var perks = RunnerFor(w, player, Succeeds()).ChancePerks(def, In("pearl"));
        var b = MissionChance.SuccessChance(def, new[] { player.Characters.First().Agent }, In("pearl"), perks);
        Assert.Equal(105, b.Raw);
        Assert.Equal(100, b.Total);
        Assert.Equal(60, MissionChance.SuccessChance(def with { BaseChance = 50 }, new[] { player.Characters.First().Agent }, In("pearl"), perks).Total);
    }

    [Fact]
    public void ChanceBonus_InTheResolvedResult_UsesThePerk()
    {
        var w = NewWorld(out var player, out _);
        var def = Mission("burglary") with { BaseChance = 50 };
        // A roll of 55 (percent) fails at chance 50 and succeeds at chance 60 (Artisans held).
        var off = Run(w, player, def, "market", new ScriptedRandom(new[] { 0.55 }, new[] { 90, 0 }));
        Assert.False(off.Success);
        Assert.Equal(50, off.Chance);
        var w2 = NewWorld(out var player2, out _);
        Hold(w2, "player", "artisans_district");
        var on = Run(w2, player2, def, "market", new ScriptedRandom(new[] { 0.55 }));
        Assert.True(on.Success);
        Assert.Equal(60, on.Chance);
        Assert.Equal("Perk: Artisans District +10", Assert.Single(on.Perks, p => p.Kind == PerkKinds.ChanceBonus).Text);
    }

    [Theory]
    [InlineData("smiths", "root_out_enemy_holding", "market", true)]
    [InlineData("smiths", "call_in_hit", "docks", true)]
    [InlineData("smiths", "burglary", "market", false)]
    [InlineData("pearl", "burglary", "pearl", true)]
    [InlineData("pearl", "heist", "pearl", true)]
    [InlineData("pearl", "burglary", "market", false)]       // Pearl's +20 is for missions IN Pearl
    [InlineData("docks", "smuggle_contraband", "marina", true)]
    [InlineData("docks", "make_contact_supplier", "docks", false)]
    [InlineData("watch_cliffs", "smuggle_contraband", "docks", true)]
    [InlineData("watch_cliffs", "smuggle_contraband", "marina", true)]
    [InlineData("watch_cliffs", "smuggle_contraband", "smugglers_shore", true)]
    [InlineData("watch_cliffs", "smuggle_contraband", "north_gate", false)]
    [InlineData("south_gate", "make_contact_supplier", "docks", true)]
    [InlineData("south_gate", "smuggle_contraband", "docks", false)]
    public void ChanceBonus_ScopeOfEachAcceptedEntry(string held, string mission, string where, bool applies)
    {
        var w = NewWorld(out _, out _);
        Hold(w, "player", held);
        var lines = Perks.ChanceEffects(w, "player", mission, In(where));
        Assert.Equal(applies, lines.Any(l => l.DistrictId == held));
    }

    [Fact]
    public void ChanceBonus_Amounts_AreTheAcceptedOnes()
    {
        var w = NewWorld(out _, out _);
        foreach (var (held, mission, where, amount) in new[]
                 {
                     ("artisans_district", "burglary", "market", 10), ("smiths", "call_in_hit", "market", 10), ("pearl", "heist", "pearl", 20),
                     ("docks", "smuggle_contraband", "market", 10), ("watch_cliffs", "smuggle_contraband", "docks", 10), ("south_gate", "make_contact_supplier", "market", 10),
                 })
        {
            Hold(w, "player", held);
            Assert.Equal(amount, Assert.Single(Perks.ChanceEffects(w, "player", mission, In(where)), l => l.DistrictId == held).Value);
            Hold(w, "player", held, 0);
        }
    }

    // ---- stacking ----

    [Fact]
    public void Stacking_TwoChancePerksAdd_AndTwoPayoutScalesMultiply()
    {
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "docks");              // +10 Smuggle anywhere
        Hold(w, "player", "watch_cliffs");       // +10 Smuggle at Docks
        var lines = Perks.ChanceEffects(w, "player", "smuggle_contraband", In("docks"));
        Assert.Equal(2, lines.Count);
        Assert.Equal(20, DistrictPerkTable.Sum(lines));
        Assert.Equal(1, Perks.ChanceEffects(w, "player", "smuggle_contraband", In("market")).Count);   // Watch Cliffs does not reach the Market
        var def = MissionCatalogue.Default.Get("smuggle_contraband") with { Requirements = Array.Empty<SkillRequirement>(), OptionalSkills = Array.Empty<string>(), BaseChance = 50 };
        Assert.Equal(70, MissionChance.SuccessChance(def, new[] { player.Characters.First().Agent, player.Characters.Last().Agent }, In("docks"), lines).Total);

        Hold(w, "player", "the_heights");   // blackmail and fence_items x1.5
        Hold(w, "player", "moonstone");     // blackmail x2
        var pay = Perks.PayoutEffects(w, "player", "blackmail", In("market"));
        Assert.Equal(2, pay.Count);
        Assert.Equal(3m, DistrictPerkTable.PayoutFactor(pay));
        Assert.Equal(1.5m, DistrictPerkTable.PayoutFactor(Perks.PayoutEffects(w, "player", "fence_items", In("slums"))));
    }

    [Fact]
    public void Stacking_FailureScorePerksAdd()
    {
        var w = NewWorld(out _, out _);
        Hold(w, "player", "ironhold");
        Hold(w, "player", "mist_view");
        var lines = Perks.FailureEffects(w, "player", In("mist_view"));
        Assert.Equal(2, lines.Count);
        Assert.Equal(20, DistrictPerkTable.Sum(lines));
        Assert.Equal(10, DistrictPerkTable.Sum(Perks.FailureEffects(w, "player", In("market"))));   // only Ironhold (anywhere)
    }

    // ---- failureScoreBonus ----

    [Fact]
    public void FailureScore_IronholdAddsTenAnywhere_ShownInTheResult_AndCappedAtHundred()
    {
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "ironhold");
        var res = Run(w, player, Mission("burglary") with { BaseChance = 0 }, "market", Fails(30));
        Assert.False(res.Success);
        Assert.Equal(40, res.Score);
        Assert.Equal("Perk: Ironhold +10", Assert.Single(res.Perks, p => p.Kind == PerkKinds.FailureScoreBonus).Text);
        Assert.False(res.SafehouseApplied);

        var w2 = NewWorld(out var player2, out _);
        Hold(w2, "player", "ironhold");
        var capped = Run(w2, player2, Mission("burglary") with { BaseChance = 0 }, "market", Fails(95));
        Assert.Equal(100, capped.Score);

        var w3 = NewWorld(out var player3, out _);   // not held: no change
        var off = Run(w3, player3, Mission("burglary") with { BaseChance = 0 }, "market", Fails(30));
        Assert.Equal(30, off.Score);
        Assert.Empty(off.Perks);
    }

    [Fact]
    public void FailureScore_MistView_ThisDistrictAndNeighboursOnly()
    {
        var w = NewWorld(out _, out _);
        Hold(w, "player", "mist_view");
        var neighbour = Map.Neighbours("mist_view").First();
        var far = Map.Districts.First(d => d.Id != "mist_view" && !Map.Neighbours("mist_view").Contains(d.Id)).Id;
        Assert.Single(Perks.FailureEffects(w, "player", In("mist_view")));
        Assert.Single(Perks.FailureEffects(w, "player", In(neighbour)));
        Assert.Empty(Perks.FailureEffects(w, "player", In(far)));
    }

    [Fact]
    public void FailureScore_Marina_OnlyCoastAndDocksTypeDistricts()
    {
        var w = NewWorld(out _, out _);
        Hold(w, "player", "marina");
        foreach (var d in Map.Districts)
        {
            bool expect = d.DistrictType is "Coast" or "Docks";
            Assert.Equal(expect, Perks.FailureEffects(w, "player", In(d.Id)).Count == 1);
        }
        Assert.Contains(Map.Districts, d => d.DistrictType == "Coast");
    }

    [Fact]
    public void FailureScore_PerkAddsAfterTheSafehouseBonus_AndStaysCapped()
    {
        var w = NewWorld(out var player, out _);
        w.AddHolding("player", new Holding("sh", Holding.SafehouseKind, Holding.SafehouseKind, "market"));
        Hold(w, "player", "ironhold");
        var res = Run(w, player, Mission("burglary") with { BaseChance = 0 }, "market", Fails(30));
        Assert.Equal(60, res.Score);             // 30 + 20 + 10
        Assert.True(res.SafehouseApplied);
        Assert.Equal(20, res.SafehouseBonus);
    }

    // ---- safehouseBonus ----

    [Fact]
    public void SafehouseBonus_Brambles_ReplacesTwentyWithThirty_OnlyForSafehousesInThatDistrict()
    {
        var w = NewWorld(out var player, out _);
        w.AddHolding("player", new Holding("sh_b", Holding.SafehouseKind, Holding.SafehouseKind, "the_brambles"));
        w.AddHolding("player", new Holding("sh_m", Holding.SafehouseKind, Holding.SafehouseKind, "market"));
        Hold(w, "player", "the_brambles");
        var here = Run(w, player, Mission("burglary") with { BaseChance = 0 }, "the_brambles", Fails(10));
        Assert.Equal(40, here.Score);
        Assert.Equal(30, here.SafehouseBonus);
        Assert.True(here.SafehouseApplied);
        Assert.Contains(here.Perks, p => p.Kind == PerkKinds.SafehouseBonus);
        var elsewhere = Run(w, player, Mission("burglary") with { BaseChance = 0 }, "market", Fails(10));
        Assert.Equal(30, elsewhere.Score);   // the Market Safehouse stays at +20 although the Brambles are held
        Assert.Equal(20, elsewhere.SafehouseBonus);
    }

    [Fact]
    public void SafehouseBonus_NeedsTheDistrictHeld_AndASafehouse()
    {
        var w = NewWorld(out var player, out _);
        w.AddHolding("player", new Holding("sh_b", Holding.SafehouseKind, Holding.SafehouseKind, "the_brambles"));
        var notHeld = Run(w, player, Mission("burglary") with { BaseChance = 0 }, "the_brambles", Fails(10));
        Assert.Equal(30, notHeld.Score);         // +20 only
        var w2 = NewWorld(out var player2, out _);
        Hold(w2, "player", "the_brambles");       // held, but no Safehouse: no bonus at all
        var none = Run(w2, player2, Mission("burglary") with { BaseChance = 0 }, "the_brambles", Fails(10));
        Assert.Equal(10, none.Score);
        Assert.False(none.SafehouseApplied);
    }

    // ---- payoutScale ----

    static int Earned(WorldState w, GuildRecord g, string missionId, string districtId, DistrictPerkTable? perks = null, Func<MissionDef, MissionDef>? tweak = null)
    {
        var def = Mission(missionId);
        if (tweak != null) def = tweak(def);
        int before = g.State!.Gold;
        var res = Run(w, g, def, districtId, Succeeds(), perks: perks);
        Assert.Equal(before + res.GoldGained, g.State!.Gold);
        return res.GoldGained;
    }

    static decimal TypeScale(string district) => PayoutScaleTable.Default.TypeScale(district, TypeOf(district));

    [Fact]
    public void PayoutScale_Moonstone_DoublesBlackmail_OnTopOfTheTypeMultiplier()
    {
        var w = NewWorld(out var player, out _);
        var reward = MissionCatalogue.Default.Get("blackmail").RewardGold;
        int plain = Earned(w, player, "blackmail", "moonstone");
        Assert.Equal((int)Math.Floor(reward * TypeScale("moonstone")), plain);
        Hold(w, "player", "moonstone");
        int perked = Earned(w, player, "blackmail", "moonstone");
        Assert.Equal((int)Math.Floor(reward * TypeScale("moonstone") * 2), perked);
    }

    [Fact]
    public void PayoutScale_HeightsAndOffMarket_OneAndAHalf_ForTheirMissionsOnly()
    {
        var w = NewWorld(out var player, out _);
        var fence = MissionCatalogue.Default.Get("fence_items").RewardGold;
        var blackmail = MissionCatalogue.Default.Get("blackmail").RewardGold;
        Hold(w, "player", "off_market");
        Assert.Equal((int)Math.Floor(fence * TypeScale("slums") * 1.5m), Earned(w, player, "fence_items", "slums"));
        Assert.Equal((int)Math.Floor(blackmail * TypeScale("market")), Earned(w, player, "blackmail", "market"));   // Off Market does not touch blackmail
        Hold(w, "player", "the_heights");
        Assert.Equal((int)Math.Floor(fence * TypeScale("slums") * 1.5m * 1.5m), Earned(w, player, "fence_items", "slums"));   // both: x1.5 x1.5
        Assert.Equal((int)Math.Floor(blackmail * TypeScale("market") * 1.5m), Earned(w, player, "blackmail", "market"));
    }

    [Fact]
    public void PayoutScale_Pearl_HasNoPayoutPerk_TheNobleTypeMultiplierIsTheTicket()
    {
        var pearl = Perks.For("pearl")!;
        Assert.DoesNotContain(pearl.Perks, p => p.Kind == PerkKinds.PayoutScale);
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "pearl");
        var reward = MissionCatalogue.Default.Get("burglary").RewardGold;
        Assert.Equal(reward * 2, Earned(w, player, "burglary", "pearl"));   // Noble x2, nothing more
    }

    // ---- controlGainBonus ----

    [Fact]
    public void ControlGain_CitadelAddsFive_ToBribeGuardsAnywhere()
    {
        var w = NewWorld(out var player, out _);
        Assert.Equal(10, Run(w, player, Mission("bribe_guards"), "market", Succeeds()).ControlGained);
        var w2 = NewWorld(out var player2, out _);
        Hold(w2, "player", "citadel");
        var res = Run(w2, player2, Mission("bribe_guards"), "market", Succeeds());
        Assert.Equal(15, res.ControlGained);
        Assert.Equal(15, w2.ControlOf("player", "market"));
        Assert.Equal("Perk: Citadel +5", Assert.Single(res.Perks, p => p.Kind == PerkKinds.ControlGainBonus).Text);
        var w3 = NewWorld(out var player3, out _);
        Hold(w3, "player", "citadel");
        Assert.Equal(5, Run(w3, player3, Mission("patrol"), "market", Succeeds()).ControlGained);   // Citadel is Bribe Guards only
    }

    [Fact]
    public void ControlGain_Bridge_IsFiftyPercent_ForPatrolInNeighbours_RoundedDown_EncodedAsUnitPercent()
    {
        var bridge = Perks.For("bridge")!.Perks.Single();
        Assert.True(bridge.Percent);
        Assert.Equal(50m, bridge.Value);
        var neighbour = Map.Neighbours("bridge").First();
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "bridge");
        var res = Run(w, player, Mission("patrol"), neighbour, Succeeds());
        Assert.Equal(7, res.ControlGained);   // 5 x 1.5 = 7.5, down
        Assert.Equal("Perk: Bridge +50%", Assert.Single(res.Perks, p => p.Kind == PerkKinds.ControlGainBonus).Text);
        var w2 = NewWorld(out var player2, out _);
        Hold(w2, "player", "bridge");
        Assert.Equal(5, Run(w2, player2, Mission("patrol"), "bridge", Succeeds()).ControlGained);   // the Bridge itself is not its own neighbour
        var far = Map.Districts.First(d => d.Id != "bridge" && !Map.Neighbours("bridge").Contains(d.Id)).Id;
        var w3 = NewWorld(out var player3, out _);
        Hold(w3, "player", "bridge");
        Assert.Equal(5, Run(w3, player3, Mission("patrol"), far, Succeeds()).ControlGained);
        var w4 = NewWorld(out var player4, out _);
        Assert.Equal(5, Run(w4, player4, Mission("patrol"), neighbour, Succeeds()).ControlGained);   // not held
    }

    [Fact]
    public void ControlGain_FlatAddsBeforeThePercentScale()
    {
        Assert.Equal(7, DistrictPerkTable.ControlGain(5, new[] { new PerkEffect("controlGainBonus", "bridge", "Bridge", 50, "", true) }));
        Assert.Equal(15, DistrictPerkTable.ControlGain(5, new[]
        {
            new PerkEffect("controlGainBonus", "a", "A", 5, ""), new PerkEffect("controlGainBonus", "b", "B", 50, "", true),
        }));   // (5 + 5) x 1.5
        Assert.Equal(0, DistrictPerkTable.ControlGain(0, new[] { new PerkEffect("controlGainBonus", "a", "A", 5, "") }));
    }

    // ---- xpScale ----

    static MissionDef XpJob() => new("xp_job", "XP job", Array.Empty<string>(), Array.Empty<SkillRequirement>(), 2, 5, 0) { BaseChance = 100 };

    [Fact]
    public void Xp_BigHill_AddsTwentyFivePercent_BeforeTheSplit_RoundedUpToHundredths()
    {
        int points = ExperienceRules.MissionPoints(XpJob());
        var w = NewWorld(out var player, out _);
        var plain = Run(w, player, XpJob(), "big_hill", Succeeds(), team: 2);
        decimal baseShare = ExperienceRules.Share(points, 2);
        Assert.All(plain.Participants, p => Assert.Equal(baseShare, p.Experience));

        var w2 = NewWorld(out var player2, out _);
        Hold(w2, "player", "big_hill");
        var boosted = Run(w2, player2, XpJob(), "big_hill", Succeeds(), team: 2);
        decimal expected = Math.Ceiling(points * 1.25m / 2 * 100m) / 100m;
        Assert.Equal(expected, boosted.Participants[0].Experience);
        Assert.Equal(expected, boosted.Participants[1].Experience);
        Assert.True(expected > baseShare);
        Assert.Equal("Perk: Big Hill +25% XP", Assert.Single(boosted.Perks, p => p.Kind == PerkKinds.XpScale).Text);
        Assert.Equal(points, boosted.ExperienceValue);   // the mission's own value is unchanged; the perk scales the shares
    }

    [Fact]
    public void Xp_BigHill_OnlyForCharactersLocatedAtBigHill()
    {
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "big_hill");
        var res = Run(w, player, XpJob(), "market", Succeeds(), team: 2);   // the characters are in the Market: no perk
        Assert.All(res.Participants, p => Assert.Equal(ExperienceRules.Share(ExperienceRules.MissionPoints(XpJob()), 2), p.Experience));
        Assert.Empty(res.Perks.Where(p => p.Kind == PerkKinds.XpScale));
    }

    [Fact]
    public void Xp_SharesRoundUp_ToHundredths_With25Percent()
    {
        // 3 points x 1.25 = 3.75 over 3 characters = 1.25; 3 points over 2 x 1.25 = 1.875 -> 1.88 (up).
        Assert.Equal(1.25m, ExperienceRules.Share(3, 3, 1.25m));
        Assert.Equal(1.88m, ExperienceRules.Share(3, 2, 1.25m));
        Assert.Equal(0.63m, ExperienceRules.Share(1, 2, 1.25m));
    }

    [Fact]
    public void Xp_AnywhereKind_AppliesToEveryCharacter_AndScalesMultiply()
    {
        var json = "{\"entries\":[{\"districtId\":\"big_hill\",\"label\":\"Big Hill\",\"perks\":[{\"kind\":\"xpScale\",\"where\":\"anywhere\",\"percent\":25}]}," +
                   "{\"districtId\":\"academy\",\"label\":\"Academy\",\"perks\":[{\"kind\":\"xpScale\",\"where\":\"anywhere\",\"percent\":100}]}]}";
        var table = DistrictPerkTable.FromJson(json);
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "big_hill");
        Assert.Equal(1.25m, DistrictPerkTable.XpFactor(table.XpEffects(w, "player", "market")));
        Hold(w, "player", "academy");
        Assert.Equal(2.5m, DistrictPerkTable.XpFactor(table.XpEffects(w, "player", null)));   // 1.25 x 2
        var res = Run(w, player, XpJob(), "market", Succeeds(), team: 2, perks: table);
        Assert.Equal(ExperienceRules.Share(ExperienceRules.MissionPoints(XpJob()), 2, 2.5m), res.Participants[0].Experience);
    }

    // ---- rivals, losing control, determinism ----

    [Fact]
    public void Rivals_GetThePerks_ThroughTheSameCode()
    {
        var w = NewWorld(out _, out var rival);
        Hold(w, "a", "artisans_district");
        var def = Mission("burglary") with { BaseChance = 50 };
        var res = Run(w, rival, def, "market", new ScriptedRandom(new[] { 0.55 }));
        Assert.True(res.Success);   // 55 < 60 only with the perk
        Assert.Equal(60, res.Chance);
        var w2 = NewWorld(out _, out var rival2);
        Hold(w2, "a", "moonstone");
        int gold = Earned(w2, rival2, "blackmail", "moonstone");
        Assert.Equal((int)Math.Floor(MissionCatalogue.Default.Get("blackmail").RewardGold * TypeScale("moonstone") * 2), gold);
        var w3 = NewWorld(out _, out var rival3);
        Hold(w3, "a", "ironhold");
        Assert.Equal(40, Run(w3, rival3, Mission("burglary") with { BaseChance = 0 }, "market", Fails(30)).Score);
    }

    [Fact]
    public void ThePerk_DisappearsTheMomentControlIsLost()
    {
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "artisans_district", 55);
        var runner = RunnerFor(w, player, Succeeds());
        var burglary = Mission("burglary");
        Assert.Single(runner.ChancePerks(burglary, In("market")));
        w.ChangeControl("player", "artisans_district", -6);   // 49, below the threshold
        Assert.Empty(runner.ChancePerks(burglary, In("market")));
        w.SetControl("player", "artisans_district", 50);
        Assert.Single(runner.ChancePerks(burglary, In("market")));
        w.SetControl("a", "artisans_district", 60);           // a rival takes the lead: the perk passes to them
        Assert.Empty(runner.ChancePerks(burglary, In("market")));
        Assert.Single(Perks.ChanceEffects(w, "a", "burglary", In("market")));
    }

    [Fact]
    public void ThePerk_IsReadAtResolution_NotAtStart()
    {
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "artisans_district");
        var def = Mission("burglary") with { BaseChance = 50 };
        var runner = RunnerFor(w, player, new ScriptedRandom(new[] { 0.55 }, new[] { 90, 0 }));
        Assert.True(runner.Start(def, new[] { player.Characters.First().Agent }, In("market"), GameDate.Start).Started);
        w.SetControl("player", "artisans_district", 10);      // control lost while the mission runs
        var res = Assert.Single(runner.Advance(GameDate.Start.AddDays(def.DurationDays)));
        Assert.Equal(50, res.Chance);
        Assert.False(res.Success);
    }

    [Fact]
    public void Determinism_TheSameSeedAndControlGiveTheSameResults()
    {
        MissionResult One()
        {
            var w = NewWorld(out var player, out _);
            Hold(w, "player", "artisans_district");
            Hold(w, "player", "ironhold");
            var def = Mission("burglary") with { BaseChance = 40 };
            return Run(w, player, def, "market", new Random(1234));
        }
        var a = One();
        var b = One();
        Assert.Equal((a.Success, a.Chance, a.Roll, a.Score, a.GoldGained, a.Outcome), (b.Success, b.Chance, b.Roll, b.Score, b.GoldGained, b.Outcome));
        Assert.Equal(a.Perks.Select(p => p.Text), b.Perks.Select(p => p.Text));
    }

    [Fact]
    public void NoPerksTable_ChangesNothing()
    {
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "ironhold");
        Hold(w, "player", "artisans_district");
        var res = Run(w, player, Mission("burglary") with { BaseChance = 0 }, "market", Fails(30), perks: DistrictPerkTable.None);
        Assert.Equal(30, res.Score);
        Assert.Empty(res.Perks);
    }

    [Fact]
    public void AMissionWithoutAWorld_HasNoPerks()
    {
        var guild = new GuildState(100, new[] { RivalFixtures.Member("x") });
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, Succeeds(), guild);
        Assert.Empty(runner.ChancePerks(Mission("burglary"), In("market")));
    }
}
