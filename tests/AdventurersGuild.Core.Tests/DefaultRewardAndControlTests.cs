using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;
using Xunit.Abstractions;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// Owner statements: 2026-12-30 "Give districts with no control reward a default 40 gold/ month reward." (historic), replaced 2026-12-31 by
/// "Make default control reward 20 gold. Pearl stays 40. Docks and all gates are 30. Traveler's Hearth grants Intel in a random district every
/// month."; and 2026-12-30 "You must have control over a district to be able to establish Storehouse or Safehouse". Data in
/// <c>Data/district_income.json</c> (<c>defaultReward</c>).
/// </summary>
public class DefaultRewardTests
{
    readonly ITestOutputHelper _out;
    public DefaultRewardTests(ITestOutputHelper output) => _out = output;

    static CityMap Map => CityMapDataTests.Map.Value;
    static DistrictIncomeTable Income => DistrictIncomeTable.Default;

    [Fact]
    public void EveryDistrictsFinalMonthlyGoldAndReward_IsListed_AndOnlyCommonsReceivedTheDefault()
    {
        var received = new List<string>();
        _out.WriteLine($"{"district",-18}{"type",-12}{"table",6}{"final gold",12}  reward");
        foreach (var d in Map.Districts)
        {
            int table = Income.TableAmount(d), final = Income.For(d);
            string why = table > 0 ? "table" : Income.HasReward(d) ? "other reward (recruits)" : "DEFAULT";
            if (why == "DEFAULT") received.Add(d.Id);
            var other = DistrictRewardTable.Default.For(d.Id);
            string extra = other == null ? "" : other.GrantIntel > 0 ? $" + {other.GrantIntel} intel in a random district each month" : other.ExtraRecruits > 0 ? $" + {other.ExtraRecruits} extra recruits each month" : "";
            _out.WriteLine($"{d.Id,-18}{d.DistrictType,-12}{table,6}{final,12}  {why}{extra}");
        }
        _out.WriteLine($"default received by: {string.Join(", ", received)}; total of all districts: {Map.Districts.Sum(Income.For)}");
        Assert.Equal(20, Income.DefaultGold);
        Assert.Equal(new[] { "commons" }, received);
        Assert.Equal(20, Income.For(Map.Find("commons")!));
        Assert.Equal(0, Income.For(Map.Find("slums")!));     // the Slums have a reward (2 recruits): no default
        Assert.Equal(30, Income.For(Map.Find("docks")!));    // owner-stated, unchanged
        Assert.Equal(40, Income.For(Map.Find("pearl")!));    // "Pearl stays 40" (owner 2026-12-31)
        Assert.Equal(15, Income.For(Map.Find("travellers_hearth")!));   // keeps its Inns gold (chosen) and has a non-gold reward: no default
        Assert.All(Map.Districts, d => Assert.True(Income.For(d) > 0 || d.Id == "slums"));
    }

    [Fact]
    public void TheDefault_AppliesToAnyDistrictWithNoEntry_EvenOneOfAnUnlistedType()
    {
        var table = DistrictIncomeTable.FromJson("{\"defaultReward\":{\"gold\":20},\"byType\":{\"Park\":0}}");
        var poly = new[] { new MapPoint(0, 0), new MapPoint(1, 0), new MapPoint(0, 1) };
        Assert.Equal(20, table.For(new District("nowhere", "Nowhere", "Nowhere", "Mystery", poly, new MapPoint(0, 0))));   // no type entry, no override, no reward: the default
    }

    [Fact]
    public void AllThreeGates_AreThirtyEach_AndNamed()
    {
        var gates = new[] { "north_gate", "main_gate", "south_gate" };
        foreach (var id in gates)
        {
            var d = Map.Find(id)!;
            Assert.Equal("Gate", d.DistrictType);
            Assert.Equal(30, Income.For(d));
        }
        Assert.Equal(gates.OrderBy(x => x), Map.Districts.Where(d => d.DistrictType == "Gate").Select(d => d.Id).OrderBy(x => x));   // no other Gate district
    }

    [Fact]
    public void TheDefault_IsPaidToTheHolder_PlayerAndRivalAlike()
    {
        var (w, p, a, _) = PlannerFixtures.Hand();
        w.SetControl("player", "commons", 60);
        Assert.Contains(Income.EarnedBy(w, "player"), i => i.DistrictId == "commons" && i.Gold == 20);
        Assert.DoesNotContain(Income.EarnedBy(w, "a"), i => i.DistrictId == "commons");
        w.SetControl("player", "commons", 0);
        w.SetControl("a", "commons", 60);
        Assert.Contains(Income.EarnedBy(w, "a"), i => i.DistrictId == "commons" && i.Gold == 20);
        Assert.DoesNotContain(Income.EarnedBy(w, "player"), i => i.DistrictId == "commons");
    }

    [Fact]
    public void TheMonthEndCard_ListsTheDefaultLikeAnyDistrictIncome()
    {
        var (w, p, _, _) = PlannerFixtures.Hand();
        w.SetControl("player", "commons", 60);
        var before = p.State!.Gold;
        var r = new MonthEnd(p.State!, new Random(1), GameDate.Start, null, w, DistrictRewardTable.Default, Income).PayMonth(1, 1312);
        Assert.Contains(r.Rewards, x => x.DistrictId == "commons" && x.Gold == 20);
    }

    [Fact]
    public void TheDefault_AppliesToACustomCityFilesDistricts_AndIsDataDriven()
    {
        var park = Map.Find("commons")!;    // a Park district
        var market = Map.Find("market")!;
        var slums = Map.Find("slums")!;     // given a non-gold reward below
        var types = new Dictionary<string, int> { [market.DistrictType] = 25, [park.DistrictType] = 0, [slums.DistrictType] = 0 };
        var table = new DistrictIncomeTable(types, null, null, defaultGold: 20, districtsWithOtherReward: new[] { "slums" });
        Assert.Equal(20, table.For(park));
        Assert.Equal(25, table.For(market));
        Assert.Equal(0, table.For(slums));
        Assert.Equal(0, new DistrictIncomeTable(types).For(park));   // default 0: switched off
        var fromJson = DistrictIncomeTable.FromJson("{\"defaultReward\":{\"gold\":7},\"byType\":{\"Park\":0}}");
        Assert.Equal(7, fromJson.For(park));
        Assert.Throws<FormatException>(() => DistrictIncomeTable.FromJson("{\"defaultReward\":{\"gold\":-1},\"byType\":{\"Park\":0}}"));
        Assert.Throws<FormatException>(() => DistrictIncomeTable.FromJson("{\"defaultReward\":5,\"byType\":{\"Park\":0}}"));
    }
}

public class EstablishNeedsControlTests
{
    static CityMap Map => CityMapDataTests.Map.Value;

    [Fact]
    public void TheOffersListLockedWithTheReason_WhenTheGuildHoldsNothingThere_AndOpenWhenHeld()
    {
        var (w, _, _, _) = PlannerFixtures.Hand();
        var cat = MissionCatalogue.Default;
        foreach (var d in w.Districts.Where(d => d.Id != "potters_rise"))
            foreach (var o in MissionAvailability.For(cat, w, d).Where(o => o.Mission.ProducesHolding != null))
            {
                Assert.True(o.Locked, d.Id);
                Assert.Equal("Need control of this district", o.Requirement);
            }
        w.SetControl("player", "docks", 60);
        Assert.All(MissionAvailability.For(cat, w, Map.Find("docks")!).Where(o => o.Mission.ProducesHolding != null), o => Assert.False(o.Locked));
    }

    [Fact]
    public void TheDistrictLists_AreUnchanged_FiveStorehouse_And32Safehouse_WhenEveryDistrictIsHeld()
    {
        var (w, _, _, _) = PlannerFixtures.Hand();
        foreach (var d in w.Districts) { w.SetControl("a", d.Id, 0); w.SetControl("b", d.Id, 0); w.SetControl("player", d.Id, 80); }
        var offers = w.Districts.ToDictionary(d => d.Id, d => MissionAvailability.For(MissionCatalogue.Default, w, d));
        Assert.Equal(5, offers.Count(kv => kv.Value.Any(o => o.Mission.Id == "establish_storehouse")));
        Assert.Equal(32, offers.Count(kv => kv.Value.Any(o => o.Mission.Id == "establish_safehouse")));
        Assert.All(new[] { "citadel", "ironhold", "old_guard" }, id => Assert.DoesNotContain(offers[id], o => o.Mission.Id == "establish_safehouse"));
    }

    [Fact]
    public void ThePlayersHeadquartersDistrict_AllowsASafehouse_OnlyIfNotExcluded()
    {
        var (w, _, _, _) = PlannerFixtures.Hand();   // the player's HQ is potters_rise, held at 60
        var hq = MissionAvailability.For(MissionCatalogue.Default, w, Map.Find("potters_rise")!).Single(o => o.Mission.Id == "establish_safehouse");
        Assert.False(hq.Locked);
        w.SetControl("player", "citadel", 80);   // held but excluded: not listed at all
        Assert.DoesNotContain(MissionAvailability.For(MissionCatalogue.Default, w, Map.Find("citadel")!), o => o.Mission.Id == "establish_safehouse");
    }

    [Fact]
    public void ARivalWithGold_NeverStartsAnEstablish_WithOrWithoutControl()
    {
        var (w, _, a, _) = PlannerFixtures.Hand(aGold: 5000);
        var run = new PlannerFixtures.Run(w);
        run.Days(120);
        Assert.DoesNotContain(run.Started, s => s.Mission.ProducesHolding != null);
    }

    [Fact]
    public void ARivalRunner_IsRefusedWithoutControl_UsingTheSameRule()
    {
        var rm = RivalFixtures.Member("r1", ("Streetwise", 1));
        var (w, _, a, _) = RivalFixtures.World(playerGold: 500, rivalGold: 120, aRoster: new[] { rm });
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new ScriptedRandom(new[] { 0.0 }), a.State!, w, "a");
        var m = MissionCatalogue.Default.Get("establish_safehouse");
        var start = runner.Start(m, new[] { rm.Agent }, ResolutionFixtures.District(w, "docks"), GameDate.Start);
        Assert.False(start.Started);
        Assert.Equal("Need control of this district", start.Reason);
        Assert.Equal(120, a.State!.Gold);
    }
}
