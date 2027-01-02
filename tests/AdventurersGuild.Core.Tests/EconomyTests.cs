using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// Owner statement 2026-12-30: "New rule - HQ grants 80 gold/month. Characters cost 20 gold/month plus 5 / month per level past 1."
/// (docs/features/guild-finances.md, REQ-053 and REQ-054). The numbers live in Data/wages.json and Data/holding_income.json.
/// </summary>
public class WageFormulaTests
{
    [Theory]
    [InlineData(1, 20)]
    [InlineData(2, 25)]
    [InlineData(4, 35)]
    [InlineData(5, 40)]
    [InlineData(12, 75)]
    [InlineData(100, 515)]   // no cap: level has no maximum
    public void TheWage_Is20Plus5PerLevelPast1(int level, int wage) => Assert.Equal(wage, WagePolicy.Default.For(level));

    [Fact]
    public void TheNumbers_AreReadFromTheDataFile()
    {
        Assert.Equal(new WagePolicy(20, 5), WagePolicy.Default);
        var other = WagePolicy.FromJson("{\"baseWage\": 10, \"perLevel\": 3}");
        Assert.Equal(10 + 3 * 4, other.For(5));
        Assert.Throws<FormatException>(() => WagePolicy.FromJson("{\"baseWage\": 10}"));
        Assert.Throws<FormatException>(() => WagePolicy.FromJson("{\"baseWage\": -1, \"perLevel\": 3}"));
        Assert.Throws<FormatException>(() => WagePolicy.FromJson("{\"baseWage\": 10, \"perLevel\": 2.5}"));
        Assert.Throws<ArgumentOutOfRangeException>(() => WagePolicy.Default.For(0));
    }

    [Fact]
    public void AMembersWage_IsComputedFromItsCurrentLevel_AndFollowsALevelUp()
    {
        var m = RivalFixtures.Member("a", ("Thievery", 1));
        Assert.Equal(20, m.MonthlyWage);
        m.Agent.Progress = m.Agent.Progress.RecordMission(true);   // a success at level 1 earns level 2
        Assert.Equal(2, m.Agent.Progress.Level);
        Assert.Equal(25, m.MonthlyWage);
    }

    [Fact]
    public void TotalWagesOfFourLevel1Characters_Is80_TheHqIncome()
    {
        // Observation, not a rule: the Headquarters income (80) pays exactly four starting characters.
        var g = new GuildState(0, Enumerable.Range(1, 4).Select(i => RivalFixtures.Member($"c{i}")));
        Assert.Equal(80, g.TotalMonthlyWages);
        Assert.Equal(HoldingIncomeTable.Default.For(Holding.HeadquartersKind), g.TotalMonthlyWages);
    }

    [Fact]
    public void AHireCandidate_ShowsTheLevel1Wage_AndTheHiredCharacterPaysIt()
    {
        var pool = new HirePool(
            Names: new CharacterNamePool(new[] { "A", "B" }, new[] { "C", "D" }, new[] { "x", "y", "z" }, TestGenders.Alternating), Skills: new[] { "S1" },
            StatMin: 5, StatMax: 9, SkillCountMin: 1, SkillCountMax: 1, SkillLevelMin: 1, SkillLevelMax: 1, FeeMin: 30, FeeMax: 40, PortraitCount: 6);
        var list = HireGenerator.Generate(5, pool, 2);
        Assert.Equal(5, list.Count);
        Assert.All(list, c => Assert.Equal(20, c.Wage));
        var g = new GuildState(1000);
        var hired = g.TryHire(list[0], "h1");
        Assert.True(hired.Hired);
        Assert.Equal(20, hired.Member!.MonthlyWage);
        Assert.Equal(1000 - list[0].Fee, g.Gold);   // the one-off fee is unchanged: it is not part of the wage rule
    }

    [Fact]
    public void ALevelUp_ChangesTheNextMonthEndPayment()
    {
        var a = RivalFixtures.Member("a", ("Thievery", 1));
        var g = new GuildState(1000, new[] { a, RivalFixtures.Member("b") });
        var me = new MonthEnd(g, new Random(1), GameDate.Start);
        var first = me.PayMonth(1, 1312);
        Assert.Equal(40, first.TotalPaid);                      // two level 1 characters
        a.Agent.Progress = a.Agent.Progress.RecordMission(true);   // level 2
        var second = me.PayMonth(2, 1312);
        Assert.Equal(45, second.TotalPaid);                     // 25 + 20
        Assert.Equal(1000 - 40 - 45, g.Gold);
    }

    [Fact]
    public void TheDropRule_WorksWithTheFormulaWages()
    {
        // Wages 20 + 25 + 35 = 80 due; gold 45 affords 20 + 25 (two characters) or 35 alone: drops continue while the rest costs more than the gold.
        var roster = new[] { GuildStateTests.Member("a", 20), GuildStateTests.Member("b", 25), GuildStateTests.Member("c", 35) };
        var g = new GuildState(45, roster);
        var r = new MonthEnd(g, new Random(2), GameDate.Start).PayMonth(1, 1312);
        Assert.Equal(80, r.TotalDue);
        Assert.NotEmpty(r.Dropped);
        Assert.True(r.TotalPaid <= 45);
        Assert.Equal(g.TotalMonthlyWages, r.TotalPaid);
        Assert.Equal(45 - r.TotalPaid, g.Gold);
        // Putting the last dropped character back would not have been affordable (dropping stopped as soon as it could).
        Assert.True(r.TotalPaid + r.Dropped.Last().MonthlyWage > 45);
    }

    [Fact]
    public void ARivalPaysTheSameFormulaWages()
    {
        var (w, _, a, _) = RivalFixtures.World(0, 1000, null, new[] { RivalFixtures.Member("a1"), RivalFixtures.Member("a2") });
        a.Characters[1].Agent.Progress = a.Characters[1].Agent.Progress.RecordMission(true);   // level 2 -> 25
        Assert.Equal(45, a.State!.TotalMonthlyWages);
        var me = new RivalMonthEnd(w, RivalSettings.Default with { RivalsHire = false }, WorldFixtures.Pool, DistrictRewardTable.Default, new Random(1));
        var r = me.Pay(1, 1312).Single(x => x.GuildId == "a");
        Assert.Equal(45, r.Paid);
        // 1000 - 45 wages - 20 for the level-up that character has pending (rival level-ups cost 20 gold since 2027-01-01).
        Assert.Equal(1000 - 45 - ProgressionSettings.Default.LevelUpGold, a.Gold);
    }
}

public class HeadquartersIncomeTests
{
    static readonly HoldingIncomeTable Holdings = HoldingIncomeTable.Default;
    static readonly DistrictIncomeTable Districts = DistrictIncomeTable.Default;

    static MonthEnd Me(GuildState g, WorldState w, bool districts = false) =>
        new(g, new Random(1), GameDate.Start, null, w, DistrictRewardTable.Default, districts ? Districts : null, null, Holdings);

    static (WorldState w, GuildRecord p, GuildRecord a, GuildRecord b) World()
    {
        var (w, p, a, b) = RivalFixtures.World(1000, 1000, new[] { RivalFixtures.Member("p1") }, new[] { RivalFixtures.Member("a1") }, new[] { RivalFixtures.Member("b1") });
        // Each guild's Headquarters in a district nobody earns income from (Slums and Park pay 0), so the 80 stands alone.
        w.AddHolding("player", new Holding("player_hq", Holding.HeadquartersKind, Holding.HeadquartersName, "slums"));
        w.AddHolding("a", new Holding("a_hq", Holding.HeadquartersKind, Holding.HeadquartersName, "slums"));
        w.AddHolding("b", new Holding("b_hq", Holding.HeadquartersKind, Holding.HeadquartersName, "slums"));
        return (w, p, a, b);
    }

    [Fact]
    public void TheAmountIsData_Headquarters80_AndNothingElseEarns()
    {
        Assert.Equal(80, Holdings.For(Holding.HeadquartersKind));
        Assert.Equal(0, Holdings.For(Holding.StorehouseKind));
        Assert.Equal(0, Holdings.For(Holding.SafehouseKind));
        var other = HoldingIncomeTable.FromJson("{\"byKind\": {\"Headquarters\": 5, \"Safehouse\": 7}}");
        Assert.Equal(7, other.For("Safehouse"));
        Assert.Throws<FormatException>(() => HoldingIncomeTable.FromJson("{}"));
        Assert.Throws<FormatException>(() => HoldingIncomeTable.FromJson("{\"byKind\": {\"Headquarters\": -1}}"));
    }

    [Fact]
    public void ThePlayerAndEveryRival_Earn80AMonth_BeforeWages()
    {
        var (w, p, a, b) = World();
        var r = Me(p.State!, w).PayMonth(1, 1312);
        Assert.Equal(80, r.RewardGold);
        Assert.Equal(1000, r.GoldBefore);
        Assert.Equal(1000 + 80 - 20, r.GoldAfter);   // + HQ, - one level 1 wage
        Assert.Equal(1080, a.State!.Gold);           // the rivals' wages are paid by RivalMonthEnd, not here
        Assert.Equal(1080, b.State!.Gold);
    }

    [Fact]
    public void TheCard_ListsAHeadquartersLine_ThatReadsPlus80Gold()
    {
        var (w, p, _, _) = World();
        var r = Me(p.State!, w).PayMonth(1, 1312);
        var line = Assert.Single(r.Rewards);
        Assert.Equal("Headquarters", line.Label);
        Assert.Equal(80, line.Gold);
        Assert.Equal("Headquarters: +80 gold", $"{line.Label}: +{line.Gold:N0} gold");   // the form ResultToasts.MonthLines prints
    }

    [Fact]
    public void ItIsCreditedBeforeTheWages_SoItCanHelpPayThem()
    {
        var (w, p, _, _) = World();
        p.State!.Pay(1000 - 5);   // 5 gold left, one wage of 20 due: only the 80 saves the character
        var r = Me(p.State!, w).PayMonth(1, 1312);
        Assert.Empty(r.Dropped);
        Assert.Equal(5 + 80 - 20, p.State!.Gold);
    }

    [Fact]
    public void AGuildWithoutAHeadquarters_EarnsNothing()
    {
        var (w, p, _, _) = RivalFixtures.World(1000, 1000, new[] { RivalFixtures.Member("p1") });
        var r = Me(p.State!, w).PayMonth(1, 1312);
        Assert.Equal(0, r.RewardGold);
        Assert.Empty(r.Rewards);
        Assert.Equal(1000 - 20, p.State!.Gold);
    }

    [Fact]
    public void ADestroyedHeadquarters_StopsTheIncome()
    {
        var (w, p, a, _) = World();
        // Each also owns a Safehouse, so losing the Headquarters does not eliminate the guild.
        w.AddHolding("player", new Holding("player_safehouse", Holding.SafehouseKind, "Safehouse", "slums"));
        w.AddHolding("a", new Holding("a_safehouse", Holding.SafehouseKind, "Safehouse", "slums"));
        var me = Me(p.State!, w);
        Assert.Equal(80, me.PayMonth(1, 1312).RewardGold);
        Assert.Equal(1080, a.State!.Gold);

        Assert.True(w.DestroyHolding("player", "player_hq"));
        Assert.True(w.DestroyHolding("a", "a_hq"));
        Assert.True(p.IsStanding && a.IsStanding);
        var r = me.PayMonth(2, 1312);
        Assert.Equal(0, r.RewardGold);
        Assert.Empty(r.Rewards);
        Assert.Equal(1080, a.State!.Gold);   // the rival earned nothing the second month
        Assert.Equal(1000 + 80 - 20 - 20, p.State!.Gold);
    }

    [Fact]
    public void ItStacksWithAHeldDistrictIncome_WithoutDoubleCounting()
    {
        var (w, p, a, _) = RivalFixtures.World(1000, 1000, new[] { RivalFixtures.Member("p1") }, new[] { RivalFixtures.Member("a1") });
        // Headquarters in the Docks (income 30): the guild that holds the Docks earns both the 30 and the 80.
        w.AddHolding("player", new Holding("player_hq", Holding.HeadquartersKind, Holding.HeadquartersName, "docks"));
        w.AddHolding("a", new Holding("a_hq", Holding.HeadquartersKind, Holding.HeadquartersName, "market"));
        w.SetControl("player", "docks", 60);
        w.SetControl("a", "market", 60);
        var r = Me(p.State!, w, districts: true).PayMonth(1, 1312);
        Assert.Equal(new[] { "docks", "player_hq" }, r.Rewards.Select(x => x.DistrictId).OrderBy(x => x).ToArray());
        Assert.Equal(30 + 80, r.RewardGold);
        Assert.Equal(1000 + 110 - 20, p.State!.Gold);
        Assert.Equal(1000 + 80, a.State!.Gold);   // the rival: its Headquarters 80 only (holding the Market pays no gold)
    }

    [Fact]
    public void AnHqInADistrictThatTheGuildDoesNotHold_StillPaysTheHeadquartersIncome()
    {
        var (w, p, _, _) = RivalFixtures.World(1000, 1000, new[] { RivalFixtures.Member("p1") });
        w.AddHolding("player", new Holding("player_hq", Holding.HeadquartersKind, Holding.HeadquartersName, "docks"));
        var r = Me(p.State!, w, districts: true).PayMonth(1, 1312);   // no control of the Docks: no 30, but the 80
        Assert.Equal(80, r.RewardGold);
        Assert.Equal("Headquarters", Assert.Single(r.Rewards).Label);
    }

    [Fact]
    public void AnEliminatedRival_HasNoHoldingsLeft_SoItEarnsNothing()
    {
        var (w, p, a, _) = World();
        w.DestroyHolding("a", "a_hq");   // its only holding: eliminated through the elimination path
        Assert.False(a.IsStanding);
        Me(p.State!, w).PayMonth(1, 1312);
        Assert.Equal(1000, a.State!.Gold);
    }
}
