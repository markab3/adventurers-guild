using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// Owner statement 2026-12-31: "Traveler's Hearth grants Intel in a random district every month." Chosen (owner may change): +1 intel, in one
/// district drawn uniformly among the districts where the holder's intel is below 5, seeded; nothing when all are at 5; the Hearth's MOCK Inns gold (15)
/// was removed with the income table (card "payout by district"): it pays intel only. Applies to the player (shown on the month-end card) and to rivals (unreported). Data: <c>district_rewards.json</c>.
/// </summary>
public class TravellersHearthTests
{
    const string Hearth = "travellers_hearth";
    static readonly DistrictRewardTable Rewards = DistrictRewardTable.Default;
    static readonly DistrictIncomeTable Income = DistrictIncomeTable.Default;

    static MonthEnd Me(GuildRecord player, WorldState w) => new(player.State!, new Random(1), GameDate.Start, null, w, Rewards, Income);

    static int TotalIntel(WorldState w, string guild) => w.Districts.Sum(d => w.IntelOf(guild, d.Id));

    [Fact]
    public void ThePlayerHoldingTheHearth_EarnsNoGold_AndOneIntelInOneDistrict()
    {
        var (w, p, _, _) = PlannerFixtures.Hand(knowsMap: false);
        w.SetControl("player", Hearth, 60);
        int gold = p.State!.Gold;
        var r = Me(p, w).PayMonth(1, 1312);
        Assert.Equal(1, TotalIntel(w, "player"));
        var intel = Assert.Single(r.Rewards, x => x.GrantIntel > 0);
        Assert.Equal("Traveller's Hearth", intel.Label);
        Assert.Equal(1, intel.GrantIntel);
        var picked = w.Districts.Single(d => w.IntelOf("player", d.Id) == 1);
        Assert.Equal(picked.Name, intel.IntelDistrictName);
        // the Hearth pays intel only: no gold line for it (the income table is gone), and nothing for the HQ district either
        Assert.DoesNotContain(r.Rewards, x => x.DistrictId == Hearth && x.Gold > 0);
        Assert.Equal(0, r.RewardGold);
        Assert.Equal(gold + r.RewardGold - r.TotalPaid, p.State!.Gold);
    }

    [Fact]
    public void ARivalHoldingTheHearth_GetsTheSameIntel_AndNoGold_UnreportedToThePlayer()
    {
        var (w, p, a, _) = PlannerFixtures.Hand(knowsMap: false);
        w.SetControl("a", Hearth, 60);
        int aGold = a.State!.Gold;
        var r = Me(p, w).PayMonth(1, 1312);
        Assert.Equal(1, TotalIntel(w, "a"));
        Assert.Equal(0, TotalIntel(w, "player"));
        Assert.DoesNotContain(r.Rewards, x => x.GrantIntel > 0);   // not on the player's card
        Assert.Equal(aGold, a.State!.Gold);   // no gold for holding the Hearth
    }

    [Fact]
    public void WithoutControl_NoIntel_AndTheRewardEndsTheMonthAfterControlIsLost()
    {
        var (w, p, _, _) = PlannerFixtures.Hand(knowsMap: false);
        var me = Me(p, w);
        var none = me.PayMonth(1, 1312);
        Assert.Equal(0, TotalIntel(w, "player"));
        Assert.DoesNotContain(none.Rewards, x => x.GrantIntel > 0);
        w.SetControl("player", Hearth, 60);
        me.PayMonth(2, 1312);
        Assert.Equal(1, TotalIntel(w, "player"));
        w.SetControl("player", Hearth, 0);
        var lost = me.PayMonth(3, 1312);
        Assert.Equal(1, TotalIntel(w, "player"));   // nothing more
        Assert.DoesNotContain(lost.Rewards, x => x.GrantIntel > 0);
        w.SetControl("a", Hearth, 60);              // a rival's control gives the player nothing either
        me.PayMonth(4, 1312);
        Assert.Equal(1, TotalIntel(w, "player"));
    }

    [Fact]
    public void ControlBelowTheThreshold_GivesNoIntel()
    {
        var (w, p, _, _) = PlannerFixtures.Hand(knowsMap: false);
        w.SetControl("player", Hearth, RivalFixtures.Threshold - 1);
        Me(p, w).PayMonth(1, 1312);
        Assert.Equal(0, TotalIntel(w, "player"));
    }

    [Fact]
    public void ThePick_IsSeeded_SameWorldAndMonthGiveTheSameDistrict_AndMonthsDiffer()
    {
        string Run(int month)
        {
            var (w, p, _, _) = PlannerFixtures.Hand(knowsMap: false);
            w.SetControl("player", Hearth, 60);
            Me(p, w).PayMonth(month, 1312);
            return w.Districts.Single(d => w.IntelOf("player", d.Id) == 1).Id;
        }
        Assert.Equal(Run(1), Run(1));
        Assert.Equal(Run(7), Run(7));
        var picks = Enumerable.Range(1, 12).Select(Run).ToHashSet();
        Assert.True(picks.Count > 1, "twelve months should not all pick the same district");
    }

    [Fact]
    public void ThePick_NeverALevelFiveDistrict_WhileOthersExist_AndMayBeOneAlreadyKnown()
    {
        var (w, p, _, _) = PlannerFixtures.Hand(knowsMap: false);
        w.SetControl("player", Hearth, 60);
        var ids = w.Districts.Select(d => d.Id).ToList();
        foreach (var id in ids.Skip(3)) w.SetIntel("player", id, 5);   // only the first three are below 5
        w.SetIntel("player", ids[0], 2);                                // one of them already has intel
        var me = Me(p, w);
        var picked = new HashSet<string>();
        for (int m = 1; m <= 12; m++)
        {
            int before = TotalIntel(w, "player");
            me.PayMonth(m, 1312);
            Assert.Equal(before + 1, TotalIntel(w, "player"));
            foreach (var id in ids.Skip(3)) Assert.Equal(5, w.IntelOf("player", id));
        }
        Assert.Equal(2 + 12, ids.Take(3).Sum(id => w.IntelOf("player", id)));   // the 2 already there plus 12 draws, all inside the three open districts (room for 15)
    }

    [Fact]
    public void WhenEveryDistrictIsAtFive_NothingHappens()
    {
        var (w, p, _, _) = PlannerFixtures.Hand(knowsMap: false);
        w.SetControl("player", Hearth, 60);
        foreach (var d in w.Districts) w.SetIntel("player", d.Id, 5);
        var r = Me(p, w).PayMonth(1, 1312);
        Assert.Equal(5 * w.Districts.Count, TotalIntel(w, "player"));
        Assert.DoesNotContain(r.Rewards, x => x.GrantIntel > 0);   // no line on the card
        Assert.DoesNotContain(r.Rewards, x => x.DistrictId == Hearth);   // and no gold line either
    }

    [Fact]
    public void TheIntelGoesThroughTheSameApiAsGatherIntel_SoTheSnapshotIsTaken()
    {
        var (w, p, _, _) = PlannerFixtures.Hand(knowsMap: false);
        w.SetControl("player", Hearth, 60);
        Me(p, w).PayMonth(1, 1312);
        var picked = w.Districts.Single(d => w.IntelOf("player", d.Id) == 1);
        Assert.NotNull(w.SnapshotOf("player", picked.Id));   // level 1 reveals the holder: the snapshot exists
    }

    [Fact]
    public void ThePlayersWageDrops_AreUnchangedByTheHearth()
    {
        // The intel draw has its own seeded stream: the Random given to the month end still picks the same wage victims.
        Dictionary<string, int> Drops(bool hearth)
        {
            var (w, p, _, _) = PlannerFixtures.Hand(knowsMap: false);
            if (hearth) w.SetControl("player", Hearth, 60);
            var r = new MonthEnd(p.State!, new Random(5), GameDate.Start, null, w, Rewards, Income).PayMonth(1, 1312);
            return r.Dropped.ToDictionary(x => x.Id, x => 1);
        }
        Assert.Equal(Drops(false).Keys.OrderBy(x => x), Drops(true).Keys.OrderBy(x => x));
    }

    [Fact]
    public void FromJson_ReadsTheIntelKind_AndRefusesNonsense()
    {
        var t = DistrictRewardTable.FromJson("{\"rewards\":[{\"districtId\":\"x\",\"grantIntel\":2,\"randomDistrict\":true}]}");
        Assert.Equal(new DistrictReward("x", "x", 0, 0, 2, true), t.For("x"));
        Assert.Throws<FormatException>(() => DistrictRewardTable.FromJson("{\"rewards\":[{\"districtId\":\"x\",\"grantIntel\":1}]}"));   // intel needs randomDistrict
        Assert.Throws<FormatException>(() => DistrictRewardTable.FromJson("{\"rewards\":[{\"districtId\":\"x\",\"grantIntel\":-1,\"randomDistrict\":true}]}"));
    }

    [Fact]
    public void ACustomCityFile_GetsTheIntelOnlyForADistrictWithTheId_AndOtherInnsGetNothing()
    {
        Assert.Contains(CityMapDataTests.Map.Value.Districts, d => d.DistrictType == "Inns" && d.Id == Hearth);
        // a custom city's other Inns district has no reward entry (rewards are keyed by district id, not by type): nothing (no gold for an Inns district)
        var poly = new[] { new MapPoint(0, 0), new MapPoint(1, 0), new MapPoint(0, 1) };
        var other = new District("old_coaching_inn", "Old Coaching Inn", "Inn", "Inns", poly, new MapPoint(0, 0));
        Assert.Null(Rewards.For(other.Id));
        Assert.Equal(0, Income.For(other));
    }
}
