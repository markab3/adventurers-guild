using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// Card "Perk engine B" (docs/features/district-rewards.md, guild-finances.md, characters.md): district perks that change costs (costScale),
/// recovery times (recoveryScale), the monthly hire list (extraRecruits, extraCandidates) and notices (freeNotices). Data:
/// <c>game/data/district_perks.json</c>. A perk belongs to the district HELD (control 50 or more in these tests and the highest there), is read
/// at the moment it matters from the CURRENT control, for the player and every rival alike, and is never stored.
/// </summary>
public class PerkEngineBTests
{
    static CityMap Map => CityMapDataTests.Map.Value;
    static DistrictPerkTable Perks => DistrictPerkTable.Default;
    const int Threshold = RivalFixtures.Threshold;

    static MissionDistrict In(string id) => new(id, Map.Find(id)!.DistrictType);

    static GuildMember Worker(string id, int level = 1) =>
        new(id, id.ToUpperInvariant(), 7, new AbilityScores(10, 10, 10, 10, 10, 10),
            new CharacterProgression(level, 0, 0, 0, 0, new[] { new KeyValuePair<string, int>("Persuasion", 1), new KeyValuePair<string, int>("Streetwise", 1) }));

    static WorldState NewWorld(out GuildRecord player, out GuildRecord rival, int playerGold = 500, int rivalGold = 500, int level = 1)
    {
        var (w, p, a, _) = RivalFixtures.World(playerGold, rivalGold, new[] { Worker("p1", level), Worker("p2", level) }, new[] { Worker("a1", level), Worker("a2", level) });
        player = p;
        rival = a;
        return w;
    }

    static void Hold(WorldState w, string guildId, string districtId, int control = Threshold) => w.SetControl(guildId, districtId, control);

    static MissionRunner RunnerFor(WorldState w, GuildRecord g, Random rng) =>
        new(MissionCatalogue.Default.Settings, rng, g.State!, w, g.IsPlayer ? null : g.Id);

    static List<MissionAgent> Team(GuildRecord g, int n = 1) => g.Characters.Take(n).Select(c => c.Agent).ToList();

    /// <summary>A mission that always fails and always ends in one outcome (a test double: the catalogue would refuse such a table).</summary>
    static MissionDef FailsWith(FailureOutcome outcome) =>
        MissionCatalogue.Default.Get("patrol") with
        {
            Requirements = Array.Empty<SkillRequirement>(), OptionalSkills = Array.Empty<string>(), BaseChance = 0, TeamMin = 1,
            FailureBands = new[] { new FailureBand(outcome, 100) },
        };

    static Random Fails() => new ScriptedRandom(new[] { 0.999 }, new[] { 50, 0, 0 });

    static MissionResult Run(MissionRunner runner, GuildRecord g, MissionDef mission, string district)
    {
        foreach (var c in g.Characters) c.Agent.Status = CharacterStatus.Available;   // a test may run several failures with the same character
        var start = runner.Start(mission, Team(g), In(district), GameDate.Start);
        Assert.True(start.Started, start.Reason);
        return Assert.Single(runner.Advance(GameDate.Start.AddDays(mission.DurationDays)));
    }

    // ---- the shipped entries ----

    [Fact]
    public void TheShippedTable_HasTheTwelveEntriesOfThisCard_WithTheirAmountsInTheFile()
    {
        PerkDef Only(string id) => Assert.Single(Assert.IsType<PerkEntry>(Perks.For(id)).Perks);
        Assert.Equal((PerkKinds.CostScale, CostKinds.EstablishStorehouse, 0.5m), (Only("warehouse").Kind, Only("warehouse").Subject, Only("warehouse").Value));
        Assert.Equal((PerkKinds.CostScale, CostKinds.EstablishSafehouse, 0.5m), (Only("potters_rise").Kind, Only("potters_rise").Subject, Only("potters_rise").Value));
        Assert.Equal((PerkKinds.RecoveryScale, RecoveryStatuses.Wounded, 0.5m), (Only("temple").Kind, Only("temple").Subject, Only("temple").Value));
        Assert.Equal((PerkKinds.RecoveryScale, RecoveryStatuses.Wounded, 0.5m), (Only("commons").Kind, Only("commons").Subject, Only("commons").Value));
        Assert.Equal((PerkKinds.RecoveryScale, RecoveryStatuses.Imprisoned, 0.5m), (Only("old_guard").Kind, Only("old_guard").Subject, Only("old_guard").Value));
        Assert.Equal((PerkKinds.CostScale, CostKinds.Wages, 0.9m), (Only("south_shore").Kind, Only("south_shore").Subject, Only("south_shore").Value));
        Assert.Equal((PerkKinds.CostScale, CostKinds.LevelUpFee, 0.5m), (Only("academy").Kind, Only("academy").Subject, Only("academy").Value));
        Assert.Equal((PerkKinds.ExtraRecruits, 1, 1, RecruitSkills.Any), (Only("northreach").Kind, (int)Only("northreach").Value, Only("northreach").Level, Only("northreach").Skills));
        Assert.Equal((PerkKinds.ExtraRecruits, 1, 2, RecruitSkills.Second), (Only("the_stretch").Kind, (int)Only("the_stretch").Value, Only("the_stretch").Level, Only("the_stretch").Skills));
        Assert.Equal((PerkKinds.ExtraRecruits, 1, 1, RecruitSkills.Combat), (Only("basin").Kind, (int)Only("basin").Value, Only("basin").Level, Only("basin").Skills));
        Assert.Equal((PerkKinds.ExtraCandidates, 1), (Only("main_gate").Kind, (int)Only("main_gate").Value));
        var lighthouse = Only("north_lighthouse");
        Assert.Equal(PerkKinds.FreeNotices, lighthouse.Kind);
        Assert.Equal(2, lighthouse.Level);
        Assert.Equal(new[] { "Coast", "Docks" }, lighthouse.DistrictTypes);
    }

    [Theory]
    [InlineData("{\"kind\":\"costScale\",\"what\":\"rent\",\"factor\":0.5}", "entries[0].perks[0].what")]
    [InlineData("{\"kind\":\"costScale\",\"what\":\"wages\",\"factor\":0}", "entries[0].perks[0].factor")]
    [InlineData("{\"kind\":\"costScale\",\"what\":\"wages\"}", "entries[0].perks[0].factor")]
    [InlineData("{\"kind\":\"recoveryScale\",\"status\":\"dead\",\"factor\":0.5}", "entries[0].perks[0].status")]
    [InlineData("{\"kind\":\"recoveryScale\",\"status\":\"wounded\",\"factor\":-1}", "entries[0].perks[0].factor")]
    [InlineData("{\"kind\":\"extraRecruits\",\"count\":0,\"level\":1,\"skills\":\"any\"}", "entries[0].perks[0].count")]
    [InlineData("{\"kind\":\"extraRecruits\",\"count\":1,\"level\":1,\"skills\":\"all\"}", "entries[0].perks[0].skills")]
    [InlineData("{\"kind\":\"extraRecruits\",\"count\":1,\"level\":2,\"skills\":\"any\"}", "entries[0].perks[0].level")]
    [InlineData("{\"kind\":\"extraRecruits\",\"count\":1,\"level\":1,\"skills\":\"second\"}", "entries[0].perks[0].level")]
    [InlineData("{\"kind\":\"extraCandidates\"}", "entries[0].perks[0].count")]
    [InlineData("{\"kind\":\"freeNotices\",\"level\":1,\"where\":\"anywhere\"}", "entries[0].perks[0].level")]
    [InlineData("{\"kind\":\"freeNotices\",\"level\":2,\"where\":\"districtTypes\"}", "entries[0].perks[0].districtTypes")]
    [InlineData("{\"kind\":\"freeNotices\",\"level\":2,\"where\":\"thisDistrict\"}", "entries[0].perks[0].where")]
    public void APartBPerk_IsValidatedAtLoad_AndTheErrorNamesThePath(string perk, string path)
    {
        var json = "{\"entries\":[{\"districtId\":\"smiths\",\"label\":\"Smiths\",\"perks\":[" + perk + "]}]}";
        var ex = Assert.Throws<FormatException>(() => DistrictPerkTable.FromJson(json));
        Assert.Contains(path, ex.Message);
    }

    [Fact]
    public void ThePartBAmounts_LiveInTheFile_ADifferentFileChangesThem()
    {
        var json = "{\"entries\":[{\"districtId\":\"warehouse\",\"label\":\"Warehouse\",\"perks\":[{\"kind\":\"costScale\",\"what\":\"establishStorehouse\",\"factor\":0.25}]}]}";
        var table = DistrictPerkTable.FromJson(json);
        var w = NewWorld(out var p, out _);
        Hold(w, "player", "warehouse");
        Assert.Equal(12, table.Cost(w, "player", CostKinds.EstablishStorehouse, 50));
        Assert.Equal(25, Perks.Cost(w, "player", CostKinds.EstablishStorehouse, 50));
    }

    // ---- costs: Establish Storehouse (Warehouse) and Establish Safehouse (Potters' Rise) ----

    [Fact]
    public void TheWarehouse_HalvesEstablishStorehouse_ShownAndCharged()
    {
        var w = NewWorld(out var p, out _);
        var mission = MissionCatalogue.Default.Get("establish_storehouse");
        Assert.Equal(50, mission.Cost);
        var runner = RunnerFor(w, p, new ScriptedRandom(new[] { 0.0 }));

        Assert.Equal(50, runner.CostOf(mission));   // without control: the data cost
        Assert.Empty(runner.CostPerks(mission));
        Hold(w, "player", "warehouse", Threshold - 1);
        Assert.Equal(50, runner.CostOf(mission));

        Hold(w, "player", "warehouse");
        Assert.Equal(25, runner.CostOf(mission));   // the price the UI shows
        Assert.Equal("Perk: Warehouse x0.5", Assert.Single(runner.CostPerks(mission)).Text);
        var start = runner.Start(mission, Team(p), In("warehouse"), GameDate.Start);
        Assert.True(start.Started, start.Reason);
        Assert.Equal(500 - 25, p.State!.Gold);      // and the price that is charged
    }

    [Fact]
    public void WithoutTheWarehouse_EstablishStorehouseCostsTheFullPrice()
    {
        var w = NewWorld(out var p, out _);
        Hold(w, "player", "docks");   // holds the district it establishes in, but not the Warehouse
        var runner = RunnerFor(w, p, new ScriptedRandom(new[] { 0.0 }));
        Assert.True(runner.Start(MissionCatalogue.Default.Get("establish_storehouse"), Team(p), In("docks"), GameDate.Start).Started);
        Assert.Equal(500 - 50, p.State!.Gold);
    }

    [Fact]
    public void TheHalvedPrice_IsTheOneChecked_AgainstTheGold()
    {
        var w = NewWorld(out var p, out _, playerGold: 30);
        var mission = MissionCatalogue.Default.Get("establish_storehouse");
        Hold(w, "player", "docks");
        var runner = RunnerFor(w, p, new ScriptedRandom(new[] { 0.0 }));
        var refused = runner.Start(mission, Team(p), In("docks"), GameDate.Start);
        Assert.False(refused.Started);
        Assert.Equal("Not enough gold (need 50)", refused.Reason);
        Hold(w, "player", "warehouse");
        refused = runner.Start(mission, Team(p), In("docks"), GameDate.Start);
        Assert.True(refused.Started, refused.Reason);   // 25 is within 30 gold
        Assert.Equal(5, p.State!.Gold);
    }

    [Fact]
    public void PottersRise_HalvesEstablishSafehouse_AndOnlyThat()
    {
        var w = NewWorld(out var p, out _);
        var safehouse = MissionCatalogue.Default.Get("establish_safehouse");
        var storehouse = MissionCatalogue.Default.Get("establish_storehouse");
        var runner = RunnerFor(w, p, new ScriptedRandom(new[] { 0.0 }));
        Assert.Equal(50, runner.CostOf(safehouse));
        Hold(w, "player", "potters_rise", Threshold - 1);
        Assert.Equal(50, runner.CostOf(safehouse));
        Hold(w, "player", "potters_rise");
        Assert.Equal(25, runner.CostOf(safehouse));
        Assert.Equal("Perk: Potters' Rise x0.5", Assert.Single(runner.CostPerks(safehouse)).Text);
        Assert.Equal(50, runner.CostOf(storehouse));   // the Storehouse is the Warehouse's
        Hold(w, "player", "market");
        var start = runner.Start(safehouse, Team(p), In("market"), GameDate.Start);
        Assert.True(start.Started, start.Reason);
        Assert.Equal(475, p.State!.Gold);
    }

    [Fact]
    public void TheCostPerksAreRead_AtTheMomentOfPayment_NotStored()
    {
        var w = NewWorld(out var p, out _);
        Hold(w, "player", "warehouse");
        var runner = RunnerFor(w, p, new ScriptedRandom(new[] { 0.0 }));
        var mission = MissionCatalogue.Default.Get("establish_storehouse");
        Assert.Equal(25, runner.CostOf(mission));
        w.SetControl("player", "warehouse", 0);   // control lost: the perk stops at once
        Assert.Equal(50, runner.CostOf(mission));
    }

    [Fact]
    public void ARival_GetsTheCostPerk_ThroughTheSameCode()
    {
        var w = NewWorld(out _, out var a);
        var mission = MissionCatalogue.Default.Get("establish_storehouse");
        Hold(w, "a", "warehouse");
        var runner = RunnerFor(w, a, new ScriptedRandom(new[] { 0.0 }));
        Assert.Equal(25, runner.CostOf(mission));
        Assert.True(runner.Start(mission, Team(a), In("warehouse"), GameDate.Start).Started);
        Assert.Equal(475, a.State!.Gold);
        Assert.Equal(50, RunnerFor(w, w.Player, new ScriptedRandom(new[] { 0.0 })).CostOf(mission));   // the player does not hold it
    }

    [Fact]
    public void TheCostOfOtherMissions_IsUnchanged_ByAnyCostPerk()
    {
        var w = NewWorld(out var p, out _);
        foreach (var id in new[] { "warehouse", "potters_rise", "academy", "south_shore" }) Hold(w, "player", id);
        var runner = RunnerFor(w, p, new ScriptedRandom(new[] { 0.0 }));
        foreach (var m in MissionCatalogue.Default.Missions.Where(m => m.ProducesHolding == null))
            Assert.Equal(m.Cost, runner.CostOf(m));
    }

    // ---- the level-up fee (Academy) ----

    [Fact]
    public void TheAcademy_HalvesTheLevelUpFee_TwentyBecomesTen()
    {
        var w = NewWorld(out _, out _);
        Assert.Equal(20, ProgressionSettings.Default.LevelUpGold);
        Assert.Equal(20, LevelUps.FeeFor(w, "player"));
        Hold(w, "player", "academy", Threshold - 1);
        Assert.Equal(20, LevelUps.FeeFor(w, "player"));
        Hold(w, "player", "academy");
        Assert.Equal(10, LevelUps.FeeFor(w, "player"));
        Assert.Equal("Perk: Academy x0.5", Assert.Single(Perks.CostEffects(w, "player", CostKinds.LevelUpFee)).Text);
        Assert.Equal(20, LevelUps.FeeFor(w, "a"));   // a rival that does not hold it pays the full fee
    }

    static GuildMember WithPending(string id, int pending = 2) =>
        new(id, id.ToUpperInvariant(), 7, new AbilityScores(10, 10, 10, 10, 10, 10),
            new CharacterProgression(1 + pending, 0, 0, 0, pending, new[] { new KeyValuePair<string, int>("Persuasion", 1) }));

    [Fact]
    public void TheLevelUpScreen_ChargesTheDiscountedFee_OnSave()
    {
        var (w, p, _, _) = RivalFixtures.World(100, 0, new[] { WithPending("p1") });
        Hold(w, "player", "academy");
        var member = p.Characters[0];
        int fee = LevelUps.FeeFor(w, "player");
        var draft = new LevelUpDraft(member.Scores, member.Agent.Progress, SkillCatalogue.Default, p.State!.Gold, fee);
        Assert.Equal(10, draft.FeePerLevel);
        Assert.True(draft.Take("Thievery").Allowed);
        Assert.True(draft.Take("Stealth").Allowed);
        Assert.Equal(20, draft.Cost);   // two levels at 10
        Assert.True(LevelUps.Save(p.State!, member, draft, fee).Allowed);
        Assert.Equal(80, p.State!.Gold);
    }

    [Fact]
    public void WithoutTheAcademy_TheFeeIsTwenty_AndLosingItBeforeSaveChargesTheFullFee()
    {
        var (w, p, _, _) = RivalFixtures.World(100, 0, new[] { WithPending("p1", 1) });
        Hold(w, "player", "academy");
        var member = p.Characters[0];
        var draft = new LevelUpDraft(member.Scores, member.Agent.Progress, SkillCatalogue.Default, 100, LevelUps.FeeFor(w, "player"));
        draft.Take("Stealth");
        Assert.Equal(10, draft.Cost);
        w.SetControl("player", "academy", 0);   // lost while the screen was open: the price is read at the moment of payment
        Assert.True(LevelUps.Save(p.State!, member, draft, LevelUps.FeeFor(w, "player")).Allowed);
        Assert.Equal(80, p.State!.Gold);
    }

    [Fact]
    public void ARival_PaysTheDiscountedLevelUpFee_WhenItHoldsTheAcademy()
    {
        int GoldAfter(bool academy)
        {
            var (w, _, a, _) = RivalFixtures.World(0, 100, null, new[] { WithPending("a1", 1) });
            if (academy) Hold(w, "a", "academy");
            var me = new RivalMonthEnd(w, RivalSettings.Default with { RivalsHire = false }, WorldFixtures.Pool, DistrictRewardTable.Default, new Random(1));
            var r = Assert.Single(me.Pay(1, 1312), x => x.GuildId == "a");
            Assert.Equal(1, r.LevelUps!.SkillsTaken.Count);
            return a.State!.Gold;
        }
        // wages: level 2 = 25 gold; then the fee
        Assert.Equal(100 - 25 - 20, GoldAfter(false));
        Assert.Equal(100 - 25 - 10, GoldAfter(true));
    }

    // ---- wages (South Shore) ----

    [Fact]
    public void SouthShore_TakesTenPercentOffEachWage_RoundedDownPerCharacter()
    {
        var w = NewWorld(out var p, out _, level: 2);   // two level 2 characters: 25 each
        Assert.Equal(50, p.State!.TotalMonthlyWages);
        Hold(w, "player", "south_shore", Threshold - 1);
        Assert.Equal(50, p.State!.TotalMonthlyWages);
        Hold(w, "player", "south_shore");
        Assert.Equal(22, p.State!.WageOf(p.Characters[0]));   // 25 x 0.9 = 22.5 rounded down, per character
        Assert.Equal(44, p.State!.TotalMonthlyWages);         // not 45 (the total x 0.9 rounded down)
        Assert.Equal(25, p.Characters[0].MonthlyWage);        // the character's own wage is untouched: the discount is the guild's
    }

    [Fact]
    public void ACandidatesWage_IsShownWithTheDiscount()
    {
        var w = NewWorld(out var p, out _);
        var candidate = HireGenerator.Generate(3, WorldFixtures.Pool)[0];
        Assert.Equal(20, p.State!.ScaleWage(candidate.Wage));
        Hold(w, "player", "south_shore");
        Assert.Equal(18, p.State!.ScaleWage(candidate.Wage));
        Assert.Equal(22, p.State!.ScaleWage(25));
    }

    [Fact]
    public void TheMonthEnd_PaysTheDiscountedWages_AndStopsWhenControlIsLost()
    {
        var w = NewWorld(out var p, out _, level: 2);
        Hold(w, "player", "south_shore");
        var me = new MonthEnd(p.State!, new Random(1), GameDate.Start, null, w);
        var result = me.PayMonth(1, 1312);
        Assert.Equal(44, result.TotalDue);
        Assert.Equal(44, result.TotalPaid);
        Assert.Equal(500 - 44, p.State!.Gold);
        w.SetControl("player", "south_shore", 0);
        var next = me.PayMonth(2, 1312);
        Assert.Equal(50, next.TotalPaid);
    }

    [Fact]
    public void ARival_PaysTheDiscountedWages()
    {
        var w = NewWorld(out _, out var a, rivalGold: 200, level: 2);
        Hold(w, "a", "south_shore");
        var me = new RivalMonthEnd(w, RivalSettings.Default with { RivalsHire = false }, WorldFixtures.Pool, DistrictRewardTable.Default, new Random(1));
        var r = Assert.Single(me.Pay(1, 1312), x => x.GuildId == "a");
        Assert.Equal(44, r.Paid);
        Assert.Equal(200 - 44, a.State!.Gold);
    }

    [Fact]
    public void TheWagePerk_IsReadAtTheMomentOfPayment_SoDroppingForGoldUsesTheDiscount()
    {
        // 44 gold pays two level 2 characters only with the discount: nobody is dropped.
        var w = NewWorld(out var p, out _, playerGold: 44, level: 2);
        Hold(w, "player", "south_shore");
        var r = new MonthEnd(p.State!, new Random(1), GameDate.Start, null, w).PayMonth(1, 1312);
        Assert.Empty(r.Dropped);
        Assert.Equal(0, p.State!.Gold);
    }

    // ---- recovery times: wounded (Temple, Commons) and imprisoned (Old Guard) ----

    static int Days(MissionResult r) => r.Affected!.AvailableOn!.Value.DaysSinceStart - r.FinishedOn.DaysSinceStart;

    [Fact]
    public void TheTemple_HalvesTheWoundedTime()
    {
        var w = NewWorld(out var p, out _);
        Assert.Equal(30, MissionCatalogue.Default.Settings.WoundedDays);
        Assert.Equal(30, Days(Run(RunnerFor(w, p, Fails()), p, FailsWith(FailureOutcome.CharacterWounded), "market")));   // without control
        w.SetControl("player", "temple", Threshold - 1);
        var mission = FailsWith(FailureOutcome.CharacterWounded);
        Assert.Equal(30, Days(Run(RunnerFor(w, p, Fails()), p, mission, "market")));
        Hold(w, "player", "temple");
        var r = Run(RunnerFor(w, p, Fails()), p, mission, "market");
        Assert.Equal(15, Days(r));
        Assert.Contains(r.Perks, x => x.Kind == PerkKinds.RecoveryScale && x.Text == "Perk: Temple x0.5");
        Assert.Equal(StatusKind.Wounded, p.Characters[0].Status.Kind);
        Assert.Equal(r.Affected!.AvailableOn, p.Characters[0].Status.Until);
    }

    [Fact]
    public void TheCommons_HalvesTheWoundedTime_ButNotTheImprisonedTime()
    {
        var w = NewWorld(out var p, out _);
        Hold(w, "player", "commons");
        Assert.Equal(15, Days(Run(RunnerFor(w, p, Fails()), p, FailsWith(FailureOutcome.CharacterWounded), "market")));
        Assert.Equal(MissionCatalogue.Default.Settings.ImprisonedDays,
            Days(Run(RunnerFor(w, p, Fails()), p, FailsWith(FailureOutcome.CharacterCaptured), "market")));
    }

    [Fact]
    public void OldGuard_HalvesTheImprisonedTime_ButNotTheWoundedTime()
    {
        var w = NewWorld(out var p, out _);
        Assert.Equal(50, MissionCatalogue.Default.Settings.ImprisonedDays);
        Assert.Equal(50, Days(Run(RunnerFor(w, p, Fails()), p, FailsWith(FailureOutcome.CharacterCaptured), "market")));
        Hold(w, "player", "old_guard", Threshold - 1);
        Assert.Equal(50, Days(Run(RunnerFor(w, p, Fails()), p, FailsWith(FailureOutcome.CharacterCaptured), "market")));
        Hold(w, "player", "old_guard");
        var r = Run(RunnerFor(w, p, Fails()), p, FailsWith(FailureOutcome.CharacterCaptured), "market");
        Assert.Equal(25, Days(r));
        Assert.Equal(StatusKind.Imprisoned, p.Characters[0].Status.Kind);
        Assert.Equal(30, Days(Run(RunnerFor(w, p, Fails()), p, FailsWith(FailureOutcome.CharacterWounded), "market")));
    }

    [Fact]
    public void TwoRecoveryPerks_Multiply_ThirtyBecomesSevenAndAHalfRoundedUp()
    {
        var w = NewWorld(out var p, out _);
        Hold(w, "player", "temple");
        Hold(w, "player", "commons");
        var r = Run(RunnerFor(w, p, Fails()), p, FailsWith(FailureOutcome.CharacterWounded), "market");
        Assert.Equal(8, Days(r));   // 30 x 0.5 x 0.5 = 7.5, days round UP (gold rounds down)
        Assert.Equal(2, r.Perks.Count(x => x.Kind == PerkKinds.RecoveryScale));
    }

    [Fact]
    public void TheRecoveryDays_AreScaledWhenTheStatusIsSet_SoLosingControlLaterChangesNothing()
    {
        var w = NewWorld(out var p, out _);
        Hold(w, "player", "temple");
        var runner = RunnerFor(w, p, Fails());
        var r = Run(runner, p, FailsWith(FailureOutcome.CharacterWounded), "market");
        var until = r.Affected!.AvailableOn!.Value;
        w.SetControl("player", "temple", 0);
        Assert.Equal(until, p.Characters[0].Status.Until);   // the wound keeps its date
        runner.Advance(until);
        Assert.True(p.Characters[0].Status.IsAvailable);
    }

    [Fact]
    public void ARival_RecoversFaster_WithTheSamePerk()
    {
        var w = NewWorld(out _, out var a);
        Hold(w, "a", "old_guard");
        var r = Run(RunnerFor(w, a, Fails()), a, FailsWith(FailureOutcome.CharacterCaptured), "market");
        Assert.Equal(25, Days(r));
        var plain = Run(RunnerFor(w, w.Player, Fails()), w.Player, FailsWith(FailureOutcome.CharacterCaptured), "market");
        Assert.Equal(50, Days(plain));
    }

    [Fact]
    public void ScaleDays_RoundsUp_AndIsNeverBelowOneDay_AndNoPerkLeavesTheDaysAlone()
    {
        Assert.Equal(30, DistrictPerkTable.ScaleDays(30, Array.Empty<PerkEffect>()));
        var tiny = new[] { new PerkEffect(PerkKinds.RecoveryScale, "x", "X", 0.01m, "") };
        Assert.Equal(1, DistrictPerkTable.ScaleDays(30, tiny));
        Assert.Equal(0, DistrictPerkTable.ScaleCost(30, tiny));   // a cost can be free; a recovery cannot be instant
    }

    // ---- recruits and candidates ----

    [Fact]
    public void EachRecruitPerk_AddsOneCandidate_OnlyWhileTheDistrictIsHeld()
    {
        foreach (var (id, skills, level) in new[] { ("northreach", RecruitSkills.Any, 1), ("the_stretch", RecruitSkills.Second, 2), ("basin", RecruitSkills.Combat, 1), ("main_gate", RecruitSkills.Any, 1) })
        {
            var w = NewWorld(out _, out _);
            Assert.Empty(Perks.Recruits(w, "player"));
            Hold(w, "player", id, Threshold - 1);
            Assert.Empty(Perks.Recruits(w, "player"));
            Hold(w, "player", id);
            var one = Assert.Single(Perks.Recruits(w, "player"));
            Assert.Equal((id, level, skills), (one.DistrictId, one.Level, one.Skills));
            Assert.Empty(Perks.Recruits(w, "a"));
        }
    }

    [Fact]
    public void SeveralDistricts_AddTheirCandidates_InTableOrder_AndASlumsHire_KeepsItsTwo()
    {
        var w = NewWorld(out var p, out _);
        foreach (var id in new[] { "northreach", "the_stretch", "basin", "main_gate", "slums" }) Hold(w, "player", id);
        var month = new MonthEnd(p.State!, new Random(1), GameDate.Start, null, w, DistrictRewardTable.Default).PayMonth(1, 1312);
        Assert.Equal(new[] { "the_stretch", "northreach", "basin", "main_gate" }.Length, month.PerkRecruits.Count);
        Assert.Equal(2, month.ExtraRecruits);   // the Slums keep their 2
        var hires = MonthlyHires.Generate(month, 7, WorldFixtures.Pool, p.State!);
        Assert.Equal(3 + 2 + 4, hires.Count);
        Assert.Equal(3, hires.Count(c => c.Source == "City"));
        Assert.Equal(2, hires.Count(c => c.Source == "Slums"));
        Assert.Equal(new[] { "Northreach", "The Stretch", "Basin", "Main Gate" }.OrderBy(x => x), hires.Where(c => c.PerkDistrict != null).Select(c => c.PerkDistrict!).OrderBy(x => x));
        Assert.All(hires.Where(c => c.PerkDistrict != null), c => Assert.Equal(c.PerkDistrict, c.Source));
    }

    [Fact]
    public void AMonthWithoutAPerk_IsExactlyWhatItWasBefore()
    {
        var w = NewWorld(out var p, out _);
        var month = new MonthEnd(p.State!, new Random(1), GameDate.Start, null, w, DistrictRewardTable.Default).PayMonth(1, 1312);
        Assert.Empty(month.PerkRecruits);
        var now = MonthlyHires.Generate(month, 99, WorldFixtures.Pool, p.State!);
        var before = HireGenerator.Generate(unchecked(99 * 31 + 1312 * 12 + 1), WorldFixtures.Pool, 0, "Territory", "City", p.State!.Roster.Select(m => m.PortraitId), p.State!.Roster.Select(m => m.Name));
        Assert.Equal(Key(before), Key(now));
        Assert.All(now, c => Assert.Null(c.PerkDistrict));
        Assert.All(now, c => Assert.Equal(1, c.Level));
    }

    static string Key(IEnumerable<HireCandidate> l) =>
        string.Join("|", l.Select(c => $"{c.Name}/{c.PortraitId}/{c.Scores}/{c.Fee}/{c.Source}/{c.Level}/" + string.Join(",", c.Skills.OrderBy(k => k.Key).Select(k => $"{k.Key}:{k.Value}"))));

    [Fact]
    public void ThePerkCandidates_ComeAfterTheBaseOnes_SoTheBaseCandidatesDoNotChange()
    {
        var plain = HireGenerator.Generate(5, WorldFixtures.Pool, 0);
        var perk = HireGenerator.Generate(5, WorldFixtures.Pool, 0, perkRecruits: new[] { new PerkRecruit("northreach", "Northreach", 1, RecruitSkills.Any) });
        Assert.Equal(Key(plain), Key(perk.Take(3)));
        Assert.Equal(4, perk.Count);
    }

    [Fact]
    public void ALevelTwoRecruit_IsValidOverManySeeds_LegalStats_TwoSkills_LevelTwo_WageTwentyFive()
    {
        var spec = new[] { new PerkRecruit("the_stretch", "The Stretch", 2, RecruitSkills.Second) };
        var cat = SkillCatalogue.Default;
        for (int seed = 0; seed < 1500; seed++)
        {
            var c = Assert.Single(HireGenerator.Generate(seed, WorldFixtures.Pool, 0, perkRecruits: spec), x => x.PerkDistrict != null);
            Assert.Equal(2, c.Level);
            Assert.Equal(2, c.Skills.Count);
            Assert.All(c.Skills.Values, v => Assert.Equal(1, v));
            Assert.Equal(25, c.Wage);   // 20 + 5 x (2 - 1), the level formula
            Assert.Equal("The Stretch", c.Source);
            // every skill is one the stats allow (stat at least 10), and the second skill is never the first again
            Assert.True(SkillRules.HoldsOnlyAllowedSkills(c.Scores, CharacterProgression.NewHire(c.Skills), cat), $"seed {seed}");
            Assert.InRange(c.Fee, WorldFixtures.Pool.FeeMin, WorldFixtures.Pool.FeeMax);
        }
    }

    [Fact]
    public void AHiredLevelTwoRecruit_JoinsAtLevelTwo_WithTwoSkills_AndIsPaid25()
    {
        var spec = new[] { new PerkRecruit("the_stretch", "The Stretch", 2, RecruitSkills.Second) };
        var c = HireGenerator.Generate(11, WorldFixtures.Pool, 0, perkRecruits: spec).Last();
        var guild = new GuildState(1000);
        var hired = guild.TryHire(c, "stretch1");
        Assert.True(hired.Hired);
        var m = hired.Member!;
        Assert.Equal(2, m.Agent.Progress.Level);
        Assert.Equal(0, m.Agent.Progress.PendingLevelUps);
        Assert.Equal(2, m.Agent.Progress.SkillLevels.Count);
        Assert.Equal(25, m.MonthlyWage);
        Assert.Equal(25, guild.TotalMonthlyWages);
        Assert.True(SkillRules.HoldsOnlyAllowedSkills(m.Scores, m.Agent.Progress, SkillCatalogue.Default));
    }

    [Fact]
    public void ALevelTwoRecruit_WithSouthShore_IsPaid22()
    {
        var w = NewWorld(out var p, out _);
        Hold(w, "player", "south_shore");
        var c = HireGenerator.Generate(11, WorldFixtures.Pool, 0, perkRecruits: new[] { new PerkRecruit("the_stretch", "The Stretch", 2, RecruitSkills.Second) }).Last();
        Assert.Equal(22, p.State!.ScaleWage(c.Wage));
        Assert.True(p.State!.TryHire(c, "x").Hired);
        Assert.Equal(22, p.State!.WageOf(p.State!.Roster.Last()));
    }

    static string[] CombatSkills => SkillCatalogue.Default.Skills.Select(s => s.Name).Where(n => n.StartsWith("Combat:")).ToArray();

    [Fact]
    public void TheBasinCandidate_HasACombatSkill_ThatTheStatsAllow_OverManySeeds()
    {
        Assert.Equal(new[] { "Combat: Ranged Weapons", "Combat: Melee Weapons" }.OrderBy(x => x), CombatSkills.OrderBy(x => x));
        var spec = new[] { new PerkRecruit("basin", "Basin", 1, RecruitSkills.Combat) };
        for (int seed = 0; seed < 1500; seed++)
        {
            var c = HireGenerator.Generate(seed, WorldFixtures.Pool, 0, perkRecruits: spec).Last();
            Assert.Equal("Basin", c.PerkDistrict);
            var skill = Assert.Single(c.Skills);
            Assert.Contains(skill.Key, CombatSkills);
            Assert.Equal(1, skill.Value);
            Assert.Equal(1, c.Level);
            Assert.Equal(20, c.Wage);
            Assert.True(SkillRules.HoldsOnlyAllowedSkills(c.Scores, CharacterProgression.NewHire(c.Skills), SkillCatalogue.Default), $"seed {seed}");
        }
    }

    [Fact]
    public void TheNorthreachRecruit_HasOneLegalSkill_AtLevelOne()
    {
        var spec = new[] { new PerkRecruit("northreach", "Northreach", 1, RecruitSkills.Any), new PerkRecruit("main_gate", "Main Gate", 1, RecruitSkills.Any) };
        for (int seed = 0; seed < 300; seed++)
            foreach (var c in HireGenerator.Generate(seed, WorldFixtures.Pool, 0, perkRecruits: spec).Where(x => x.PerkDistrict != null))
            {
                Assert.Single(c.Skills);
                Assert.Equal(1, c.Level);
                Assert.Equal(20, c.Wage);
                Assert.True(SkillRules.HoldsOnlyAllowedSkills(c.Scores, CharacterProgression.NewHire(c.Skills), SkillCatalogue.Default));
            }
    }

    [Fact]
    public void APoolWhoseStatsNeverAllowTheSkills_IsASetupError_NotAnInfiniteLoop()
    {
        var pool = WorldFixtures.Pool with { StatMin = 3, StatMax = 9 };
        Assert.Throws<InvalidOperationException>(() =>
            HireGenerator.Generate(1, pool, 0, perkRecruits: new[] { new PerkRecruit("basin", "Basin", 1, RecruitSkills.Combat) }));
    }

    [Fact]
    public void PerkCandidates_AreDeterministic_ForTheSameSeedAndInputs()
    {
        var spec = new[]
        {
            new PerkRecruit("the_stretch", "The Stretch", 2, RecruitSkills.Second), new PerkRecruit("basin", "Basin", 1, RecruitSkills.Combat),
            new PerkRecruit("northreach", "Northreach", 1, RecruitSkills.Any),
        };
        for (int seed = 0; seed < 40; seed++)
            Assert.Equal(Key(HireGenerator.Generate(seed, WorldFixtures.Pool, 1, "Slums", perkRecruits: spec)), Key(HireGenerator.Generate(seed, WorldFixtures.Pool, 1, "Slums", perkRecruits: spec)));
    }

    [Fact]
    public void ARival_GetsThePerkCandidates_ThroughTheSameCode()
    {
        var w = NewWorld(out _, out var a);
        Hold(w, "a", "the_stretch");
        Hold(w, "a", "basin");
        var me = new RivalMonthEnd(w, RivalSettings.Default, WorldFixtures.Pool, DistrictRewardTable.Default, new Random(1));
        var list = me.CandidatesFor(a, 3, 1312);
        Assert.Equal(5, list.Count);
        Assert.Equal(new[] { "Basin", "The Stretch" }, list.Where(c => c.PerkDistrict != null).Select(c => c.PerkDistrict!).OrderBy(x => x));
        Assert.Equal(2, list.Single(c => c.PerkDistrict == "The Stretch").Level);
        Assert.Equal(Key(list), Key(me.CandidatesFor(a, 3, 1312)));
        Assert.Equal(3, me.CandidatesFor(w.FindGuild("b")!, 3, 1312).Count);   // b holds nothing
    }

    [Fact]
    public void ARivalThatHiresAPerkCandidate_GetsALevelTwoCharacter()
    {
        var w = NewWorld(out _, out var a, rivalGold: 2000);
        Hold(w, "a", "the_stretch");
        var me = new RivalMonthEnd(w, RivalSettings.Default with { MaxHiresPerMonth = 10, MaxRoster = 20, HireReserveMonths = 1 }, WorldFixtures.Pool, DistrictRewardTable.Default, new Random(1));
        var hired = me.Hire(a, 3, 1312);
        Assert.Contains(hired, m => m.Agent.Progress.Level == 2 && m.Agent.Progress.SkillLevels.Count == 2);
    }

    // ---- notices (North Lighthouse) ----

    static MissionResult Completed(string district, bool success = true) =>
        new("patrol", "Patrol", district, GameDate.Start, success, 50, 1.0, 0, success ? null : FailureOutcome.CloseCall, 0, false, 0, 0, null,
            Array.Empty<ParticipantResult>(), "");

    [Fact]
    public void TheLighthouse_GivesALevelTwoNotice_ForOperationsInCoastAndDocksDistricts_EvenWithNoIntel()
    {
        Assert.Equal("Coast", Map.Find("north_lighthouse")!.DistrictType);
        Assert.Equal("Docks", Map.Find("docks")!.DistrictType);
        var w = NewWorld(out _, out _);
        foreach (var district in new[] { "docks", "marina", "north_lighthouse" })
        {
            w.SetIntel("player", district, 0);
            Assert.Empty(w.Notifier.MissionCompleted("a", Completed(district)));   // without control: the normal rules (level 0: nothing)
        }
        Hold(w, "player", "north_lighthouse", Threshold - 1);
        Assert.Empty(w.Notifier.MissionCompleted("a", Completed("docks")));

        Hold(w, "player", "north_lighthouse");
        foreach (var district in new[] { "docks", "marina" })
        {
            var e = Assert.Single(w.Notifier.MissionCompleted("a", Completed(district)));
            Assert.Equal($"A rival operation took place in {Map.Find(district)!.Name}.", e.Text);   // level 2: the district only
            Assert.Null(e.MissionName);
            Assert.Null(e.GuildName);
        }
        Assert.Equal(2, w.Events.Entries.Count);
    }

    [Fact]
    public void TheLighthouse_GivesNothingForOtherDistrictTypes_AndNeverLessThanTheGuildsOwnIntel()
    {
        var w = NewWorld(out _, out _);
        Hold(w, "player", "north_lighthouse");
        Assert.Empty(w.Notifier.MissionCompleted("a", Completed("market")));   // a Market district: no free notice
        w.SetIntel("player", "docks", 4);
        var e = Assert.Single(w.Notifier.MissionCompleted("a", Completed("docks")));
        Assert.Equal("Alpha ran Patrol in " + Map.Find("docks")!.Name + ".", e.Text);   // own intel 4 stays the better detail
        Assert.Equal(4, e.IntelLevel);
        w.SetIntel("player", "docks", 0);
        var free = Assert.Single(w.Notifier.MissionCompleted("a", Completed("docks")));
        Assert.Equal(0, free.IntelLevel);   // the notice says what the intel was; the perk decided the detail
    }

    [Fact]
    public void AFailure_NotifiesEveryone_AsBefore_AndTheLighthouseAddsNothingToIt()
    {
        var w = NewWorld(out _, out _);
        var plain = Assert.Single(w.Notifier.MissionCompleted("a", Completed("docks", success: false)), e => e.RecipientGuildId == "player");
        Hold(w, "player", "north_lighthouse");
        var held = Assert.Single(w.Notifier.MissionCompleted("a", Completed("docks", success: false)), e => e.RecipientGuildId == "player");
        Assert.Equal(plain.Text, held.Text);
        Assert.True(held.Failed);
    }

    [Fact]
    public void ARivalThatHoldsTheLighthouse_GetsTheFreeNotice_InItsFeed()
    {
        var w = NewWorld(out _, out _);
        Hold(w, "a", "north_lighthouse");
        var raised = w.Notifier.MissionCompleted("player", Completed("marina"));
        var e = Assert.Single(raised, x => x.RecipientGuildId == "a");
        Assert.Equal($"A rival operation took place in {Map.Find("marina")!.Name}.", e.Text);
        Assert.Single(w.Notifier.FeedOf("a"));
        Assert.DoesNotContain(raised, x => x.RecipientGuildId == "b");   // b holds nothing and has no intel
    }

    [Fact]
    public void TheNoticeStopsTheMomentControlIsLost()
    {
        var w = NewWorld(out _, out _);
        Hold(w, "player", "north_lighthouse");
        Assert.Single(w.Notifier.MissionCompleted("a", Completed("docks")));
        w.SetControl("player", "north_lighthouse", 0);
        Assert.Empty(w.Notifier.MissionCompleted("a", Completed("docks")));
    }

    // ---- determinism and a table without part B ----

    [Fact]
    public void ATableWithoutPerks_ChangesNothing()
    {
        var w = NewWorld(out var p, out _, level: 2);
        w.Perks = DistrictPerkTable.None;
        foreach (var id in new[] { "warehouse", "south_shore", "academy", "northreach", "north_lighthouse" }) Hold(w, "player", id);
        Assert.Equal(50, p.State!.TotalMonthlyWages);
        Assert.Equal(20, LevelUps.FeeFor(w, "player"));
        Assert.Empty(w.Perks.Recruits(w, "player"));
        Assert.Empty(w.Notifier.MissionCompleted("a", Completed("docks")));
        var runner = RunnerFor(w, p, Fails());
        runner.Perks = DistrictPerkTable.None;
        Assert.Equal(50, runner.CostOf(MissionCatalogue.Default.Get("establish_storehouse")));
    }

    [Fact]
    public void ThePartBReaders_AreDeterministic()
    {
        string Snapshot()
        {
            var w = NewWorld(out var p, out _, level: 2);
            foreach (var id in new[] { "warehouse", "temple", "commons", "south_shore", "academy", "the_stretch", "basin", "north_lighthouse" }) Hold(w, "player", id);
            return string.Join("|", p.State!.TotalMonthlyWages, LevelUps.FeeFor(w, "player"),
                string.Join(",", w.Perks.Recruits(w, "player").Select(r => r.DistrictId)),
                string.Join(",", w.Perks.RecoveryEffects(w, "player", RecoveryStatuses.Wounded).Select(e => e.Text)),
                w.Perks.FreeNoticeLevel(w, "player", "Coast"));
        }
        Assert.Equal(Snapshot(), Snapshot());
    }
}
