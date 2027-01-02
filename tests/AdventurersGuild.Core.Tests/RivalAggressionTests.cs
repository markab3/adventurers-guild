using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AdventurersGuild.Core;
using Xunit;
using Xunit.Abstractions;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// Card "Aggressive rivals: wages, infamy, limited knowledge, Domination strategy" (docs/features/rival-ai.md). Owner statements 2026-12-30: "Rivals get
/// wages and infamy and should not know the whole map." / "Add the win condition for only 1 guild standing." / "Actually default rival guilds to Domination
/// - they should aggressively try to knock everyone else out". Every number is MOCK.
/// </summary>
static class AggressionFixtures
{
    public static NewGameContent Content(RivalSettings? rivals = null) => PlannerFixtures.ShippedContent() with { Rivals = rivals ?? RivalSettings.Default };

    public static RivalMonthEnd MonthEnd(WorldState w, RivalSettings? s = null, int seed = 1, RivalPlanner? planner = null) =>
        new(w, s ?? RivalSettings.Default, WorldFixtures.Pool, DistrictRewardTable.Default, new Random(seed), planner);

    /// <summary>A rival whose characters can all be dropped for pay: <paramref name="n"/> characters on 20 gold a month each (a level 1 character's wage).</summary>
    public static GuildMember[] Roster(string prefix, int n, params (string skill, int level)[] skills) =>
        Enumerable.Range(1, n).Select(i => RivalFixtures.Member($"{prefix}{i}", skills)).ToArray();
}

public class RivalWagesAndHiringTests
{
    [Fact]
    public void WhenGoldIsShort_RandomCharactersAreDropped_UntilTheRestCanBePaid()
    {
        var (w, _, a, _) = PlannerFixtures.Hand(aRoster: AggressionFixtures.Roster("a", 6), aGold: 45, knowsMap: false);   // 6 x 20 = 120 due, 45 in the purse
        var me = AggressionFixtures.MonthEnd(w, RivalSettings.Default with { RivalsHire = false });
        var r = me.Pay(1, 1312).Single(x => x.GuildId == "a");
        Assert.Equal(120, r.Due);
        Assert.Equal(4, r.Dropped.Count);              // 2 left = 40 gold of wages, within 45
        Assert.Equal(2, a.Characters.Count);
        Assert.Equal(40, r.Paid);
        Assert.Equal(5, a.Gold);                       // 45 - 40
        Assert.All(r.Dropped, d => Assert.Null(a.State!.Find(d.Id)));
        Assert.True(a.IsStanding);
    }

    [Fact]
    public void ARivalThatCanPay_DropsNobody_AndPaysTheWages()
    {
        var (w, _, a, _) = PlannerFixtures.Hand(aRoster: AggressionFixtures.Roster("a", 4), aGold: 500, knowsMap: false);
        var r = AggressionFixtures.MonthEnd(w, RivalSettings.Default with { RivalsHire = false }).Pay(1, 1312).Single(x => x.GuildId == "a");
        Assert.Empty(r.Dropped);
        Assert.Equal(420, a.Gold);
        Assert.Equal(80, r.Paid);
    }

    [Fact]
    public void TheDrops_AreDeterministic_ForTheSameWorldAndSeed_AndDependOnTheSeed()
    {
        string Drops(int seed)
        {
            var (w, _, a, _) = PlannerFixtures.Hand(aRoster: AggressionFixtures.Roster("a", 8), aGold: 25, knowsMap: false);
            AggressionFixtures.MonthEnd(w, RivalSettings.Default with { RivalsHire = false }, seed).Pay(1, 1312);
            return string.Join(",", a.Characters.Select(c => c.Id));
        }
        Assert.Equal(Drops(3), Drops(3));
        Assert.Equal(Drops(11), Drops(11));
        Assert.Contains(Enumerable.Range(1, 30), s => Drops(s) != Drops(3));   // a different seed drops different characters
    }

    [Fact]
    public void ARivalThatDropsEveryoneForPay_IsEliminated_ThroughTheEliminationPath_AndTheWorldContinues()
    {
        var (w, player, a, b) = PlannerFixtures.Hand(aRoster: AggressionFixtures.Roster("a", 3), aGold: 0, knowsMap: false);
        b.State!.AddGold(100);   // b can pay its one character: only a falls
        var game = new GameState(w);
        var eliminated = new List<(GuildRecord g, EliminationCause c)>();
        w.GuildEliminated += (g, c) => eliminated.Add((g, c));
        var r = AggressionFixtures.MonthEnd(w, RivalSettings.Default with { RivalsHire = false }).Pay(1, 1312).Single(x => x.GuildId == "a");
        Assert.Equal(3, r.Dropped.Count);
        Assert.Equal((a, EliminationCause.NoCharacters), Assert.Single(eliminated));
        Assert.False(a.IsStanding);
        Assert.Empty(a.Holdings);                                   // its holdings are removed
        Assert.Equal(0, w.ControlOf("a", "ironhold"));              // and its control zeroed
        Assert.False(game.IsOver);                                  // the player and b still stand
        Assert.True(player.IsStanding && b.IsStanding);
    }

    [Fact]
    public void ARivalWithGold_RecoversByHiring_AndKeepsGoldForTheWagesAhead()
    {
        var (w, _, a, _) = PlannerFixtures.Hand(aRoster: AggressionFixtures.Roster("a", 1), aGold: 5000, knowsMap: false);
        var settings = RivalSettings.Default with { HireReserveMonths = 3 };
        var r = AggressionFixtures.MonthEnd(w, settings).Pay(1, 1312).Single(x => x.GuildId == "a");
        Assert.NotEmpty(r.Hired);
        Assert.Equal(1 + r.Hired.Count, a.Characters.Count);
        Assert.All(r.Hired, h => Assert.Equal("ironhold", h.LocationDistrictId));   // hires start in the Headquarters district
        Assert.True(a.Gold >= a.State!.TotalMonthlyWages * settings.HireReserveMonths);   // never ends the month unable to pay what lies ahead
    }

    [Fact]
    public void ARivalThatHasLostEveryoneButOne_CanHireItsWayBack_OverSeveralMonths()
    {
        var (w, _, a, _) = PlannerFixtures.Hand(aRoster: AggressionFixtures.Roster("a", 1), aGold: 5000, knowsMap: false);
        var me = AggressionFixtures.MonthEnd(w, RivalSettings.Default with { MaxHiresPerMonth = 2, MaxRoster = 8 });
        for (int month = 1; month <= 6; month++) me.Pay(month, 1312);
        Assert.InRange(a.Characters.Count, 4, 8);
    }

    [Fact]
    public void TheRivalsHireFlag_TurnsHiringOff()
    {
        var (w, _, a, _) = PlannerFixtures.Hand(aRoster: AggressionFixtures.Roster("a", 1), aGold: 5000, knowsMap: false);
        var me = AggressionFixtures.MonthEnd(w, RivalSettings.Default with { RivalsHire = false });
        for (int month = 1; month <= 6; month++) Assert.Empty(me.Pay(month, 1312).Single(x => x.GuildId == "a").Hired);
        Assert.Single(a.Characters);
        Assert.Equal(5000 - 6 * 20, a.Gold);   // wages only: 6 months of one level 1 character
        Assert.True(RivalSettings.FromJson("{\"rivalsHire\": false}").RivalsHire == false);
        Assert.True(RivalSettings.Default.RivalsHire);
    }

    [Fact]
    public void HiringIsLimitedByTheMonthlyCount_AndTheRosterCap()
    {
        var (w, _, a, _) = PlannerFixtures.Hand(aRoster: AggressionFixtures.Roster("a", 1), aGold: 100000, knowsMap: false);
        var r = AggressionFixtures.MonthEnd(w, RivalSettings.Default with { MaxHiresPerMonth = 1, MaxRoster = 3 }).Pay(1, 1312).Single(x => x.GuildId == "a");
        Assert.Single(r.Hired);
        var me = AggressionFixtures.MonthEnd(w, RivalSettings.Default with { MaxHiresPerMonth = 5, MaxRoster = 3 });
        me.Pay(2, 1312); me.Pay(3, 1312); me.Pay(4, 1312);
        Assert.Equal(3, a.Characters.Count);
    }

    [Fact]
    public void WithTheRivalsSwitchedOff_NoRivalPaysWagesOrHires_ButTheyResumeWhenSwitchedOn()
    {
        var (w, _, a, _) = PlannerFixtures.Hand(aRoster: AggressionFixtures.Roster("a", 3), aGold: 5, knowsMap: false);
        var planner = new RivalPlanner(w, MissionCatalogue.Default, DistrictIncomeTable.Default, new Random(1));
        var me = AggressionFixtures.MonthEnd(w, planner: planner);
        planner.Enabled = false;
        Assert.Empty(me.Pay(1, 1312));
        Assert.Equal(3, a.Characters.Count);
        planner.Enabled = true;
        Assert.NotEmpty(me.Pay(2, 1312));
        Assert.True(a.Characters.Count < 3);   // gold 5 for 30 of wages
    }

    [Fact]
    public void ARivalWithNoGold_HiresNobody_AndAPlayerOnlyHiresThroughItsOwnScreen()
    {
        var (w, player, a, _) = PlannerFixtures.Hand(aRoster: AggressionFixtures.Roster("a", 2), aGold: 20, knowsMap: false);
        int playerCount = player.Characters.Count;
        var r = AggressionFixtures.MonthEnd(w).Pay(1, 1312).Single(x => x.GuildId == "a");
        Assert.Empty(r.Hired);
        Assert.Equal(playerCount, player.Characters.Count);
    }

    [Fact]
    public void ACandidateWhoCoversASkillThePlanLacks_IsHiredFirst()
    {
        // The plan's skills: melee, ranged, Gather Information, Stealth. The roster below has all but Ranged, so a candidate with Ranged comes first.
        bool checkedOne = false;
        // Candidates are seeded by month and year; the search runs over several years (the shipped candidates no longer draw a wage, so which month first offers a Ranged one moved).
        for (int i = 0; i < 48 && !checkedOne; i++)
        {
            int month = i % 12 + 1, year = 1312 + i / 12;
            var roster = new[]
            {
                RivalFixtures.Member("m1", ("Combat: Melee Weapons", 1)), RivalFixtures.Member("g1", ("Gather Information", 1)), RivalFixtures.Member("s1", ("Stealth", 1)),
            };
            var (w, _, a, _) = PlannerFixtures.Hand(aRoster: roster, aGold: 20000, knowsMap: false);
            var me = AggressionFixtures.MonthEnd(w);
            var candidates = me.CandidatesFor(a, month, year);
            if (!candidates.Any(c => c.Skills.ContainsKey("Combat: Ranged Weapons"))) continue;
            var hired = me.Pay(month, year).Single(x => x.GuildId == "a").Hired;
            Assert.NotEmpty(hired);
            Assert.True(hired[0].Agent.SkillLevel("Combat: Ranged Weapons") >= 1, "the first hire covers the missing Ranged skill");
            checkedOne = true;
        }
        Assert.True(checkedOne, "some month offers a Ranged candidate");
    }

    [Fact]
    public void ACandidateList_IsLikeThePlayers_ThreeBase_AndTwoMoreWhenTheRivalHoldsTheSlums()
    {
        var (w, _, a, _) = PlannerFixtures.Hand(knowsMap: false);
        var me = AggressionFixtures.MonthEnd(w);
        Assert.Equal(HireGenerator.BaseCandidateCount, me.CandidatesFor(a, 1, 1312).Count);
        w.SetControl("a", "slums", 60);
        Assert.Equal("a", w.HolderOf("slums")?.Id);
        Assert.Equal(HireGenerator.BaseCandidateCount + 2, me.CandidatesFor(a, 1, 1312).Count);
        Assert.Equal(me.CandidatesFor(a, 1, 1312).Select(c => c.Name), me.CandidatesFor(a, 1, 1312).Select(c => c.Name));   // the same month, the same list
    }

    [Fact]
    public void MonthEnd_PaysTheRivalsAfterThePlayer_FromTheirOwnRandomStream_AndNeverForAnEliminatedRival()
    {
        string PlayerDrops(bool withRivals)
        {
            var (w, player, _, _) = PlannerFixtures.Hand(aRoster: AggressionFixtures.Roster("a", 4), aGold: 5, playerRoster: AggressionFixtures.Roster("p", 6), knowsMap: false);
            player.State!.Pay(player.State.Gold - 25);   // 6 x 10 due, 25 in the purse
            var rivals = withRivals ? AggressionFixtures.MonthEnd(w, RivalSettings.Default with { RivalsHire = false }, 99) : null;
            var r = new MonthEnd(player.State, new Random(1), GameDate.Start, null, w, DistrictRewardTable.Default, null, rivals).PayMonth(1, 1312);
            return string.Join(",", r.Dropped.Select(d => d.Id));
        }
        Assert.Equal(PlayerDrops(false), PlayerDrops(true));   // the player's drops do not depend on the rivals

        var (w2, p2, a2, b2) = PlannerFixtures.Hand(aRoster: AggressionFixtures.Roster("a", 4), aGold: 5, knowsMap: false);
        w2.Eliminate(b2, EliminationCause.NoHoldings);
        var rm = AggressionFixtures.MonthEnd(w2, RivalSettings.Default with { RivalsHire = false });
        var paid = new List<string>();
        rm.Paid += r => paid.Add(r.GuildId);
        new MonthEnd(p2.State!, new Random(1), GameDate.Start, null, w2, DistrictRewardTable.Default, null, rm).PayMonth(1, 1312);
        Assert.Equal(new[] { "a" }, paid);
        Assert.Empty(a2.Characters);   // a could not pay anyone: all four were dropped
    }

    [Fact]
    public void ARivalsInfamy_IsPlusOnePerFailureButCleanGetaway_CappedAtTen_OverAWholeGame()
    {
        for (int seed = 1; seed <= 4; seed++)
        {
            var infamy = new Dictionary<string, int>();   // the infamy a rival should have: +1 per failure but Clean Getaway (cap 10); a success that lowers it (Bribe Officials, Launder the Evidence) changes it by its own reported amount (floor 0)
            var r = RivalSimulation.Run(AggressionFixtures.Content(), new RivalSimOptions(seed, 3, 365), setup: (w, planner, clock) =>
                planner.MissionFinished += (id, res) =>
                {
                    int now = infamy.GetValueOrDefault(id);
                    if (!res.Success && res.Outcome != FailureOutcome.CleanGetaway) infamy[id] = Math.Min(GuildState.InfamyMax, now + 1);
                    else if (res.Success && res.InfamyChange < 0) infamy[id] = Math.Max(0, now + res.InfamyChange);
                });
            foreach (var g in r.Rivals)
                Assert.Equal(infamy.GetValueOrDefault(g.GuildId), g.Infamy);
            Assert.Equal(0, r.Player.Infamy);   // the idle player ran no mission
        }
    }
}

public class RivalKnowledgeTests
{
    static GuildMember[] StrikeRoster() => new[]
    {
        RivalFixtures.Member("a1", ("Combat: Melee Weapons", 1)), RivalFixtures.Member("a2", ("Combat: Melee Weapons", 1)),
        RivalFixtures.Member("a3", ("Combat: Melee Weapons", 1)), RivalFixtures.Member("a4", ("Gather Information", 1)),
    };

    [Fact]
    public void ARival_CannotTargetAHoldingOrAGuild_ItHasNoIntelOn()
    {
        foreach (int intel in new[] { 0, 1, 2, 3, 4 })
        {
            var (w, _, a, _) = PlannerFixtures.Hand(aRoster: StrikeRoster(), aGoal: RivalGoal.Domination, knowsMap: false);
            w.SetIntel("a", "south_gate", intel);   // b's headquarters is in south_gate
            Assert.Empty(w.IntelViewOf("a", "south_gate").Holdings);
            Assert.Empty(MissionTargets.Valid(w, "a", MissionCatalogue.Default.Get("root_out_enemy_holding"), "south_gate"));
            Assert.Empty(MissionTargets.Valid(w, "a", MissionCatalogue.Default.Get("call_in_hit"), "south_gate"));
            var run = new PlannerFixtures.Run(w, PlannerFixtures.WithChance(100, "root_out_enemy_holding", "call_in_hit", "patrol"), monthEnd: false);
            run.Days(60);
            Assert.DoesNotContain(run.Started, s => s.GuildId == "a" && s.Target != null);
            Assert.Equal(0, run.Planner.RefusedTotal);
        }
        // With intel 5 the same holding is a valid target and the rival attacks it.
        var (w5, _, _, _) = PlannerFixtures.Hand(aRoster: StrikeRoster(), aGoal: RivalGoal.Domination, knowsMap: false);
        w5.SetIntel("a", "south_gate", 5);
        var run5 = new PlannerFixtures.Run(w5, PlannerFixtures.WithChance(100, "root_out_enemy_holding", "call_in_hit", "patrol"), monthEnd: false);
        run5.Days(2);
        Assert.Contains(run5.Started, s => s.GuildId == "a" && s.Target is { HoldingId: "b_hq" } && s.DistrictId == "south_gate");
    }

    [Fact]
    public void ARival_NeverStartsAnythingButGatherIntelOnADistrictItDoesNotKnow()
    {
        var (w, _, a, _) = PlannerFixtures.Hand(aRoster: StrikeRoster(), aGoal: RivalGoal.Domination, knowsMap: false);
        var run = new PlannerFixtures.Run(w, monthEnd: false);
        run.Days(120);
        Assert.NotEmpty(run.Started.Where(s => s.GuildId == "a"));
        foreach (var s in run.Started.Where(s => s.GuildId == "a" && s.Mission.Id != "gather_intel"))
            Assert.True(w.IntelOf("a", s.DistrictId) >= 1 || s.DistrictId == "ironhold", $"{s.Mission.Id} in {s.DistrictId} on a district it does not know");
        Assert.Contains(run.Started, s => s.GuildId == "a" && s.Mission.Id == "gather_intel");   // it explores instead
    }

    [Fact]
    public void AcrossWholeGames_NothingIsStartedOnAnUnknownDistrict_AndNoTargetBelowIntelFive()
    {
        int checkedStarts = 0, targets = 0;
        for (int seed = 1; seed <= 12; seed++)
        {
            RivalSimulation.Run(AggressionFixtures.Content(), new RivalSimOptions(seed, 3, 365), setup: (w, planner, clock) =>
                planner.MissionStarted += s =>
                {
                    checkedStarts++;
                    if (s.Mission.Id != "gather_intel")
                    {
                        bool known = w.IntelOf(s.GuildId, s.DistrictId) >= 1 || w.HolderOf(s.DistrictId)?.Id == s.GuildId
                                     || w.FindGuild(s.GuildId)!.Holdings.Any(h => h.DistrictId == s.DistrictId);
                        Assert.True(known, $"seed {seed}: {s.GuildId} started {s.Mission.Id} in unknown {s.DistrictId}");
                    }
                    if (s.Target != null)
                    {
                        targets++;
                        Assert.Equal(5, w.IntelOf(s.GuildId, s.DistrictId));
                        Assert.NotEqual(s.GuildId, s.Target.GuildId);
                    }
                });
        }
        Assert.True(checkedStarts > 1000);
    }

    [Fact]
    public void ADistrictTakenAfterTheSnapshot_StillLooksOldToTheRival_UntilTheDailyRefresh()
    {
        var (w, _, _, _) = PlannerFixtures.Hand(knowsMap: false);
        var market = w.Map.Find("market")!;
        Assert.IsType<DistrictVisibility.Unknown>(WorldState.VisibleDistrictInfo(w, "a", market));   // intel 0: unknown to the rival
        w.RaiseIntel("a", "market", 1, GameDate.Start);                                              // Gather Intel: the snapshot says nobody holds it
        Assert.Equal(new DistrictVisibility.Known(null, 0, 0), WorldState.VisibleDistrictInfo(w, "a", market));
        w.SetControl("b", "market", 70);                                                             // b takes it afterwards
        Assert.Equal("b", w.HolderOf("market")?.Id);
        w.RaiseIntel("player", "docks", 0, GameDate.Start.AddDays(10));                              // the world's date moves on (no refresh of the rival's snapshot)
        var old = Assert.IsType<DistrictVisibility.Known>(WorldState.VisibleDistrictInfo(w, "a", market));
        Assert.Null(old.OwnerGuildId);                                                              // still looks like nobody's
        Assert.Equal(10, old.AgeDays);
        Assert.Equal("b", w.HolderOf("market")?.Id);                                                 // the truth differs
        // The daily refresh of the running game (intel 1 or more) brings it up to date.
        w.RefreshSnapshots(GameDate.Start.AddDays(11));
        Assert.Equal(new DistrictVisibility.Known("b", 70, 0), WorldState.VisibleDistrictInfo(w, "a", market));
        // Each guild has its own snapshots: the player never saw it.
        Assert.IsType<DistrictVisibility.Unknown>(WorldState.VisibleDistrictInfo(w, market));
    }

    [Fact]
    public void ARivalsOwnTerritory_IsAlwaysKnownToIt_WithNoIntel()
    {
        var (w, _, _, _) = PlannerFixtures.Hand(knowsMap: false);
        var d = w.Map.Find("ironhold")!;
        Assert.Equal(0, w.IntelOf("a", "ironhold"));
        Assert.Equal(new DistrictVisibility.Known("a", 60, 0), WorldState.VisibleDistrictInfo(w, "a", d));
    }

    [Fact]
    public void AGatherIntelSuccess_RaisesOnlyTheActingGuildsIntel()
    {
        var rm = RivalFixtures.Member("r1", ("Gather Information", 1));
        var (w, _, a, b) = PlannerFixtures.Hand(aRoster: new[] { rm }, knowsMap: false);
        var run = new PlannerFixtures.Run(w, PlannerFixtures.WithChance(100, "gather_intel", "patrol"), monthEnd: false);
        run.Days(20);
        Assert.Contains(run.Finished, f => f.guild == "a" && f.result.MissionId == "gather_intel" && f.result.Success);
        var gathered = run.Finished.Where(f => f.guild == "a" && f.result.MissionId == "gather_intel" && f.result.Success).Select(f => f.result.DistrictId).Distinct().ToList();
        Assert.All(gathered, id => { Assert.True(w.IntelOf("a", id) >= 1); Assert.Equal(0, w.IntelOf("b", id)); Assert.Equal(0, w.IntelOf(id)); });   // b's and the player's intel did not move
        Assert.NotNull(w.SnapshotOf("a", gathered[0]));
        Assert.Null(w.SnapshotOf("b", gathered[0]));
    }

    [Fact]
    public void Rivals_HaveTheirOwnIntelAtTheSameLevelsAsThePlayer_FiveIsTheTop()
    {
        var (w, _, _, _) = PlannerFixtures.Hand(knowsMap: false);
        for (int i = 0; i < 9; i++) w.RaiseIntel("a", "market", 1, GameDate.Start);
        Assert.Equal(5, w.IntelOf("a", "market"));
        Assert.Equal(5, w.Settings.IntelMax);
    }
}

public class DominationTests
{
    static GuildMember[] StrikeRoster() => new[]
    {
        RivalFixtures.Member("a1", ("Combat: Melee Weapons", 1)), RivalFixtures.Member("a2", ("Combat: Melee Weapons", 1)),
        RivalFixtures.Member("a3", ("Combat: Melee Weapons", 1)), RivalFixtures.Member("a4", ("Gather Information", 1)),
    };

    [Fact]
    public void AFixedSeed_ADominationRival_Explores_FindsAHolding_AndAttacksIt()
    {
        // Seed 7 (district perks, card "Perk engine A", changed rival chances and so the random stream: seed 6 no longer reached an attack, seed 7 does; earlier: seed 6; hire candidates stopped drawing a random wage, then roles stopped being drawn: each shifted the random stream, so the seed was re-picked; seed 15 was used in between; any seed that reaches an attack is equally valid).
        var starts = new List<RivalMissionStarted>();
        var seenAtAttack = new List<(string guild, string district, int intel, bool holdingInView, int day)>();
        var result = RivalSimulation.Run(AggressionFixtures.Content(), new RivalSimOptions(7, 3, 730), setup: (w, planner, clock) =>
            planner.MissionStarted += s =>
            {
                starts.Add(s);
                if (s.Mission.Id == "root_out_enemy_holding")
                    seenAtAttack.Add((s.GuildId, s.DistrictId, w.IntelOf(s.GuildId, s.DistrictId),
                        w.IntelViewOf(s.GuildId, s.DistrictId).Holdings.Any(h => h.Holding.Id == s.Target!.HoldingId), s.On.DaysSinceStart));
            });
        Assert.All(result.Rivals, r => Assert.Equal("Domination", r.Aim));
        Assert.NotEmpty(seenAtAttack);
        var first = seenAtAttack[0];
        // It explored first: Gather Intel missions came before its first attack, in the very district it then attacked.
        Assert.Contains(starts, s => s.GuildId == first.guild && s.Mission.Id == "gather_intel" && s.DistrictId == first.district && s.On.DaysSinceStart < first.day);
        Assert.Equal(5, first.intel);                   // it had gathered up to the top level there ...
        Assert.True(first.holdingInView);               // ... where the holding was in its view ...
        Assert.Contains(starts, s => s.GuildId == first.guild && s.Mission.Id == "root_out_enemy_holding" && s.Target is { HoldingId: not null });   // ... and it attacked the holding
        Assert.True(result.Rivals.Sum(r => r.HoldingsDestroyed) >= 1 || result.Rivals.Any(r => r.Eliminated));
        Assert.Equal(0, result.RefusedStarts);
    }

    [Fact]
    public void RivalsTarget_TheWeakestGuild_FewestKnownHoldings_ThenFewestKnownCharacters()
    {
        var (w, player, a, b) = PlannerFixtures.Hand(aRoster: StrikeRoster(), aGoal: RivalGoal.Domination, knowsMap: false);
        w.AddHolding("player", new Holding("player_safehouse", Holding.SafehouseKind, "Safehouse", "potters_rise"));   // the player has two holdings, b one
        w.SetIntel("a", "south_gate", 5);
        w.SetIntel("a", "potters_rise", 5);
        var weakest = new List<string>();
        var run = new PlannerFixtures.Run(w, PlannerFixtures.WithChance(100, "root_out_enemy_holding", "gather_intel", "patrol"), monthEnd: false);
        run.Days(1);
        var attack = Assert.Single(run.Started, s => s.GuildId == "a" && s.Target != null);
        Assert.Equal("b", attack.Target!.GuildId);      // b: one holding it can see, the player: two
        Assert.Equal("b_hq", attack.Target.HoldingId);
        // Tie on holdings: the guild with fewer known characters is weaker.
        var (w2, p2, _, b2) = PlannerFixtures.Hand(aRoster: StrikeRoster(), aGoal: RivalGoal.Domination, knowsMap: false);
        w2.SetIntel("a", "south_gate", 5);
        w2.SetIntel("a", "potters_rise", 5);
        var run2 = new PlannerFixtures.Run(w2, PlannerFixtures.WithChance(100, "root_out_enemy_holding", "gather_intel", "patrol"), monthEnd: false);
        run2.Days(1);
        // b has 1 character in the district (its HQ), the player 2: b is weaker again.
        Assert.Equal("b", Assert.Single(run2.Started, s => s.GuildId == "a" && s.Target != null).Target!.GuildId);
    }

    [Fact]
    public void WhenTheWeakestIsOutOfReach_TheRivalAttacksTheNextWeakestItKnows()
    {
        var (w, _, _, _) = PlannerFixtures.Hand(aRoster: StrikeRoster(), aGoal: RivalGoal.Domination, knowsMap: false);
        w.AddHolding("player", new Holding("player_safehouse", Holding.SafehouseKind, "Safehouse", "potters_rise"));
        w.SetIntel("a", "potters_rise", 5);   // it has seen only the player's two holdings, not b's
        var run = new PlannerFixtures.Run(w, PlannerFixtures.WithChance(100, "root_out_enemy_holding", "gather_intel", "patrol"), monthEnd: false);
        run.Days(1);
        var attack = Assert.Single(run.Started, s => s.GuildId == "a" && s.Target != null);
        Assert.Equal("player", attack.Target!.GuildId);
        Assert.Equal("potters_rise", attack.DistrictId);
    }

    [Fact]
    public void ARival_CanEliminateAnotherRival_AndTheWorldContinues()
    {
        var (w, player, a, b) = PlannerFixtures.Hand(aRoster: StrikeRoster(), aGoal: RivalGoal.Domination, knowsMap: false);
        var game = new GameState(w);
        w.SetIntel("a", "south_gate", 5);
        w.SetIntel("a", "potters_rise", 5);
        var run = new PlannerFixtures.Run(w, PlannerFixtures.WithChance(100, "root_out_enemy_holding", "gather_intel", "patrol"), monthEnd: false);
        run.Days(31);   // the Root Out started on day 1 lasts 30 days
        Assert.Equal(EliminationCause.NoHoldings, b.Elimination);         // b's only holding was destroyed
        Assert.False(b.IsStanding);
        Assert.Empty(b.Characters);                                      // disbanded
        Assert.Equal(0, w.ControlOf("b", "south_gate"));                 // its district is neutral
        Assert.False(game.IsOver);                                       // the player and a still stand: the world goes on
        Assert.Equal(GameOutcome.InProgress, game.Outcome);
        run.Days(10);
        Assert.Contains(run.Started, s => s.GuildId == "a" && s.On.DaysSinceStart >= 31);        // the survivor keeps acting (the same day, planned after the result)
        Assert.DoesNotContain(run.Started, s => s.GuildId == "b" && s.On.DaysSinceStart > 31);   // the fallen guild starts nothing more
        Assert.Equal("a", Assert.Single(run.Started.Where(s => s.Target != null && s.Target.GuildId == "b")).GuildId);
    }

    [Fact]
    public void RivalsDefaultToDomination_AndGoalIncomeStillPlaysIncome()
    {
        var g = PlannerFixtures.NewGame(3);
        Assert.All(g.World.Rivals, r => Assert.Equal(RivalGoal.Domination, r.Goal));
        var (w, _, _, _) = PlannerFixtures.Hand(aGoal: RivalGoal.Income);
        var run = new PlannerFixtures.Run(w);
        run.Days(1);
        Assert.NotEmpty(run.Started.Where(s => s.GuildId == "a" && s.ControlMission));   // Income: control missions in the best district
        Assert.DoesNotContain(run.Started, s => s.Target != null);
    }

    [Fact]
    public void ADominationRival_OnlyAddsExtras_WhenCharactersWouldOtherwiseBeIdle_AndSkipsWhatItCannotCover()
    {
        // Four characters, none of whom can cover Root Out (no melee) or Call in Hit (no ranged): they are never sent on them, and nobody stays idle.
        var roster = new[] { RivalFixtures.Member("a1", ("Gather Information", 1)), RivalFixtures.Member("a2", ("Stealth", 1)),
                             RivalFixtures.Member("a3", ("Thievery", 1)), RivalFixtures.Member("a4", ("Persuasion", 1)) };
        var (w, _, a, _) = PlannerFixtures.Hand(aRoster: roster, aGoal: RivalGoal.Domination);   // knows the map: targets are in view
        var run = new PlannerFixtures.Run(w, monthEnd: false);
        run.Days(1);
        Assert.DoesNotContain(run.Started, s => s.GuildId == "a" && s.Target != null);
        Assert.All(a.Characters, c => Assert.Equal(StatusKind.Busy, c.Agent.Status.Kind));
        Assert.Equal(0, run.Planner.RefusedTotal);
        Assert.All(run.Started.Where(s => s.GuildId == "a"), s => Assert.True(s.TeamIds.Count <= s.Mission.TeamMax));
    }

    [Fact]
    public void ARivalCallsInAHit_OnAKnownCharacterOfTheWeakestGuild()
    {
        var roster = new[] { RivalFixtures.Member("a1", ("Combat: Ranged Weapons", 1)), RivalFixtures.Member("a2", ("Gather Information", 1)) };
        var (w, _, a, b) = PlannerFixtures.Hand(aRoster: roster, aGoal: RivalGoal.Domination, knowsMap: false);
        w.AddHolding("player", new Holding("player_safehouse", Holding.SafehouseKind, "Safehouse", "potters_rise"));
        w.SetIntel("a", "south_gate", 5);
        w.SetIntel("a", "potters_rise", 5);
        var run = new PlannerFixtures.Run(w, PlannerFixtures.WithChance(100, "call_in_hit", "gather_intel", "patrol"), monthEnd: false);
        run.Days(1);
        var hit = Assert.Single(run.Started, s => s.GuildId == "a" && s.Mission.Id == "call_in_hit");
        Assert.Equal(new MissionTarget("b", null, "b1"), hit.Target);
        run.Days(31);
        Assert.Null(b.State!.Find("b1"));                    // the hit killed exactly that character
        Assert.False(b.IsStanding);                          // b had one character: eliminated
    }
}

public class LongSimulationTests
{
    readonly ITestOutputHelper _out;
    public LongSimulationTests(ITestOutputHelper output) => _out = output;

    [Fact]
    public void ThePlayerCanBeEliminatedByRivals_InALongHeadlessGame_AndTheDaysAreReported()
    {
        var content = AggressionFixtures.Content();
        var lost = new List<(int rivals, int seed, int day, EliminationCause? cause)>();
        var summary = new List<string>();
        foreach (int rivals in new[] { 1, 3, 5 })
        {
            var days = new List<int>();
            var results = Enumerable.Range(1, 20).Select(seed => RivalSimulation.Run(content, new RivalSimOptions(seed, rivals, 730))).ToList();
            foreach (var (r, i) in results.Select((r, i) => (r, i + 1)))
                if (r.Outcome == GameOutcome.Lost)
                {
                    lost.Add((rivals, i, r.EndDay, r.PlayerLossCause));
                    days.Add(r.EndDay);
                    // The idle player has 10,000 gold: wages cannot dissolve the guild, so it fell to the rivals' missions.
                    Assert.True(r.Rivals.Sum(x => x.HoldingsDestroyed + x.CharactersKilled) >= 1, $"seed {i}, {rivals} rivals: the player was eliminated with no rival action");
                }
            summary.Add($"{rivals} rival(s), 20 seeds: player eliminated in {days.Count} games" + (days.Count == 0 ? "" : $", on days {string.Join(", ", days.OrderBy(d => d))} (median {days.OrderBy(d => d).ElementAt(days.Count / 2)})"));
        }
        foreach (var s in summary) _out.WriteLine(s);
        Assert.NotEmpty(lost);
        Assert.All(lost, l => Assert.InRange(l.day, 1, 730));
    }

    [Fact]
    public void NoExceptions_NoRefusedStarts_AndTheWorldRulesHold_AcrossTwoHundredSeedsOfSevenHundredThirtyDays()
    {
        var failures = new ConcurrentBag<string>();
        long missions = 0;
        Parallel.For(1, 201, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount) }, seed =>
        {
            try
            {
                var content = AggressionFixtures.Content();
                int rivals = 1 + seed % 5;
                bool bot = seed % 4 == 0;
                var r = RivalSimulation.Run(content, new RivalSimOptions(seed, rivals, 730, PlayerBot: bot), setup: (w, planner, clock) =>
                    clock.DayAdvanced += _ =>
                    {
                        foreach (var d in w.Districts)
                        {
                            int total = w.Guilds.Sum(g => w.ControlOf(g.Id, d.Id));
                            if (total > w.Settings.ControlMax) throw new InvalidOperationException($"control {total} in {d.Id}");
                        }
                        foreach (var g in w.Guilds)
                        {
                            if (!g.IsStanding)
                            {
                                if (g.Characters.Count != 0 || g.Holdings.Count != 0 || w.Districts.Any(d => w.ControlOf(g.Id, d.Id) != 0))
                                    throw new InvalidOperationException($"{g.Id} eliminated but still has things");
                            }
                            else if (!w.IsOver && (g.Characters.Count == 0 || g.Holdings.Count == 0))
                                throw new InvalidOperationException($"{g.Id} stands with {g.Characters.Count} characters and {g.Holdings.Count} holdings");
                            if (g.Gold < 0 || g.Infamy is < 0 or > GuildState.InfamyMax) throw new InvalidOperationException($"{g.Id} gold {g.Gold} infamy {g.Infamy}");
                        }
                    });
                if (r.RefusedStarts != 0) failures.Add($"seed {seed}: {r.RefusedStarts} refused starts");
                if (r.EndDay > 730) failures.Add($"seed {seed}: ended on day {r.EndDay}");
                System.Threading.Interlocked.Add(ref missions, r.Guilds.Sum(g => g.Started));
            }
            catch (Exception e) { failures.Add($"seed {seed}: {e.GetType().Name}: {e.Message}"); }
        });
        _out.WriteLine($"200 seeds x 730 days: {missions} missions started");
        Assert.True(failures.IsEmpty, string.Join("\n", failures.Take(10)));
        Assert.True(missions > 20000);
    }

    [Fact]
    public void TheWorldHashAfterNDays_IsDeterministic_AndDependsOnTheSeed()
    {
        var content = AggressionFixtures.Content();
        foreach (int days in new[] { 30, 120, 365 })
        {
            var a = RivalSimulation.Run(content, new RivalSimOptions(7, 3, days));
            var b = RivalSimulation.Run(AggressionFixtures.Content(), new RivalSimOptions(7, 3, days));
            Assert.Equal(a.WorldHash, b.WorldHash);
            Assert.NotEqual(a.WorldHash, RivalSimulation.Run(content, new RivalSimOptions(8, 3, days)).WorldHash);
        }
        // Different day counts of one game differ (the game moved on).
        Assert.NotEqual(RivalSimulation.Run(content, new RivalSimOptions(7, 3, 100)).WorldHash, RivalSimulation.Run(content, new RivalSimOptions(7, 3, 200)).WorldHash);
    }

    [Fact]
    public void EveryGame_EndsWithAWinner_OrReachesDaySevenHundredThirty_AndTheDistributionIsReported()
    {
        var content = AggressionFixtures.Content();
        var tally = new SortedDictionary<string, int>();
        foreach (int rivals in new[] { 1, 3, 5 })
            foreach (int seed in Enumerable.Range(1, 20))
            {
                var r = RivalSimulation.Run(content, new RivalSimOptions(seed, rivals, 730));
                string kind;
                if (r.Outcome == GameOutcome.Won)
                {
                    kind = "player won";
                    Assert.Equal(r.Player.GuildId, Assert.Single(r.Guilds.Where(g => !g.Eliminated)).GuildId);   // exactly one guild stands: the player
                }
                else if (r.Outcome == GameOutcome.Lost)
                {
                    kind = r.WinnerId != null ? "rival won" : "player lost, rivals still fighting";
                    Assert.True(r.Player.Eliminated);
                    if (r.WinnerId != null) Assert.Equal(1, r.Guilds.Count(g => !g.Eliminated));
                }
                else
                {
                    kind = "day 730 reached";
                    Assert.Equal(730, r.EndDay);
                    Assert.True(r.Guilds.Count(g => !g.Eliminated) >= 2);   // nobody had won
                }
                Assert.InRange(r.EndDay, 1, 730);
                tally[$"{rivals} rival(s): {kind}"] = tally.GetValueOrDefault($"{rivals} rival(s): {kind}") + 1;
            }
        foreach (var kv in tally) _out.WriteLine($"{kv.Key}: {kv.Value}");
        Assert.Equal(60, tally.Values.Sum());
    }

    [Fact]
    public void TheSimulationStopsAtTheEndOfTheGame_AndNothingProcessesAfterwards()
    {
        var content = AggressionFixtures.Content();
        for (int seed = 1; seed <= 20; seed++)
        {
            int dayAtEnd = -1;
            int startedAfter = 0;
            var r = RivalSimulation.Run(content, new RivalSimOptions(seed, 1, 730), setup: (w, planner, clock) =>
            {
                new GameStateProbe(w, clock, d => dayAtEnd = d);
                planner.MissionStarted += s => { if (dayAtEnd >= 0 && s.On.DaysSinceStart > dayAtEnd) startedAfter++; };
            });
            Assert.Equal(0, startedAfter);
            if (dayAtEnd >= 0) Assert.Equal(dayAtEnd, r.EndDay);
        }
    }

    /// <summary>Records the date the world became over (set by the game state the simulation attaches).</summary>
    sealed class GameStateProbe
    {
        public GameStateProbe(WorldState w, GameClock clock, Action<int> over) =>
            clock.DayAdvanced += d => { if (w.IsOver) over(d.DaysSinceStart); };
    }
}
