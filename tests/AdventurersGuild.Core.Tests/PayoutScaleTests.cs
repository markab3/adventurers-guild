using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// Card "payout by district" (docs/features/district-rewards.md): a mission's reward gold is multiplied by its district type's scale (Noble x2,
/// Slums x0.5, every other type x1, MOCK, chosen) and rounded down, for every guild; Market's Shakedown pays x (0.5 + control / 100). Data:
/// <c>game/data/payout_scale.json</c>.
/// </summary>
public class PayoutScaleTests
{
    static CityMap Map => CityMapDataTests.Map.Value;
    static PayoutScaleTable Scale => PayoutScaleTable.Default;

    static decimal ExpectedTypeScale(string type) => type switch { "Noble" => 2m, "Slums" => 0.5m, _ => 1m };

    // ---- the table ----

    [Fact]
    public void TheShippedTable_HasTheChosenTypeMultipliers_AndEveryLegalTypeIsListed()
    {
        foreach (var t in DistrictTypeCatalogue.Default.Types)
        {
            Assert.True(Scale.ByType.ContainsKey(t.Id), $"no payout scale for type {t.Id}");
            Assert.Equal(ExpectedTypeScale(t.Id), Scale.ByType[t.Id]);
        }
        Assert.Equal(2m, Scale.ByType["Noble"]);
        Assert.Equal(0.5m, Scale.ByType["Slums"]);
        Assert.Empty(Scale.ByDistrict);
        var c = Assert.Single(Scale.ByControl);
        Assert.Equal(("shakedown", 0.5m, 0.01m), (c.MissionId, c.Base, c.PerControl));
        Assert.Equal(new[] { "market" }, c.DistrictIds);
    }

    [Fact]
    public void TheNumbersLiveInTheDataFile_NotInCode()
    {
        string root = FindRoot();
        string json = File.ReadAllText(Path.Combine(root, "game", "data", "payout_scale.json"));
        var fromFile = PayoutScaleTable.FromJson(json, DistrictTypeCatalogue.Default);
        Assert.Equal(Scale.ByType.OrderBy(k => k.Key), fromFile.ByType.OrderBy(k => k.Key));
        // A different file gives different payouts without touching code.
        var custom = PayoutScaleTable.FromJson("{\"byType\":{\"Market\":3},\"byDistrict\":{\"pearl\":5}}");
        Assert.Equal(300, custom.Apply(100, "pickpocket", "market", "Market", 0));
        Assert.Equal(500, custom.Apply(100, "burglary", "pearl", "Noble", 0));
        Assert.Equal(100, custom.Apply(100, "pickpocket", "docks", "Docks", 0));   // a type not listed pays x1
    }

    [Fact]
    public void ARewardIsRoundedDown_AndZeroStaysZero()
    {
        Assert.Equal(45, Scale.Apply(90, "pickpocket", "slums", "Slums", 0));
        Assert.Equal(22, Scale.Apply(45, "pickpocket", "slums", "Slums", 0));   // 22.5 down
        Assert.Equal(150, Scale.Apply(75, "burglary", "pearl", "Noble", 0));
        Assert.Equal(0, Scale.Apply(0, "pickpocket", "pearl", "Noble", 0));
        Assert.Equal(0, Scale.Apply(1, "pickpocket", "slums", "Slums", 0));     // 0.5 down
    }

    [Fact]
    public void TheTableIsValidatedAtLoad()
    {
        Assert.Throws<FormatException>(() => PayoutScaleTable.FromJson("{\"byType\":{\"Noble\":-1}}"));
        Assert.Throws<FormatException>(() => PayoutScaleTable.FromJson("{\"byType\":{\"Mystery\":2}}", DistrictTypeCatalogue.Default));
        Assert.Throws<FormatException>(() => PayoutScaleTable.FromJson("{\"byType\":{\"Noble\":\"x\"}}"));
        Assert.Throws<FormatException>(() => PayoutScaleTable.FromJson("{\"byControl\":[{\"missionId\":\"shakedown\",\"districtIds\":[],\"base\":0.5,\"perControl\":0.01}]}"));
        Assert.Throws<FormatException>(() => PayoutScaleTable.FromJson("{\"byControl\":[{\"missionId\":\"shakedown\",\"districtIds\":[\"market\"],\"base\":0.5}]}"));
        Assert.Throws<FormatException>(() => PayoutScaleTable.FromJson("[]"));
        Assert.Equal(1m, PayoutScaleTable.FromJson("{}").TypeScale("x", "Noble"));   // custom data without a table: every scale 1
    }

    // ---- applied at resolution, table driven over every district ----

    static (MissionRunner runner, WorldState w, GuildRecord guild, MissionAgent agent) Setup(string guildId)
    {
        var a = ResolutionFixtures.Member("a1");
        var (w, player, rival, _) = RivalFixtures.World(500, 500, new[] { ResolutionFixtures.Member("p1") }, new[] { a });
        var guild = guildId == "player" ? player : rival;
        var member = guild.Characters.First();
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new ScriptedRandom(new[] { 0.0 }), guild.State!, w, guildId == "player" ? null : guildId);
        return (runner, w, guild, member.Agent);
    }

    static MissionDef Job(int reward, string id = "test_job") =>
        new(id, "Test job", Array.Empty<string>(), Array.Empty<SkillRequirement>(), 1, 5, reward) { BaseChance = 100 };

    static int Earned(string guildId, string districtId, MissionDef mission, int control = -1)
    {
        var (runner, w, guild, agent) = Setup(guildId);
        if (control >= 0) w.SetControl(guildId, districtId, control);
        int before = guild.State!.Gold;
        var start = runner.Start(mission, new[] { agent }, ResolutionFixtures.District(w, districtId), GameDate.Start);
        Assert.True(start.Started, start.Reason);
        var result = Assert.Single(runner.Advance(GameDate.Start.AddDays(mission.DurationDays)));
        Assert.True(result.Success);
        Assert.Equal(before + result.GoldGained, guild.State!.Gold);
        return result.GoldGained;
    }

    [Fact]
    public void EveryDistrict_PaysItsTypeMultiplier_ForThePlayer()
    {
        foreach (var d in Map.Districts)
            Assert.Equal((int)Math.Floor(150 * ExpectedTypeScale(d.DistrictType)), Earned("player", d.Id, Job(150)));
    }

    [Fact]
    public void EveryDistrict_PaysItsTypeMultiplier_ForARivalToo()
    {
        foreach (var d in Map.Districts)
            Assert.Equal((int)Math.Floor(150 * ExpectedTypeScale(d.DistrictType)), Earned("a", d.Id, Job(150)));
    }

    [Fact]
    public void TheMultiplier_AppliesWhetherOrNotTheDistrictIsHeld()
    {
        Assert.Equal(300, Earned("player", "pearl", Job(150), control: 0));
        Assert.Equal(300, Earned("player", "pearl", Job(150), control: 80));   // held: no perk scales on this card, only the type
        Assert.Equal(75, Earned("player", "slums", Job(150), control: 0));
    }

    [Fact]
    public void NobleBurglary_PaysDouble_TheShippedMissionInPearl()
    {
        var burglary = MissionCatalogue.Default.Get("burglary") with { Requirements = Array.Empty<SkillRequirement>(), BaseChance = 100 };
        Assert.Equal(burglary.RewardGold * 2, Earned("player", "pearl", burglary));
        Assert.Equal(burglary.RewardGold, Earned("player", "the_heights", burglary));   // Residential x1
    }

    [Fact]
    public void AMissionWithNoReward_PaysNothing_InAnyDistrict()
    {
        Assert.Equal(0, Earned("player", "pearl", Job(0)));
    }

    // ---- Market's Shakedown grows with control ----

    [Theory]
    [InlineData(0, 45)]     // x0.5
    [InlineData(50, 90)]    // x1.0
    [InlineData(60, 99)]    // x1.1
    [InlineData(100, 135)]  // x1.5
    public void AShakedownInTheMarket_PaysWithTheGuildsControl(int control, int expected)
    {
        var shakedown = MissionCatalogue.Default.Get("shakedown");
        Assert.Equal(90, shakedown.RewardGold);   // the MOCK reward the expectations above are written for
        var m = shakedown with { Requirements = Array.Empty<SkillRequirement>(), BaseChance = 100 };
        Assert.Equal(expected, Earned("player", "market", m, control));
        Assert.Equal(expected, Earned("a", "market", m, control));   // a rival's own control, the same rule
    }

    [Fact]
    public void TheControlScale_IsTheActingGuildsOwn_NotTheHolders()
    {
        var (runner, w, guild, agent) = Setup("a");
        w.SetControl("player", "market", 100);   // the player holds the Market; the rival has none
        var m = MissionCatalogue.Default.Get("shakedown") with { Requirements = Array.Empty<SkillRequirement>(), BaseChance = 100 };
        Assert.True(runner.Start(m, new[] { agent }, ResolutionFixtures.District(w, "market"), GameDate.Start).Started);
        Assert.Equal(45, Assert.Single(runner.Advance(GameDate.Start.AddDays(m.DurationDays))).GoldGained);
    }

    [Fact]
    public void AShakedownElsewhere_HasNoControlScale_OnlyTheTypeMultiplier()
    {
        var m = MissionCatalogue.Default.Get("shakedown") with { Requirements = Array.Empty<SkillRequirement>(), BaseChance = 100 };
        Assert.Equal(90, Earned("player", "docks", m, 0));   // Docks type x1, no control scale
        Assert.Equal(90, Earned("player", "docks", m, 100));
        // Another mission in the Market keeps only the type multiplier.
        Assert.Equal(150, Earned("player", "market", Job(150), 0));
    }

    [Fact]
    public void AFailedMission_PaysNothing_WhateverTheScale()
    {
        var (w, _) = ResolutionFixtures.World(500, ResolutionFixtures.Member("p1"));
        var guild = w.Player.State!;
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new ScriptedRandom(new[] { 0.99 }, new[] { 100 }), guild, w);
        var m = Job(150) with { BaseChance = 10 };
        Assert.True(runner.Start(m, new[] { w.Player.Characters.First().Agent }, ResolutionFixtures.District(w, "pearl"), GameDate.Start).Started);
        var r = Assert.Single(runner.Advance(GameDate.Start.AddDays(m.DurationDays)));
        Assert.False(r.Success);
        Assert.Equal(0, r.GoldGained);
    }

    // ---- a small guild can live on the Headquarters and its missions (card item 3: no reward tuning was needed) ----

    [Fact]
    public void ATwoCharacterGuild_PaysItsWagesFromTheHeadquartersAlone_NobodyDropped_AndKeepsTheRest()
    {
        var (w, p, _, _) = RivalFixtures.World(0, 0, new[] { RivalFixtures.Member("p1"), RivalFixtures.Member("p2") }, new[] { RivalFixtures.Member("r1") });
        w.AddHolding("player", new Holding("player_hq", Holding.HeadquartersKind, Holding.HeadquartersName, "potters_rise"));
        var me = new MonthEnd(p.State!, new Random(1), GameDate.Start, null, w, DistrictRewardTable.Default, DistrictIncomeTable.Default, null, HoldingIncomeTable.Default);
        var r = me.PayMonth(1, 1312);
        Assert.Equal(40, r.TotalDue);
        Assert.Empty(r.Dropped);
        Assert.Equal(80, r.RewardGold);      // the Headquarters only: no district pays for being held
        Assert.Equal(80 - 40, p.State!.Gold);  // 40 left over for hiring and level-ups
    }

    static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AdventurersGuildCore.sln"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
