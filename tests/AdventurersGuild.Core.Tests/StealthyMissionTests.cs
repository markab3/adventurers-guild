using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// Card "Infamy makes stealthy missions harder, intel makes them easier" (docs/features/mission-resolution.md, infamy.md, intel-levels.md).
/// Owner 2027-01-02: "Infamy makes stealthy missions harder. Intel makes them easier." Chosen readings (owner may change, MOCK): a mission
/// flag <c>stealthy</c>; -2 points per point of the acting guild's infamy and +4 per level of its own intel in the mission's district, for
/// stealthy missions only, added before the 0 to 100 clamp. The amounts live in the data (<c>settings.infamyPerPoint</c>, <c>intelPerLevel</c>).
/// </summary>
public class StealthyMissionTests
{
    static readonly string[] StealthyIds =
    {
        "pickpocket", "burglary", "heist", "blackmail", "make_contact_supplier", "smuggle_contraband", "purchase_contraband",
        "tail_agent", "call_in_hit", "assassinate_official", "gather_intel",
        // the district missions that are stealthy (2027-01-02); Bribe Officials, Launder the Evidence, Broker a Stolen-Goods Auction are not
        "loosen_tongues", "raid_a_shipment", "hide_loot_in_the_kilns", "rob_a_merchant_prince", "learn_the_confessional", "rob_the_collection_plate",
        "steal_a_rare_tome", "steal_archive_records", "jailbreak", "steal_the_armoury_keys", "explore_the_tunnels",
    };

    static CityMap Map => CityMapDataTests.Map.Value;
    static MissionDistrict In(string id) => new(id, Map.Find(id)!.DistrictType);
    static MissionSettings Settings => MissionCatalogue.Default.Settings;

    static WorldState NewWorld(out GuildRecord player, out GuildRecord rival)
    {
        var (w, p, a, _) = RivalFixtures.World(500, 500,
            new[] { RivalFixtures.Member("p1"), RivalFixtures.Member("p2") },
            new[] { RivalFixtures.Member("a1"), RivalFixtures.Member("a2") });
        player = p;
        rival = a;
        return w;
    }

    static MissionRunner RunnerFor(WorldState w, GuildRecord g, Random rng, DistrictPerkTable? perks = null)
    {
        var runner = new MissionRunner(Settings, rng, g.State!, w, g.IsPlayer ? null : g.Id);
        runner.Perks = perks ?? DistrictPerkTable.None;
        return runner;
    }

    static void SetInfamy(GuildState g, int value) => g.ChangeInfamy(value - g.Infamy);

    /// <summary>A shipped mission with no requirements, no optional skills and a fixed base so the terms can be read off the total.</summary>
    static MissionDef Plain(string id, int baseChance = 50) =>
        MissionCatalogue.Default.Get(id) with
        {
            Requirements = Array.Empty<SkillRequirement>(), OptionalSkills = Array.Empty<string>(), BaseChance = baseChance, TeamMin = 1,
            DistrictTypes = Array.Empty<string>(), DistrictIds = Array.Empty<string>(), ExcludeDistrictIds = Array.Empty<string>(),
            NeedsTarget = null, ProducesHolding = null,
        };

    static ChanceBreakdown Breakdown(MissionRunner runner, GuildRecord g, MissionDef m, string district) =>
        MissionChance.SuccessChance(m, new[] { g.Characters.First().Agent }, In(district), runner.ChancePerks(m, In(district)), runner.StealthyTerms(m, In(district)));

    // ---- the data ----

    [Fact]
    public void TheMockData_HasTheAmounts_AndTheStealthySetIsExactlyTheChosenEleven_PlusTheStealthyDistrictMissions()
    {
        Assert.Equal(2, Settings.InfamyPerPoint);
        Assert.Equal(4, Settings.IntelPerLevel);
        var stealthy = MissionCatalogue.Default.Missions.Where(m => m.Stealthy).Select(m => m.Id).OrderBy(x => x).ToList();
        Assert.Equal(StealthyIds.OrderBy(x => x).ToList(), stealthy);
        foreach (var id in new[] { "root_out_enemy_holding", "patrol", "shakedown", "bribe_guards", "fence_items", "establish_storehouse", "establish_safehouse", "scry", "bribe_officials", "launder_the_evidence", "broker_stolen_goods_auction" })
            Assert.False(MissionCatalogue.Default.Get(id).Stealthy, id);
    }

    [Fact]
    public void EveryMission_IsEitherStealthyOrNot_AndOnlyStealthyOnesGetBothTerms()
    {
        var w = NewWorld(out var player, out _);
        SetInfamy(player.State!, 3);
        w.SetIntel("player", "market", 2);
        var runner = RunnerFor(w, player, new Random(1));
        foreach (var m in MissionCatalogue.Default.Missions)
        {
            var terms = runner.StealthyTerms(m, In("market"));
            var b = MissionChance.SuccessChance(m, new[] { player.Characters.First().Agent }, In("market"), null, terms);
            if (StealthyIds.Contains(m.Id))
            {
                Assert.True(m.Stealthy, m.Id);
                Assert.NotNull(terms);
                Assert.Equal(-6, terms!.InfamyEffect);
                Assert.Equal(8, terms.IntelEffect);
                Assert.Equal("Infamy -6 (infamy 3)", b.Stealthy!.InfamyText);
                Assert.Equal("Intel +8 (level 2)", b.Stealthy.IntelText);
                Assert.Equal(b.Base + b.RequirementsBonus + b.OptionalBonusTotal + b.ExtrasBonus + 2, b.Raw);
            }
            else
            {
                Assert.False(m.Stealthy, m.Id);
                Assert.Null(terms);
                Assert.Null(b.Stealthy);
                Assert.Equal(b.Base + b.RequirementsBonus + b.OptionalBonusTotal + b.ExtrasBonus, b.Raw);   // neither term
            }
        }
    }

    // ---- the terms ----

    [Theory]
    [InlineData(0, 0, 50)]
    [InlineData(10, 0, 30)]    // infamy 10: -20
    [InlineData(0, 5, 70)]     // intel 5: +20
    [InlineData(10, 5, 50)]    // both at the top cancel
    [InlineData(5, 3, 52)]     // the worked example: -10 + 12 = +2
    [InlineData(3, 2, 52)]     // -6 + 8
    public void Stealthy_InfamyAndIntel_AddTheirTerms_ToTheBase(int infamy, int intel, int expected)
    {
        var w = NewWorld(out var player, out _);
        SetInfamy(player.State!, infamy);
        w.SetIntel("player", "market", intel);
        var runner = RunnerFor(w, player, new Random(1));
        var b = Breakdown(runner, player, Plain("burglary"), "market");
        Assert.Equal(expected, b.Raw);
        Assert.Equal(expected, b.Total);
        Assert.Equal(-2 * infamy, b.Stealthy!.InfamyEffect);
        Assert.Equal(4 * intel, b.Stealthy.IntelEffect);
    }

    [Fact]
    public void NonStealthy_IsUnchanged_AtAnyInfamyAndIntel()
    {
        var w = NewWorld(out var player, out _);
        SetInfamy(player.State!, 10);
        w.SetIntel("player", "market", 5);
        var runner = RunnerFor(w, player, new Random(1));
        var b = Breakdown(runner, player, Plain("patrol"), "market");
        Assert.Equal(50, b.Total);
        Assert.Null(b.Stealthy);
    }

    [Fact]
    public void TheTermsAreTheDistrictsIntel_NotAnotherDistricts()
    {
        var w = NewWorld(out var player, out _);
        w.SetIntel("player", "market", 5);
        var runner = RunnerFor(w, player, new Random(1));
        Assert.Equal(70, Breakdown(runner, player, Plain("burglary"), "market").Total);
        Assert.Equal(50, Breakdown(runner, player, Plain("burglary"), "docks").Total);
    }

    [Fact]
    public void TheTotalIsClamped_AtBothEnds()
    {
        var w = NewWorld(out var player, out _);
        var runner = RunnerFor(w, player, new Random(1));
        SetInfamy(player.State!, 10);
        var low = Breakdown(runner, player, Plain("burglary", baseChance: 10), "market");   // 10 - 20
        Assert.Equal(-10, low.Raw);
        Assert.Equal(0, low.Total);
        SetInfamy(player.State!, 0);
        w.SetIntel("player", "market", 5);
        var high = Breakdown(runner, player, Plain("burglary", baseChance: 95), "market");   // 95 + 20
        Assert.Equal(115, high.Raw);
        Assert.Equal(100, high.Total);
    }

    [Fact]
    public void AtInfamy0AndIntel0_TheOwnersWorkedExamplesAreUnchanged()
    {
        // mission-resolution.md worked examples: the stealthy terms at 0 and 0 add nothing, for a stealthy and a non-stealthy mission.
        var heist = ResolutionFixtures.Mock("heist") with { OptionalSkills = new[] { "Stealth" } };
        var team = new[]
        {
            ResolutionFixtures.Agent("a", ("Lockpicking", 3), ("Intimidation", 1), ("Stealth", 1)), ResolutionFixtures.Agent("b"),
            ResolutionFixtures.Agent("c"), ResolutionFixtures.Agent("d"),
        };
        var zero = new StealthyTerms(0, 0, 0, 0);
        var plain = MissionChance.SuccessChance(heist, team, ResolutionFixtures.Any);
        var with0 = MissionChance.SuccessChance(heist, team, ResolutionFixtures.Any, null, zero);
        Assert.Equal(105, plain.Raw);
        Assert.Equal(100, plain.Total);
        Assert.Equal(plain.Raw, with0.Raw);
        Assert.Equal(plain.Total, with0.Total);
        var gather = ResolutionFixtures.NoOpt("gather_intel");
        Assert.Equal(80, MissionChance.SuccessChance(gather, new[] { ResolutionFixtures.Agent("a", ("Gather Information", 1)) }, ResolutionFixtures.Any, null, zero).Total);
        var patrol = ResolutionFixtures.Mock("patrol");
        Assert.Equal(50, MissionChance.SuccessChance(patrol, new[] { ResolutionFixtures.Agent("a") }, ResolutionFixtures.Any, null, zero).Total);   // not stealthy: the terms are ignored
    }

    [Fact]
    public void ANonStealthyMission_IgnoresTermsPassedToIt()
    {
        var patrol = ResolutionFixtures.Mock("patrol");
        var b = MissionChance.SuccessChance(patrol, new[] { ResolutionFixtures.Agent("a") }, ResolutionFixtures.Any, null, new StealthyTerms(10, -20, 0, 0));
        Assert.Equal(50, b.Total);
        Assert.Null(b.Stealthy);
    }

    [Fact]
    public void TermsFor_NeedsAStealthyMission_AndReadsTheSettings()
    {
        var custom = new MissionSettings(1, 1, 1, 3, 7);
        var t = MissionChance.TermsFor(Plain("burglary"), custom, 4, 2)!;
        Assert.Equal(-12, t.InfamyEffect);
        Assert.Equal(14, t.IntelEffect);
        Assert.Null(MissionChance.TermsFor(Plain("patrol"), custom, 4, 2));
    }

    [Fact]
    public void TheTextOfAZeroEffect_IsReadable()
    {
        var t = new StealthyTerms(0, 0, 0, 0);
        Assert.Equal("Infamy 0 (infamy 0)", t.InfamyText);
        Assert.Equal("Intel 0 (level 0)", t.IntelText);
    }

    // ---- perks, the roll and rivals ----

    [Fact]
    public void Perks_StackWithTheTerms_BeforeTheClamp()
    {
        var w = NewWorld(out var player, out _);
        w.SetControl("player", "artisans_district", RivalFixtures.Threshold);   // Artisans District: +10 to Burglary and Heist
        SetInfamy(player.State!, 3);
        w.SetIntel("player", "pearl", 2);
        var runner = RunnerFor(w, player, new Random(1), DistrictPerkTable.Default);
        var b = Breakdown(runner, player, Plain("burglary"), "pearl");
        Assert.Equal(10, b.PerksBonus);
        Assert.Equal(50 + 10 - 6 + 8, b.Raw);
        Assert.Equal(62, b.Total);
    }

    [Fact]
    public void TheResolvedChance_UsesTheTerms_AtResolution_ForThePlayer()
    {
        var w = NewWorld(out var player, out _);
        SetInfamy(player.State!, 4);
        w.SetIntel("player", "market", 1);
        var runner = RunnerFor(w, player, new ScriptedRandom(new[] { 0.0 }));
        var m = Plain("burglary");
        Assert.True(runner.Start(m, new[] { player.Characters.First().Agent }, In("market"), GameDate.Start).Started);
        var r = Assert.Single(runner.Advance(GameDate.Start.AddDays(m.DurationDays)));
        Assert.Equal(50 - 8 + 4, r.Chance);
    }

    [Fact]
    public void Rivals_GetBothTerms_FromTheirOwnInfamyAndTheirOwnIntel()
    {
        var w = NewWorld(out var player, out var rival);
        SetInfamy(rival.State!, 6);
        SetInfamy(player.State!, 0);
        w.SetIntel(rival.Id, "market", 3);
        w.SetIntel("player", "market", 5);   // the player's intel must not help the rival
        var runner = RunnerFor(w, rival, new ScriptedRandom(new[] { 0.0 }));
        var b = Breakdown(runner, rival, Plain("pickpocket"), "market");
        Assert.Equal(-12, b.Stealthy!.InfamyEffect);
        Assert.Equal(12, b.Stealthy.IntelEffect);
        Assert.Equal(50, b.Total);
        var m = Plain("pickpocket");
        Assert.True(runner.Start(m, new[] { rival.Characters.First().Agent }, In("market"), GameDate.Start).Started);
        Assert.Equal(50, Assert.Single(runner.Advance(GameDate.Start.AddDays(m.DurationDays))).Chance);
        // the same mission for the player at the same places: its own infamy 0 and intel 5
        var pr = RunnerFor(w, player, new Random(1));
        Assert.Equal(70, Breakdown(pr, player, Plain("pickpocket"), "market").Total);
    }

    [Fact]
    public void ARivalAtInfamy10_KeepsAPositiveChance_OnEveryStealthyMission_WithTheShippedNumbers()
    {
        // The lowest shipped base is 50, so infamy 10 (-20) never reaches 0: a rival at the cap can still succeed.
        foreach (var m in MissionCatalogue.Default.Missions.Where(m => m.Stealthy))
        {
            var t = MissionChance.TermsFor(m, Settings, 10, 0)!;
            Assert.True(m.BaseChance + t.Total > 0, m.Id);
        }
    }

    // ---- the loader ----

    const string Band = "\"failureBands\":[{\"outcome\":\"CleanGetaway\",\"upTo\":100}]";
    const string SettingsJson = "\"settings\":{\"woundedDays\":1,\"imprisonedDays\":1,\"controlLossAmount\":1,\"infamyPerPoint\":2,\"intelPerLevel\":4}";

    static string One(string stealthyField) =>
        "{" + SettingsJson + ",\"missions\":[{\"id\":\"a\",\"name\":\"A\"," + stealthyField + "\"teamMin\":1,\"durationDays\":1,\"baseChance\":50,\"rewardGold\":0," + Band + "}]}";

    [Fact]
    public void Loader_ReadsTheFlag_AndRejectsAMissingOrNonBooleanFlag()
    {
        Assert.True(MissionCatalogue.FromJson(One("\"stealthy\":true,")).Get("a").Stealthy);
        Assert.False(MissionCatalogue.FromJson(One("\"stealthy\":false,")).Get("a").Stealthy);
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(One("")));
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(One("\"stealthy\":\"yes\",")));
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(One("\"stealthy\":1,")));
    }

    [Fact]
    public void Loader_RequiresTheTwoAmounts_AndRejectsNegativeOnes()
    {
        string ok = One("\"stealthy\":true,");
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(ok.Replace(",\"infamyPerPoint\":2", "")));
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(ok.Replace(",\"intelPerLevel\":4", "")));
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(ok.Replace("\"infamyPerPoint\":2", "\"infamyPerPoint\":-1")));
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(ok.Replace("\"intelPerLevel\":4", "\"intelPerLevel\":-1")));
        var zero = MissionCatalogue.FromJson(ok.Replace("\"infamyPerPoint\":2", "\"infamyPerPoint\":0").Replace("\"intelPerLevel\":4", "\"intelPerLevel\":0"));
        Assert.Equal(0, zero.Settings.InfamyPerPoint);   // the mechanic can be switched off from the data alone
    }

    [Fact]
    public void TheAmountsComeFromTheData_NotFromCode()
    {
        var w = NewWorld(out var player, out _);
        SetInfamy(player.State!, 2);
        w.SetIntel("player", "market", 1);
        var runner = new MissionRunner(new MissionSettings(6, 10, 5, 5, 10), new Random(1), player.State!, w, null) { Perks = DistrictPerkTable.None };
        var b = Breakdown(runner, player, Plain("burglary"), "market");
        Assert.Equal(50 - 10 + 10, b.Raw);
    }
}
