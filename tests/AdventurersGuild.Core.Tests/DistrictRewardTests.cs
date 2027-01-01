using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// The two owner-stated monthly district rewards (2026-12-29): the slums give 2 additional recruits per month, the docks 30 gold a
/// month; both need control at or above the territory threshold. Data in <c>Data/district_rewards.json</c>; ids from the shipped
/// map game/data/maps/tor_caelis.json. The test pool and wages are arbitrary, not game data.
/// </summary>
public class DistrictRewardTests
{
    const int Threshold = 50;
    static readonly WorldSettings Settings = new(Threshold, 100, 6);
    static CityMap Map => CityMapDataTests.Map.Value;
    static readonly DistrictRewardTable Table = DistrictRewardTable.Default;
    static readonly DistrictIncomeTable Income = DistrictIncomeTable.Default;   // the Docks 30 gold lives here now (moved from the reward table)

    static (WorldState World, GuildState Guild) Make(int gold, params int[] wages)
    {
        var members = wages.Select((w, i) => GuildStateTests.Member($"m{i}", w)).ToList();
        var guild = new GuildState(gold, members);
        var player = new GuildRecord(new GuildDefinition("player", "You", "8e44c9"), true, Array.Empty<GuildMember>(), guild);
        var rival = new GuildRecord(new GuildDefinition("a", "Alpha", "c0392b"), false, Array.Empty<GuildMember>());
        return (new WorldState(Map, Settings, new[] { player, rival }, 1, GameDate.Start), guild);
    }

    // ---- data ----

    [Fact]
    public void SlumsAndDocks_ExistInTheShippedMap()
    {
        Assert.NotNull(Map.Find("slums"));
        Assert.NotNull(Map.Find("docks"));
    }

    [Fact]
    public void TheTable_HasExactlyTheSlumsAndHearthEntries_AndDocksGoldIsInTheIncomeTable()
    {
        Assert.Equal(2, Table.Rewards.Count);   // the docks 30 gold moved to the income table (paid once, to every guild that holds it)
        Assert.Equal(new DistrictReward("slums", "Slums", 0, 2), Table.For("slums"));
        Assert.Equal(new DistrictReward("travellers_hearth", "Traveller's Hearth", 0, 0, 1, true), Table.For("travellers_hearth"));   // owner 2026-12-31: grants intel
        Assert.Null(Table.For("docks"));
        Assert.Equal(30, Income.For(Map.Find("docks")!));
        Assert.All(Table.Rewards, r => Assert.NotNull(Map.Find(r.DistrictId)));
    }

    [Fact]
    public void FromJson_RejectsBadData()
    {
        Assert.Throws<FormatException>(() => DistrictRewardTable.FromJson("{}"));
        Assert.Throws<FormatException>(() => DistrictRewardTable.FromJson("{\"rewards\":[{\"gold\":5}]}"));
        Assert.Throws<FormatException>(() => DistrictRewardTable.FromJson("{\"rewards\":[{\"districtId\":\"a\",\"gold\":-1}]}"));
        Assert.Throws<FormatException>(() => DistrictRewardTable.FromJson("{\"rewards\":[{\"districtId\":\"a\"},{\"districtId\":\"a\"}]}"));
    }

    // ---- control gives the reward; none gives nothing ----

    [Fact]
    public void ControllingDocks_AddsThirtyGold()
    {
        var (w, g) = Make(1000, 100);
        w.SetControl("player", "docks", 80);
        var r = new MonthEnd(g, new Random(1), GameDate.Start, null, w, Table, Income).PayMonth(1, 1312);
        Assert.Equal(1000 + 30 - 100, g.Gold);
        Assert.Equal(30, r.RewardGold);
        Assert.Equal(1000, r.GoldBefore);
        Assert.Equal(930, r.GoldAfter);
        Assert.Equal(0, r.ExtraRecruits);
        Assert.Equal("docks", Assert.Single(r.Rewards).DistrictId);
    }

    [Fact]
    public void ControllingSlums_GivesTwoExtraRecruits_AndNoGold()
    {
        var (w, g) = Make(1000, 100);
        w.SetControl("player", "slums", 80);
        var r = new MonthEnd(g, new Random(1), GameDate.Start, null, w, Table, Income).PayMonth(1, 1312);
        Assert.Equal(2, r.ExtraRecruits);
        Assert.Equal("Slums", r.ExtraRecruitSource);
        Assert.Equal(0, r.RewardGold);
        Assert.Equal(900, g.Gold);
    }

    [Fact]
    public void NoControl_NoReward()
    {
        var (w, g) = Make(1000, 100);
        // (the player holds nothing here that pays; the default 20 for a held reward-less district is covered by DefaultRewardTests)
        w.SetControl("a", "slums", 100);         // a rival's control gives the player nothing
        var r = new MonthEnd(g, new Random(1), GameDate.Start, null, w, Table, Income).PayMonth(1, 1312);
        Assert.Empty(r.Rewards);
        Assert.Equal(0, r.RewardGold);
        Assert.Equal(0, r.ExtraRecruits);
        Assert.Null(r.ExtraRecruitSource);
        Assert.Equal(900, g.Gold);
    }

    [Fact]
    public void WithoutAWorldOrTable_NoRewards()
    {
        var (w, g) = Make(1000, 100);
        w.SetControl("player", "docks", 100);
        var r = new MonthEnd(g, new Random(1), GameDate.Start).PayMonth(1, 1312);
        Assert.Empty(r.Rewards);
        Assert.Equal(900, g.Gold);
    }

    [Theory]
    [InlineData(Threshold - 1, false)]
    [InlineData(Threshold, true)]
    [InlineData(Threshold + 1, true)]
    public void ThresholdBoundary_AtOrAboveCounts(int control, bool rewarded)
    {
        var (w, g) = Make(1000, 100);
        w.SetControl("player", "docks", control);
        w.SetControl("player", "slums", control);
        var r = new MonthEnd(g, new Random(1), GameDate.Start, null, w, Table, Income).PayMonth(1, 1312);
        Assert.Equal(rewarded ? 30 : 0, r.RewardGold);
        Assert.Equal(rewarded ? 2 : 0, r.ExtraRecruits);
    }

    // ---- order: rewards first, then wages ----

    [Fact]
    public void DocksGold_IsCreditedBeforeWages_SoItCanSaveACharacter()
    {
        // wages 100 + 30 = 130; gold 110 would drop someone without the Docks' 30 (110 + 30 = 140 pays everyone).
        var (w, g) = Make(110, 100, 30);
        w.SetControl("player", "docks", 60);
        var r = new MonthEnd(g, new Random(1), GameDate.Start, null, w, Table, Income).PayMonth(1, 1312);
        Assert.Empty(r.Dropped);
        Assert.Equal(130, r.TotalPaid);
        Assert.Equal(10, g.Gold);

        var (w2, g2) = Make(110, 100, 30);   // no docks: someone leaves
        var r2 = new MonthEnd(g2, new Random(1), GameDate.Start, null, w2, Table, Income).PayMonth(1, 1312);
        Assert.NotEmpty(r2.Dropped);
    }

    // ---- two month ends in a row ----

    [Fact]
    public void TwoMonthEnds_PayTwice_AndEachOfferExtraRecruits()
    {
        var (w, g) = Make(1000, 100);
        w.SetControl("player", "docks", 60);
        w.SetControl("player", "slums", 60);
        var me = new MonthEnd(g, new Random(1), GameDate.Start, null, w, Table, Income);
        var results = me.OnDayAdvanced(new GameDate(59));   // 1 January to 1 March: January and February end
        Assert.Equal(2, results.Count);
        Assert.All(results, r => { Assert.Equal(30, r.RewardGold); Assert.Equal(2, r.ExtraRecruits); });
        Assert.Equal(1000 + 2 * (30 - 100), g.Gold);
        Assert.Equal(results[0].GoldAfter, results[1].GoldBefore);   // the second sees what the first left
    }

    [Fact]
    public void LosingControlBetweenMonths_StopsTheRewardTheNextMonth()
    {
        var (w, g) = Make(1000, 100);
        w.SetControl("player", "docks", 60);
        var me = new MonthEnd(g, new Random(1), GameDate.Start, null, w, Table, Income);
        Assert.Equal(30, me.PayMonth(1, 1312).RewardGold);
        w.LoseControl("docks", 20);   // 40, below the threshold
        Assert.Equal(0, me.PayMonth(2, 1312).RewardGold);
    }

    // ---- the hire list ----

    [Theory]
    [InlineData(false, 3)]
    [InlineData(true, 5)]
    public void NextHireList_IsThreeBase_PlusTwoFromTheSlums(bool controlSlums, int expected)
    {
        var (w, g) = Make(1000, 100);
        if (controlSlums) w.SetControl("player", "slums", 60);
        var r = new MonthEnd(g, new Random(1), GameDate.Start, null, w, Table, Income).PayMonth(1, 1312);
        var hires = MonthlyHires.Generate(r, 99, WorldFixtures.Pool, g);
        Assert.Equal(expected, hires.Count);
        Assert.Equal(3, hires.Count(c => c.Source == "City"));
        Assert.Equal(expected - 3, hires.Count(c => c.Source == "Slums"));
        Assert.All(hires.Take(3), c => Assert.Equal("City", c.Source));
    }

    [Fact]
    public void MonthlyHires_DifferEachMonth_AreReproducible_AndAvoidTheRoster()
    {
        var (w, g) = Make(1000, 100);
        w.SetControl("player", "slums", 60);
        var me = new MonthEnd(g, new Random(1), GameDate.Start, null, w, Table, Income);
        var jan = me.PayMonth(1, 1312);
        var feb = me.PayMonth(2, 1312);
        string Key(IEnumerable<HireCandidate> l) => string.Join("|", l.Select(c => c.Name + c.PortraitId));
        var a = MonthlyHires.Generate(jan, 5, WorldFixtures.Pool, g);
        Assert.Equal(Key(a), Key(MonthlyHires.Generate(jan, 5, WorldFixtures.Pool, g)));
        Assert.NotEqual(Key(a), Key(MonthlyHires.Generate(feb, 5, WorldFixtures.Pool, g)));
        Assert.DoesNotContain(a, c => g.Roster.Any(m => m.PortraitId == c.PortraitId));
    }

    // ---- New Game: a guild may start in the slums or docks ----

    [Theory]
    [InlineData("docks")]
    [InlineData("slums")]
    public void NewGame_StartingInARewardedDistrict_PaysAtTheFirstMonthEnd(string district)
    {
        var content = WorldFixtures.Content() with { Maps = MapCatalogue.FromDirectory(Path.GetDirectoryName(CityMapDataTests.FindUp(CityMapDataTests.MapFile))!) };
        NewGame? found = null;
        for (int seed = 0; seed < 2000 && found == null; seed++)
        {
            var g = new NewGameGenerator(new NewGameSettings(3, "tor_caelis", 1240, 4, seed), content).Generate();
            if (g.World.Player.Territories.Contains(district)) found = g;
        }
        Assert.NotNull(found);   // some seed starts the player there
        var world = found!.World;
        Assert.True(world.ControlOf("player", district) >= world.Settings.ControlThreshold);

        var guild = world.Player.State!;
        int goldBefore = guild.Gold;
        int wages = guild.TotalMonthlyWages;
        var me = new MonthEnd(guild, new Random(1), GameDate.Start, null, world, Table, Income);
        var r = Assert.Single(me.OnDayAdvanced(new GameDate(31)));   // 1 February: January ends
        Assert.Equal(district, Assert.Single(r.Rewards).DistrictId);
        if (district == "docks") { Assert.Equal(30, r.RewardGold); Assert.Equal(goldBefore + 30 - wages, guild.Gold); }
        else { Assert.Equal(2, r.ExtraRecruits); Assert.Equal(goldBefore - wages, guild.Gold); }
    }

    [Fact]
    public void NewGame_StartingElsewhere_PaysNoReward()
    {
        var g = WorldFixtures.Generate(3);
        var me = new MonthEnd(g.World.Player.State!, new Random(1), GameDate.Start, null, g.World, Table);
        Assert.Empty(Assert.Single(me.OnDayAdvanced(new GameDate(31))).Rewards);   // the test map has ids d0..d11
    }
}
