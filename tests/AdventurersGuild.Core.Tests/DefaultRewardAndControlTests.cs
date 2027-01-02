using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;
using Xunit.Abstractions;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// The monthly gold of a held district after the card "payout by district" (owner 2027-01-01: "Want to generally replace straight gold rewards for
/// district control."): the MOCK table and the default reward of 20 gold (owner 2026-12-30 and 2026-12-31, historic) are gone; only the Docks' 30
/// (owner 2026-12-29: "If you hold the docks you get 30 gold a month") remains. Data in <c>Data/district_income.json</c>.
/// </summary>
public class DefaultRewardTests
{
    readonly ITestOutputHelper _out;
    public DefaultRewardTests(ITestOutputHelper output) => _out = output;

    static CityMap Map => CityMapDataTests.Map.Value;
    static DistrictIncomeTable Income => DistrictIncomeTable.Default;

    [Fact]
    public void EveryDistrictsMonthlyGold_IsListed_AndOnlyTheDocksPays()
    {
        _out.WriteLine($"{"district",-18}{"type",-12}{"gold",6}  other reward");
        foreach (var d in Map.Districts)
        {
            var other = DistrictRewardTable.Default.For(d.Id);
            string extra = other == null ? "" : other.GrantIntel > 0 ? $"{other.GrantIntel} intel in a random district each month" : other.ExtraRecruits > 0 ? $"{other.ExtraRecruits} extra recruits each month" : "";
            _out.WriteLine($"{d.Id,-18}{d.DistrictType,-12}{Income.For(d),6}  {extra}");
        }
        Assert.Equal(new[] { "docks" }, Map.Districts.Where(d => Income.For(d) > 0).Select(d => d.Id));
        Assert.Equal(30, Income.For(Map.Find("docks")!));
        Assert.Equal(30, Map.Districts.Sum(Income.For));
        // The values the table used to pay are gone: Market 25, Noble 30, Pearl 40, the gates 30, the Hearth's Inns 15, Commons' default 20.
        foreach (var id in new[] { "market", "pearl", "north_gate", "main_gate", "south_gate", "travellers_hearth", "commons", "slums", "off_market", "citadel" })
            Assert.Equal(0, Income.For(Map.Find(id)!));
    }

    [Fact]
    public void TheTableHoldsOnlyTheOwnersDocks_NoOtherTypeNoOverrideNoDefault()
    {
        Assert.Equal(new[] { "Docks" }, Income.ByType.Keys);
        Assert.Equal(30, Income.ByType["Docks"]);
        Assert.Empty(Income.ByDistrict);
        string json = System.IO.File.ReadAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "AdventurersGuild.Core", "Data", "district_income.json"));
        Assert.DoesNotContain("defaultReward", json);
    }

    [Fact]
    public void AHeldDistrictWithNoReward_PaysNothing_ForThePlayerAndARival()
    {
        var (w, p, a, _) = PlannerFixtures.Hand();
        w.SetControl("player", "commons", 60);
        w.SetControl("a", "pearl", 60);
        Assert.Equal("player", w.HolderOf("commons")!.Id);
        Assert.DoesNotContain(Income.EarnedBy(w, "player"), i => i.DistrictId == "commons");
        Assert.Empty(Income.EarnedBy(w, "a"));
        var gold = p.State!.Gold;
        var r = new MonthEnd(p.State!, new Random(1), GameDate.Start, null, w, DistrictRewardTable.Default, Income).PayMonth(1, 1312);
        Assert.DoesNotContain(r.Rewards, x => x.DistrictId == "commons");
        Assert.Equal(0, r.RewardGold);
    }

    [Fact]
    public void TheDocks_PayThirty_ToThePlayerAndARivalAlike()
    {
        var (w, p, a, _) = PlannerFixtures.Hand();
        w.SetControl("player", "docks", 60);
        Assert.Contains(Income.EarnedBy(w, "player"), i => i.DistrictId == "docks" && i.Gold == 30);
        Assert.Empty(Income.EarnedBy(w, "a"));
        w.SetControl("player", "docks", 0);
        w.SetControl("a", "docks", 60);
        Assert.Contains(Income.EarnedBy(w, "a"), i => i.DistrictId == "docks" && i.Gold == 30);
        Assert.Empty(Income.EarnedBy(w, "player"));
    }

    [Fact]
    public void TheMonthEndCard_ListsOnlyTheDocks_WhenHeld()
    {
        var (w, p, _, _) = PlannerFixtures.Hand();
        w.SetControl("player", "docks", 60);
        w.SetControl("player", "market", 60);
        w.SetControl("player", "pearl", 60);
        var r = new MonthEnd(p.State!, new Random(1), GameDate.Start, null, w, DistrictRewardTable.Default, Income).PayMonth(1, 1312);
        Assert.Equal(new[] { "docks" }, r.Rewards.Where(x => x.Gold > 0).Select(x => x.DistrictId));
        Assert.Equal(30, r.RewardGold);
    }

    [Fact]
    public void ACustomCityFilesDistricts_WithNoRewardsListed_LoadAndPayNothing_AndTheTableIsDataDriven()
    {
        var park = Map.Find("commons")!;
        Assert.Equal(0, new DistrictIncomeTable().For(park));
        Assert.Equal(0, DistrictIncomeTable.FromJson("{}").For(park));
        Assert.Equal(0, DistrictIncomeTable.FromJson("{\"byType\":{}}").For(park));
        var poly = new[] { new MapPoint(0, 0), new MapPoint(1, 0), new MapPoint(0, 1) };
        Assert.Equal(0, Income.For(new District("nowhere", "Nowhere", "Nowhere", "Mystery", poly, new MapPoint(0, 0))));   // an unlisted type: no default
        var custom = DistrictIncomeTable.FromJson("{\"byType\":{\"Park\":7},\"byDistrict\":{\"market\":9}}");
        Assert.Equal(7, custom.For(park));
        Assert.Equal(9, custom.For(Map.Find("market")!));
        Assert.Throws<FormatException>(() => DistrictIncomeTable.FromJson("{\"defaultReward\":5,\"byType\":{\"Park\":-1}}"));
        Assert.Throws<FormatException>(() => DistrictIncomeTable.FromJson("{\"byType\":{\"Park\":\"x\"}}"));
        Assert.Throws<FormatException>(() => DistrictIncomeTable.FromJson("{\"byType\":{\"Mystery\":5}}", DistrictTypeCatalogue.Default));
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
