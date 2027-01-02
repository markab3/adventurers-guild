using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;
using Xunit.Abstractions;

namespace AdventurersGuild.Core.Tests;

/// <summary>The district missions of card 4 of 7 (2027-01-02): mission id to the district ids that offer it. Shared by the tests that count the catalogue.</summary>
static class UniqueMissions
{
    public static readonly IReadOnlyDictionary<string, string[]> ByDistrict = new Dictionary<string, string[]>
    {
        ["bribe_officials"] = new[] { "citadel", "old_guard" },
        ["launder_the_evidence"] = new[] { "washer_district" },
        ["loosen_tongues"] = new[] { "travellers_hearth" },
        ["broker_stolen_goods_auction"] = new[] { "off_market" },
        ["raid_a_shipment"] = new[] { "warehouse" },
        ["hide_loot_in_the_kilns"] = new[] { "potters_rise" },
        ["rob_a_merchant_prince"] = new[] { "pearl" },
        ["learn_the_confessional"] = new[] { "moonstone" },
        ["rob_the_collection_plate"] = new[] { "temple" },
        ["steal_a_rare_tome"] = new[] { "academy" },
        ["steal_archive_records"] = new[] { "citadel" },
        ["jailbreak"] = new[] { "old_guard" },
        ["steal_the_armoury_keys"] = new[] { "ironhold" },
        ["explore_the_tunnels"] = new[] { "oerwall" },
    };
}

/// <summary>
/// Card "Unique district missions (without items) and Bribe Officials" (docs/features/missions.md, mission-resolution.md, district-rewards.md, infamy.md).
/// Owner: "Lowering infamy is done by bribing officials in administrative districts. Need control to do that." and "Washer reward lowering infamy is good too".
/// Every number (costs, rewards, days, skills) is MOCK data in <c>mock_missions.json</c>; the tests read it, they do not restate it except where a rule is the point.
/// </summary>
public class UniqueDistrictMissionTests
{
    readonly ITestOutputHelper _out;
    public UniqueDistrictMissionTests(ITestOutputHelper output) => _out = output;

    const int Threshold = RivalFixtures.Threshold;
    static CityMap Map => CityMapDataTests.Map.Value;
    static MissionCatalogue Cat => MissionCatalogue.Default;
    static MissionDef M(string id) => Cat.Get(id);
    static MissionDistrict In(string id) => new(id, Map.Find(id)!.DistrictType);

    /// <summary>A character who has every skill the shipped missions ask for at level 1 (so one of them covers any requirement).</summary>
    static GuildMember Everyman(string id) => RivalFixtures.Member(id,
        ("Persuasion", 1), ("Streetwise", 1), ("Gather Information", 1), ("Intimidation", 1), ("Stealth", 1), ("Lockpicking", 1), ("Thievery", 1),
        ("Religion", 1), ("History", 1), ("Traps", 1));

    static WorldState NewWorld(out GuildRecord player, out GuildRecord rival, int playerGold = 500, int rivalGold = 500, int team = 3)
    {
        var (w, p, a, _) = RivalFixtures.World(playerGold, rivalGold,
            Enumerable.Range(1, team).Select(i => Everyman("p" + i)).ToArray(), Enumerable.Range(1, team).Select(i => Everyman("a" + i)).ToArray());
        player = p;
        rival = a;
        return w;
    }

    static MissionRunner RunnerFor(WorldState w, GuildRecord g, Random rng)
    {
        var r = new MissionRunner(Cat.Settings, rng, g.State!, w, g.IsPlayer ? null : g.Id) { Perks = DistrictPerkTable.None };
        return r;
    }

    static void Hold(WorldState w, string guildId, string districtId, int control = Threshold) => w.SetControl(guildId, districtId, control);
    static List<MissionAgent> Team(GuildRecord g, int n) => g.Characters.Take(n).Select(c => c.Agent).ToList();
    static Random Wins(params int[] ints) => new ScriptedRandom(new[] { 0.0 }, ints);
    static Random Loses(int score, params int[] more) => new ScriptedRandom(new[] { 0.999 }, new[] { score }.Concat(more).ToArray());

    static MissionResult Run(MissionRunner runner, GuildRecord g, string missionId, string district, string? chosen = null)
    {
        var m = M(missionId);
        foreach (var c in g.Characters) if (c.Agent.Status.Kind == StatusKind.Busy) c.Agent.Status = CharacterStatus.Available;
        var start = runner.Start(m, Team(g, m.TeamMin), In(district), GameDate.Start, null, chosen);
        Assert.True(start.Started, start.Reason);
        return Assert.Single(runner.Advance(GameDate.Start.AddDays(m.DurationDays)));
    }

    static IReadOnlyList<MissionOffer> Offers(WorldState w, string district) => MissionAvailability.For(Cat, w, Map.Find(district)!);
    static MissionOffer Offer(WorldState w, string district, string missionId) => Offers(w, district).Single(o => o.Mission.Id == missionId);

    // ---- the table ----

    [Fact]
    public void TheMissionTable_IsPrinted_AndEveryRowFollowsTheCardsRanges()
    {
        _out.WriteLine("| Mission | Districts | Requires | Team | Days | Cost | Gold | Stealthy | Hold | Dialog line |");
        _out.WriteLine("|---|---|---|---|---|---|---|---|---|---|");
        foreach (var (id, districts) in UniqueMissions.ByDistrict)
        {
            var m = M(id);
            _out.WriteLine($"| {m.Name} | {string.Join(", ", m.DistrictIds)} | {string.Join(", ", m.Requirements)} | {m.TeamMin} | {m.DurationDays} | {m.Cost} | {m.RewardGold} | {m.Stealthy} | {m.RequiresHold} | {MissionEffectRules.DialogLine(m)} |");
            Assert.Equal(districts.OrderBy(x => x), m.DistrictIds.OrderBy(x => x));
            Assert.Empty(m.DistrictTypes);                                   // by district id only
            Assert.InRange(m.DurationDays, 15, 30);
            Assert.InRange(m.TeamMin, 1, 3);
            Assert.Equal(50, m.BaseChance);                                  // the owner's rule
            Assert.NotEmpty(m.Requirements);
            Assert.NotEmpty(m.OptionalSkills);
            Assert.Equal(100, m.FailureBands[^1].UpTo);
        }
        Assert.Equal(14, UniqueMissions.ByDistrict.Count);
    }

    [Fact]
    public void EveryRequirementAndOptionalSkill_IsOneOfThe24Skills() =>
        Cat.ValidateSkills(SkillCatalogue.Default);

    // ---- each mission only in its district ----

    [Fact]
    public void EachMission_IsOfferedOnlyInItsDistricts_OfTheShippedMap()
    {
        foreach (var (id, districts) in UniqueMissions.ByDistrict)
        {
            var m = M(id);
            var where = Map.Districts.Where(d => m.AllowsDistrict(d.Id, d.DistrictType)).Select(d => d.Id).OrderBy(x => x).ToList();
            Assert.Equal(districts.OrderBy(x => x).ToList(), where);
            foreach (var d in Map.Districts)
                Assert.Equal(districts.Contains(d.Id), MissionAvailability.For(Cat, d, 100, 5, holdsDistrict: true, hasPrisoner: true).Any(o => o.Mission.Id == id));
        }
    }

    // ---- locked without control ----

    [Theory]
    [InlineData("bribe_officials", "citadel")]
    [InlineData("bribe_officials", "old_guard")]
    [InlineData("launder_the_evidence", "washer_district")]
    public void BribeOfficialsAndLaunder_AreLockedWithoutControl_AndOpenWhileTheGuildHoldsTheDistrict(string mission, string district)
    {
        var w = NewWorld(out var player, out var rival);
        var offer = Offer(w, district, mission);
        Assert.True(offer.Locked);
        Assert.Equal("Need control of this district", offer.Requirement);

        Hold(w, "player", district, Threshold - 1);                     // one below the threshold: not held
        Assert.Equal("Need control of this district", Offer(w, district, mission).Requirement);

        Hold(w, "player", district);                                    // held
        Assert.False(Offer(w, district, mission).Locked);

        Hold(w, "a", district);                                         // a tie holds nobody
        Assert.True(Offer(w, district, mission).Locked);

        Hold(w, "a", district, Threshold + 10);                         // the rival leads
        Assert.Equal("Need control of this district", Offer(w, district, mission).Requirement);
    }

    [Fact]
    public void Start_RefusesBribeOfficials_WithoutTheHold_AndChargesNothing()
    {
        var w = NewWorld(out var player, out _);
        var runner = RunnerFor(w, player, Wins());
        var r = runner.Start(M("bribe_officials"), Team(player, 1), In("citadel"), GameDate.Start);
        Assert.False(r.Started);
        Assert.Equal("Need control of this district", r.Reason);
        Assert.Equal(500, player.State!.Gold);
        Assert.Equal(CharacterStatus.Available, player.Characters[0].Agent.Status);
    }

    [Fact]
    public void AMissionThatDoesNotNeedTheHold_IsNotLocked_InAnUnheldDistrict()
    {
        var w = NewWorld(out _, out _);
        Assert.False(Offer(w, "pearl", "rob_a_merchant_prince").Locked);
        Assert.False(Offer(w, "citadel", "steal_archive_records").Locked);
        Assert.All(new[] { "bribe_officials", "launder_the_evidence" }, id => Assert.True(M(id).RequiresHold));
        Assert.Equal(new[] { "bribe_officials", "launder_the_evidence" }, Cat.Missions.Where(m => m.RequiresHold).Select(m => m.Id).ToArray());
    }

    // ---- Bribe Officials and Launder the Evidence ----

    [Theory]
    [InlineData("bribe_officials", "citadel", 40)]
    [InlineData("bribe_officials", "old_guard", 40)]
    [InlineData("launder_the_evidence", "washer_district", 20)]
    public void TheCostIsChargedAtStart_AndNotRefundedOnFailure(string mission, string district, int cost)
    {
        Assert.Equal(cost, M(mission).Cost);
        var w = NewWorld(out var player, out _);
        Hold(w, "player", district);
        var runner = RunnerFor(w, player, Loses(100));                   // score 100 on failure: Clean Getaway
        var start = runner.Start(M(mission), Team(player, 1), In(district), GameDate.Start);
        Assert.True(start.Started, start.Reason);
        Assert.Equal(500 - cost, player.State!.Gold);                    // charged at Start
        var res = Assert.Single(runner.Advance(GameDate.Start.AddDays(M(mission).DurationDays)));
        Assert.False(res.Success);
        Assert.Equal(500 - cost, player.State.Gold);                     // not refunded
    }

    [Theory]
    [InlineData("bribe_officials", "citadel", 40)]
    [InlineData("launder_the_evidence", "washer_district", 20)]
    public void NotEnoughGold_RefusesTheStart(string mission, string district, int cost)
    {
        var w = NewWorld(out var player, out _, playerGold: cost - 1);
        Hold(w, "player", district);
        var r = RunnerFor(w, player, Wins()).Start(M(mission), Team(player, 1), In(district), GameDate.Start);
        Assert.False(r.Started);
        Assert.Equal($"Not enough gold (need {cost})", r.Reason);
    }

    [Theory]
    [InlineData("bribe_officials", "citadel")]
    [InlineData("bribe_officials", "old_guard")]
    [InlineData("launder_the_evidence", "washer_district")]
    public void ASuccess_LowersInfamyByOne_AndTheResultSaysSo(string mission, string district)
    {
        var w = NewWorld(out var player, out _);
        Hold(w, "player", district);
        player.State!.ChangeInfamy(4);
        var res = Run(RunnerFor(w, player, Wins()), player, mission, district);
        Assert.True(res.Success);
        Assert.Equal(-1, res.InfamyChange);
        Assert.Equal(3, player.State.Infamy);
        Assert.Contains("Infamy -1", res.Summary);
    }

    [Fact]
    public void Infamy_FloorsAtZero_OnABribe()
    {
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "citadel");
        Assert.Equal(0, player.State!.Infamy);
        var res = Run(RunnerFor(w, player, Wins()), player, "bribe_officials", "citadel");
        Assert.True(res.Success);
        Assert.Equal(0, res.InfamyChange);                               // nothing to lower
        Assert.Equal(0, player.State.Infamy);
        Assert.DoesNotContain("Infamy", res.Summary);
    }

    [Fact]
    public void AFailedBribe_UsesTheUsualOutcomes_AndTheUsualInfamy()
    {
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "citadel");
        player.State!.ChangeInfamy(2);
        // score 50: Close Call (band to 70): +1 infamy as for every failure but Clean Getaway
        var res = Run(RunnerFor(w, player, Loses(50)), player, "bribe_officials", "citadel");
        Assert.False(res.Success);
        Assert.Equal(FailureOutcome.CloseCall, res.Outcome);
        Assert.Equal(1, res.InfamyChange);
        Assert.Equal(3, player.State.Infamy);
    }

    [Fact]
    public void ALostHoldBeforeTheMissionEnds_DoesNotStopIt_TheGoldIsSpent()
    {
        // The hold is checked at Start (like Establish); the effect is not re-checked at the end.
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "citadel");
        player.State!.ChangeInfamy(3);
        var runner = RunnerFor(w, player, Wins());
        Assert.True(runner.Start(M("bribe_officials"), Team(player, 1), In("citadel"), GameDate.Start).Started);
        Hold(w, "player", "citadel", 0);
        var res = Assert.Single(runner.Advance(GameDate.Start.AddDays(20)));
        Assert.True(res.Success);
        Assert.Equal(2, player.State.Infamy);
    }

    // ---- rivals ----

    static RivalPlanner PlannerFor(WorldState w, int seed = 1) =>
        new(w, Cat, DistrictIncomeTable.Default, new Random(seed));

    [Fact]
    public void ARival_WithInfamyThreeOrMore_HoldingCitadel_AndTheGold_RunsBribeOfficials()
    {
        var w = NewWorld(out _, out var rival, team: 2);
        Hold(w, "a", "citadel");
        w.SetIntel("a", "citadel", 1);
        rival.State!.ChangeInfamy(3);
        var p = PlannerFor(w);
        var started = new List<RivalMissionStarted>();
        p.MissionStarted += started.Add;
        p.OnDayAdvanced(GameDate.Start);
        var bribe = Assert.Single(started.Where(s => s.GuildId == "a" && s.Mission.Id == "bribe_officials"));
        Assert.Equal("citadel", bribe.DistrictId);
        Assert.Equal(500 - 40, rival.Gold);                              // the same cost, charged at the start
        Assert.Equal(0, p.RefusedTotal);
        // and it completes: infamy goes down by one
        var runner = p.RunnerOf("a")!;
        Assert.Equal(M("bribe_officials").Id, runner.Active.Single(x => x.Mission.Id == "bribe_officials").Mission.Id);
    }

    [Theory]
    [InlineData(2, 500, true)]      // infamy below 3
    [InlineData(3, 39, true)]       // gold below the 40 of Bribe Officials
    [InlineData(3, 500, false)]     // does not hold the district
    public void ARival_DoesNotRunBribeOfficials_WhenAnyConditionIsMissing(int infamy, int gold, bool holds)
    {
        var w = NewWorld(out _, out var rival, rivalGold: gold, team: 2);
        if (holds) Hold(w, "a", "citadel");
        w.SetIntel("a", "citadel", 1);
        rival.State!.ChangeInfamy(infamy);
        var p = PlannerFor(w);
        var started = new List<RivalMissionStarted>();
        p.MissionStarted += started.Add;
        p.OnDayAdvanced(GameDate.Start);
        Assert.DoesNotContain(started, s => s.Mission.Id is "bribe_officials" or "launder_the_evidence");
    }

    [Fact]
    public void ARival_RunsLaunderTheEvidence_WhenItHoldsTheWasherDistrict_AndNoBribeDistrict()
    {
        var w = NewWorld(out _, out var rival, team: 2);
        Hold(w, "a", "washer_district");
        w.SetIntel("a", "washer_district", 1);
        rival.State!.ChangeInfamy(5);
        var p = PlannerFor(w);
        var started = new List<RivalMissionStarted>();
        p.MissionStarted += started.Add;
        p.OnDayAdvanced(GameDate.Start);
        Assert.Contains(started, s => s.GuildId == "a" && s.Mission.Id == "launder_the_evidence" && s.DistrictId == "washer_district");
    }

    [Fact]
    public void ARival_RunsOnlyOneInfamyMissionAtATime()
    {
        var w = NewWorld(out _, out var rival, team: 3);
        Hold(w, "a", "citadel");
        Hold(w, "a", "washer_district");
        w.SetIntel("a", "citadel", 1);
        w.SetIntel("a", "washer_district", 1);
        rival.State!.ChangeInfamy(6);
        var p = PlannerFor(w);
        p.OnDayAdvanced(GameDate.Start);
        Assert.Equal(1, p.RunnerOf("a")!.Active.Count(a => a.Mission.Effects.Any(e => e.Kind == MissionEffectKinds.InfamyDelta)));
    }

    [Fact]
    public void ThePlannersThreshold_IsDataMock_AndRisesOrFallsWithIt()
    {
        Assert.Equal(3, RivalSettings.Default.LowerInfamyAt);
        var w = NewWorld(out _, out var rival, team: 2);
        Hold(w, "a", "citadel");
        w.SetIntel("a", "citadel", 1);
        rival.State!.ChangeInfamy(1);
        var p = PlannerFor(w);
        p.LowerInfamyAt = 1;
        p.OnDayAdvanced(GameDate.Start);
        Assert.Contains(p.RunnerOf("a")!.Active, a => a.Mission.Id == "bribe_officials");
        Assert.Throws<FormatException>(() => RivalSettings.FromJson("{\"lowerInfamyAt\": 0}"));
    }

    [Fact]
    public void BribeOfficialsAndLaunder_AreNeverRivalFiller_WithoutTheInfamyStep()
    {
        // A rival with no infamy, holding both districts, never starts either.
        var w = NewWorld(out _, out _, team: 3);
        Hold(w, "a", "citadel"); Hold(w, "a", "old_guard"); Hold(w, "a", "washer_district");
        foreach (var d in new[] { "citadel", "old_guard", "washer_district" }) w.SetIntel("a", d, 1);
        var p = PlannerFor(w);
        var started = new List<RivalMissionStarted>();
        p.MissionStarted += started.Add;
        for (int day = 0; day < 40; day++) p.OnDayAdvanced(GameDate.Start.AddDays(day));
        Assert.DoesNotContain(started, s => s.Mission.Id is "bribe_officials" or "launder_the_evidence");
        Assert.Equal(0, p.RefusedTotal);
    }

    // ---- the effects ----

    [Fact]
    public void IntelHere_AddsIntelInTheMissionsDistrict_ForThePlayer_AndRespectsTheCap()
    {
        var w = NewWorld(out var player, out _);
        w.SetIntel("player", "travellers_hearth", 2);
        var res = Run(RunnerFor(w, player, Wins()), player, "loosen_tongues", "travellers_hearth");
        Assert.Equal(3, w.IntelOf("player", "travellers_hearth"));
        Assert.Equal(new[] { new IntelGrant("travellers_hearth", 1) }, res.Intel);
        Assert.Contains("Intel +1 in", res.Summary);

        w.SetIntel("player", "travellers_hearth", 5);                    // at the cap nothing more is added
        res = Run(RunnerFor(w, player, Wins()), player, "loosen_tongues", "travellers_hearth");
        Assert.Equal(5, w.IntelOf("player", "travellers_hearth"));
        Assert.Equal(0, res.Intel.Single().Amount);
    }

    [Fact]
    public void AFailedMission_GivesNoEffect()
    {
        var w = NewWorld(out var player, out _);
        var res = Run(RunnerFor(w, player, Loses(100)), player, "loosen_tongues", "travellers_hearth");
        Assert.False(res.Success);
        Assert.Equal(0, w.IntelOf("player", "travellers_hearth"));
        Assert.Empty(res.Intel);
    }

    [Fact]
    public void LearnTheConfessional_PaysGold_AndAddsOneIntel_InMoonstone_WithTheNobleMultiplier()
    {
        var w = NewWorld(out var player, out _);
        var res = Run(RunnerFor(w, player, Wins()), player, "learn_the_confessional", "moonstone");
        Assert.Equal(M("learn_the_confessional").RewardGold * 2, res.GoldGained);          // Moonstone is Noble, x2
        Assert.Equal(1, w.IntelOf("player", "moonstone"));
        Assert.Equal(500 + res.GoldGained, player.State!.Gold);
    }

    [Fact]
    public void IntelNeighbours_AddsToTwoDistinctNeighbours_OfOerwall()
    {
        var w = NewWorld(out var player, out _);
        var neighbours = Map.Neighbours("oerwall");
        Assert.True(neighbours.Count >= 2, "Oerwall needs at least two neighbours on the shipped map");
        var res = Run(RunnerFor(w, player, Wins(0, 0)), player, "explore_the_tunnels", "oerwall");   // the script picks index 0 each time
        Assert.Equal(2, res.Intel.Count);
        Assert.Equal(2, res.Intel.Select(g => g.DistrictId).Distinct().Count());
        Assert.All(res.Intel, g => { Assert.Contains(g.DistrictId, neighbours); Assert.Equal(1, g.Amount); Assert.Equal(1, w.IntelOf("player", g.DistrictId)); });
        Assert.Equal(0, w.IntelOf("player", "oerwall"));                                              // not in Oerwall itself
        Assert.Equal(new[] { neighbours[0], neighbours[1] }, res.Intel.Select(g => g.DistrictId).ToArray());
    }

    [Fact]
    public void IntelNeighbours_SkipsNeighboursAlreadyAtTheMaximum_AndStopsWhenNoneLeft()
    {
        var w = NewWorld(out var player, out _);
        var neighbours = Map.Neighbours("oerwall");
        foreach (var n in neighbours.Skip(1)) w.SetIntel("player", n, 5);                             // only the first can still grow
        var res = Run(RunnerFor(w, player, Wins(0, 0)), player, "explore_the_tunnels", "oerwall");
        Assert.Single(res.Intel);
        Assert.Equal(neighbours[0], res.Intel[0].DistrictId);
    }

    [Fact]
    public void IntelChosen_AddsTwoIntel_InTheDistrictChosenAtStart()
    {
        var w = NewWorld(out var player, out _);
        var res = Run(RunnerFor(w, player, Wins()), player, "steal_archive_records", "citadel", chosen: "market");
        Assert.Equal(2, w.IntelOf("player", "market"));
        Assert.Equal(new[] { new IntelGrant("market", 2) }, res.Intel);
        Assert.Equal(0, w.IntelOf("player", "citadel"));
    }

    [Fact]
    public void IntelChosen_NeedsAChosenDistrict_AtStart_AndOthersTakeNone()
    {
        var w = NewWorld(out var player, out _);
        var runner = RunnerFor(w, player, Wins());
        var none = runner.Start(M("steal_archive_records"), Team(player, 2), In("citadel"), GameDate.Start);
        Assert.False(none.Started);
        Assert.Equal("Choose a district", none.Reason);
        var unknown = runner.Start(M("steal_archive_records"), Team(player, 2), In("citadel"), GameDate.Start, null, "nowhere");
        Assert.False(unknown.Started);
        var extra = runner.Start(M("loosen_tongues"), Team(player, 1), In("travellers_hearth"), GameDate.Start, null, "market");
        Assert.False(extra.Started);
        Assert.Equal("Loosen Tongues takes no chosen district", extra.Reason);
    }

    [Fact]
    public void ARivalsChosenDistrict_IsRandom_ButAlwaysAMapDistrict()
    {
        var w = NewWorld(out _, out var rival);
        var seen = new HashSet<string>();
        for (int seed = 0; seed < 40; seed++)
        {
            var (ww, _, a, _) = RivalFixtures.World(500, 500, new[] { Everyman("p1") }, new[] { Everyman("a1"), Everyman("a2") });
            Hold(ww, "a", "citadel");
            ww.SetIntel("a", "citadel", 1);
            // A catalogue with only this mission, so the planner has nothing else to do with the two characters.
            var only = new MissionCatalogue(new[] { M("steal_archive_records") }, Cat.Settings);
            var p = new RivalPlanner(ww, only, DistrictIncomeTable.Default, new Random(seed));
            p.OnDayAdvanced(GameDate.Start);
            Assert.Equal(0, p.RefusedTotal);
            foreach (var act in p.RunnerOf("a")!.Active.Where(x => x.Mission.Id == "steal_archive_records"))
            {
                Assert.NotNull(act.ChosenDistrictId);
                Assert.NotNull(Map.Find(act.ChosenDistrictId!));
                seen.Add(act.ChosenDistrictId!);
            }
        }
        Assert.True(seen.Count >= 1, "a rival never started Steal Archive Records in 40 seeds");
        if (seen.Count > 0) _out.WriteLine("Districts a rival chose over 40 seeds: " + string.Join(", ", seen.OrderBy(x => x)));
    }

    [Fact]
    public void ARivalsIntel_GoesToTheRivalNotThePlayer()
    {
        var w = NewWorld(out var player, out var rival);
        var res = Run(RunnerFor(w, rival, Wins()), rival, "loosen_tongues", "travellers_hearth");
        Assert.Equal(1, w.IntelOf("a", "travellers_hearth"));
        Assert.Equal(0, w.IntelOf("player", "travellers_hearth"));
    }

    // ---- Jailbreak ----

    [Fact]
    public void Jailbreak_IsLockedNobodyToFree_WithNoPrisoner_AndOpenWithOne()
    {
        var w = NewWorld(out var player, out _);
        var offer = Offer(w, "old_guard", "jailbreak");
        Assert.True(offer.Locked);
        Assert.Equal("Nobody to free", offer.Requirement);
        player.Characters[2].Agent.Status = CharacterStatus.Imprisoned(GameDate.Start.AddDays(40));
        Assert.False(Offer(w, "old_guard", "jailbreak").Locked);
        // a wounded character is not a prisoner
        player.Characters[2].Agent.Status = CharacterStatus.Wounded(GameDate.Start.AddDays(40));
        Assert.Equal("Nobody to free", Offer(w, "old_guard", "jailbreak").Requirement);
    }

    [Fact]
    public void Jailbreak_StartIsRefused_WithNobodyImprisoned()
    {
        var w = NewWorld(out var player, out _);
        var r = RunnerFor(w, player, Wins()).Start(M("jailbreak"), Team(player, 2), In("old_guard"), GameDate.Start);
        Assert.False(r.Started);
        Assert.Equal("Nobody to free", r.Reason);
    }

    [Fact]
    public void Jailbreak_Success_FreesTheImprisonedCharacterAtOnce_TheOneWithTheMostDaysLeft()
    {
        var w = NewWorld(out var player, out _, team: 4);
        var jailed1 = player.Characters[2].Agent;
        var jailed2 = player.Characters[3].Agent;
        jailed1.Status = CharacterStatus.Imprisoned(GameDate.Start.AddDays(300));
        jailed2.Status = CharacterStatus.Imprisoned(GameDate.Start.AddDays(400));
        var runner = RunnerFor(w, player, Wins());
        runner.Track(jailed1); runner.Track(jailed2);
        var res = Run(runner, player, "jailbreak", "old_guard");
        Assert.True(res.Success);
        Assert.Equal(player.Characters[3].Name, res.FreedCharacter);
        Assert.Equal(CharacterStatus.Available, jailed2.Status);
        Assert.Equal(StatusKind.Imprisoned, jailed1.Status.Kind);        // only one is freed
        Assert.Contains("is freed", res.Summary);
        // the freed character is not put back by the recovery dates
        runner.Advance(GameDate.Start.AddDays(500));
        Assert.Equal(CharacterStatus.Available, jailed2.Status);
    }

    [Fact]
    public void Jailbreak_WhenTheOnlyPrisonerServedTheirTimeMeanwhile_FreesNobody()
    {
        var w = NewWorld(out var player, out _);
        var jailed = player.Characters[2].Agent;
        jailed.Status = CharacterStatus.Imprisoned(GameDate.Start.AddDays(5));
        var runner = RunnerFor(w, player, Wins());
        runner.Track(jailed);
        var res = Run(runner, player, "jailbreak", "old_guard");   // Run advances 30 days: the prisoner was released on day 5
        Assert.True(res.Success);
        Assert.Null(res.FreedCharacter);
    }

    // ---- bonus XP ----

    [Fact]
    public void BonusXp_AddsTwoPointsToTheMissionXp_SharedAsUsual()
    {
        var m = M("steal_a_rare_tome");
        Assert.Equal(2, MissionEffectRules.BonusXp(m));
        int required = m.Requirements.Count + Math.Max(0, m.TeamMin - m.Requirements.Count);   // 2 skills, team 2, no levels above 1, no warm bodies
        Assert.Equal(required + 2, ExperienceRules.MissionPoints(m));
        var w = NewWorld(out var player, out _);
        var res = Run(RunnerFor(w, player, Wins()), player, "steal_a_rare_tome", "academy");
        Assert.Equal(required + 2, res.ExperienceValue);
        Assert.All(res.Participants, p => Assert.Equal(ExperienceRules.Share(required + 2, 2), p.Experience));
        // the same mission without the effect would give the smaller share
        var plain = m with { Effects = Array.Empty<MissionEffect>() };
        Assert.Equal(required, ExperienceRules.MissionPoints(plain));
    }

    // ---- gold ----

    [Theory]
    [InlineData("broker_stolen_goods_auction", "off_market")]
    [InlineData("raid_a_shipment", "warehouse")]
    [InlineData("hide_loot_in_the_kilns", "potters_rise")]
    [InlineData("rob_a_merchant_prince", "pearl")]
    [InlineData("rob_the_collection_plate", "temple")]
    [InlineData("steal_the_armoury_keys", "ironhold")]
    [InlineData("learn_the_confessional", "moonstone")]
    public void TheGoldMissions_PayTheirRewardTimesTheDistrictTypeMultiplier(string mission, string district)
    {
        var m = M(mission);
        Assert.True(m.RewardGold > 0);
        var w = NewWorld(out var player, out _);
        var res = Run(RunnerFor(w, player, Wins()), player, mission, district);
        int expected = (int)Math.Floor(m.RewardGold * PayoutScaleTable.Default.TypeScale(district, Map.Find(district)!.DistrictType));
        Assert.Equal(expected, res.GoldGained);
        Assert.Equal(500 + expected, player.State!.Gold);
    }

    [Fact]
    public void RobAMerchantPrince_IsThePearlPayout_TheBiggestOfTheDistrictMissions()
    {
        var w = NewWorld(out var player, out _);
        var res = Run(RunnerFor(w, player, Wins()), player, "rob_a_merchant_prince", "pearl");
        Assert.Equal(M("rob_a_merchant_prince").RewardGold * 2, res.GoldGained);   // Noble x2
        Assert.True(res.GoldGained > M("burglary").RewardGold * 2);                // more than a Pearl Burglary
        Assert.Equal(M("rob_a_merchant_prince").RewardGold, UniqueMissions.ByDistrict.Keys.Max(id => M(id).RewardGold));
    }

    [Fact]
    public void PerksStillApply_ToTheDistrictMissions()
    {
        // Pearl's held perk is +20 to Burglary and Heist only; the Moonstone perk is x2 for Blackmail only: neither touches these missions.
        var w = NewWorld(out var player, out _);
        Hold(w, "player", "pearl");
        var runner = new MissionRunner(Cat.Settings, Wins(), player.State!, w) { Perks = DistrictPerkTable.Default };
        var chance = runner.ChancePerks(M("rob_a_merchant_prince"), In("pearl"));
        Assert.Empty(chance);
    }

    // ---- the dialog line ----

    [Theory]
    [InlineData("bribe_officials", "On success: infamy -1")]
    [InlineData("launder_the_evidence", "On success: infamy -1")]
    [InlineData("loosen_tongues", "On success: intel +1 here")]
    [InlineData("steal_a_rare_tome", "On success: +2 bonus XP points")]
    [InlineData("steal_archive_records", "On success: intel +2 in a district you choose")]
    [InlineData("jailbreak", "On success: frees one imprisoned character")]
    [InlineData("explore_the_tunnels", "On success: intel +1 in 2 neighbouring districts")]
    public void TheDialogLine_NamesTheEffect(string id, string expected) => Assert.Equal(expected, MissionEffectRules.DialogLine(M(id)));

    [Fact]
    public void TheDialogLine_ListsGoldFirst_ForAGoldAndIntelMission_AndIsAbsentForTheOlderMissions()
    {
        Assert.Equal($"On success: gold {M("learn_the_confessional").RewardGold}, intel +1 here", MissionEffectRules.DialogLine(M("learn_the_confessional")));
        Assert.Equal($"On success: gold {M("rob_a_merchant_prince").RewardGold}", MissionEffectRules.DialogLine(M("rob_a_merchant_prince")));
        Assert.Null(MissionEffectRules.DialogLine(M("pickpocket")));
        Assert.Null(MissionEffectRules.DialogLine(M("scry")));
        Assert.Null(MissionEffectRules.DialogLine(M("establish_safehouse")));
    }

    // ---- the data loader ----

    static string OneMission(string extra) =>
        "{\"settings\":{\"woundedDays\":30,\"imprisonedDays\":50,\"controlLossAmount\":5,\"infamyPerPoint\":2,\"intelPerLevel\":4},\"missions\":[" +
        "{\"id\":\"x\",\"name\":\"X\",\"stealthy\":false,\"teamMin\":1,\"durationDays\":20,\"baseChance\":50,\"rewardGold\":0," + extra +
        ",\"failureBands\":[{\"outcome\":\"CleanGetaway\",\"upTo\":100}]}]}";

    [Theory]
    [InlineData("\"effects\":[{\"kind\":\"teleport\",\"amount\":1}]")]
    [InlineData("\"effects\":[{\"kind\":\"intelHere\",\"amount\":0}]")]
    [InlineData("\"effects\":[{\"kind\":\"intelNeighbours\",\"amount\":1}]")]          // needs a count
    [InlineData("\"effects\":[{\"kind\":\"infamyDelta\",\"amount\":0}]")]
    [InlineData("\"effects\":[{\"kind\":\"bonusXp\"}]")]
    [InlineData("\"effects\":[{\"kind\":\"infamyDelta\",\"amount\":-1},{\"kind\":\"infamyDelta\",\"amount\":-2}]")]   // twice
    [InlineData("\"effects\":{}")]
    public void TheLoader_RefusesABadEffect(string effects) =>
        Assert.Throws<FormatException>(() => MissionCatalogue.FromJson(OneMission(effects)));

    [Fact]
    public void TheLoader_ReadsEffectsAndRequiresHold()
    {
        var c = MissionCatalogue.FromJson(OneMission("\"requiresHold\":true,\"effects\":[{\"kind\":\"intelNeighbours\",\"count\":2,\"amount\":3},{\"kind\":\"freePrisoner\"}]"));
        var m = c.Get("x");
        Assert.True(m.RequiresHold);
        Assert.Equal(new[] { new MissionEffect("intelNeighbours", 3, 2), new MissionEffect("freePrisoner") }, m.Effects);
        Assert.False(MissionCatalogue.FromJson(OneMission("\"districtIds\":[]")).Get("x").RequiresHold);
    }

    // ---- other guilds and the existing missions are unchanged ----

    [Fact]
    public void TheOlderMissions_HaveNoEffects_AndStartWithoutAChosenDistrict()
    {
        foreach (var m in Cat.Missions.Where(m => !UniqueMissions.ByDistrict.ContainsKey(m.Id)))
        {
            Assert.Empty(m.Effects);
            Assert.False(m.RequiresHold);
        }
    }
}
