using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>Intel levels 0 to 5 and the IntelView query (owner 2026-12-30, docs/features/intel-levels.md). Uses the elimination arena: player, rivals "a" and "b".</summary>
public class IntelViewTests
{
    static IntelView View(WorldState w, string guild, string district) => w.IntelViewOf(guild, district);

    [Fact]
    public void TheScaleRunsFromZeroToFive_AndGatherIntelStopsAtTheCap()
    {
        var (w, _, _, _) = Arena.World();
        Assert.Equal(5, w.Settings.IntelMax);
        Assert.Equal(0, w.IntelOf(Arena.ADistrict));
        for (int i = 0; i < 9; i++) w.RaiseIntel(Arena.ADistrict, 1, GameDate.Start);
        Assert.Equal(5, w.IntelOf(Arena.ADistrict));
        Assert.Equal(5, w.RaiseIntel("a", Arena.PlayerDistrict, 99, GameDate.Start));   // a rival caps at 5 too
        w.SetIntel(Arena.ADistrict, 50);
        Assert.Equal(5, w.IntelOf(Arena.ADistrict));
    }

    [Fact]
    public void ASuccessfulGatherIntel_RaisesByOne_UpToFive_ForPlayerAndRival()
    {
        var (w, p, a, _) = Arena.World();
        var gather = Arena.Catalogue.Get("gather_intel");
        a.State!.TryHire(new HireCandidate("Scout", "Thief", new AbilityScores(10, 10, 10, 10, 10, 10), new Dictionary<string, int> { ["Gather Information"] = 1 }, 10, 0, "City", 7), "scout");
        p.State!.TryHire(new HireCandidate("Scout", "Thief", new AbilityScores(10, 10, 10, 10, 10, 10), new Dictionary<string, int> { ["Gather Information"] = 1 }, 10, 0, "City", 8), "pscout");
        var pr = Arena.RunnerFor(w, p, ConstRandom.Win);
        var ar = Arena.RunnerFor(w, a, ConstRandom.Win);
        for (int i = 1; i <= 6; i++)
        {
            var day = new GameDate((i - 1) * 40);
            Assert.True(pr.Start(gather, new List<MissionAgent> { p.Characters.Last().Agent }, Arena.In(w, Arena.BDistrict), day).Started);
            Assert.True(ar.Start(gather, new List<MissionAgent> { a.Characters.Last().Agent }, Arena.In(w, Arena.BDistrict), day).Started);
            pr.Advance(day.AddDays(gather.DurationDays));
            ar.Advance(day.AddDays(gather.DurationDays));
            Assert.Equal(Math.Min(i, 5), w.IntelOf(Arena.BDistrict));
            Assert.Equal(Math.Min(i, 5), w.IntelOf("a", Arena.BDistrict));
        }
    }

    [Fact]
    public void LowerIntelStillWorks_FromFive()
    {
        var (w, _, _, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 5);
        Assert.Equal(3, w.LowerIntel(Arena.ADistrict, 2));
        Assert.Equal(3, View(w, "player", Arena.ADistrict).Level);
    }

    [Fact]
    public void Level0_KnowsNothingOfARivalDistrict_NoNotices_NoContents()
    {
        var (w, _, _, _) = Arena.World();
        var v = View(w, "player", Arena.ADistrict);
        Assert.Equal(0, v.Level);
        Assert.IsType<DistrictVisibility.Unknown>(v.Owner);
        Assert.False(v.NotificationsEnabled);
        Assert.Equal(NoticeDetail.None, v.Notices);
        Assert.Empty(v.Holdings);
        Assert.Empty(v.Characters);
        Assert.Empty(v.Missions);
    }

    [Fact]
    public void Level0_OwnTerritoryIsStillKnown_AsBefore()
    {
        var (w, _, _, _) = Arena.World();
        var k = Assert.IsType<DistrictVisibility.Known>(View(w, "player", Arena.PlayerDistrict).Owner);
        Assert.Equal("player", k.OwnerGuildId);
    }

    [Fact]
    public void Level1_ShowsOnlyTheControllingGuild_NoNoticesNoContents()
    {
        var (w, _, _, _) = Arena.World();
        w.RaiseIntel(Arena.ADistrict, 1, GameDate.Start);
        var v = View(w, "player", Arena.ADistrict);
        Assert.Equal(1, v.Level);
        var k = Assert.IsType<DistrictVisibility.Known>(v.Owner);
        Assert.Equal("a", k.OwnerGuildId);
        Assert.False(v.NotificationsEnabled);
        Assert.Equal(NoticeDetail.None, v.Notices);
        Assert.Empty(v.Holdings);
        Assert.Empty(v.Characters);
        Assert.Empty(v.Missions);
    }

    [Theory]
    [InlineData(2, NoticeDetail.DistrictOnly)]
    [InlineData(3, NoticeDetail.DistrictAndMission)]
    [InlineData(4, NoticeDetail.DistrictMissionAndGuild)]
    public void Levels2To4_EnableNoticesAndSayHowMuchTheyReveal_ButShowNoHoldingsCharactersOrMissions(int level, NoticeDetail detail)
    {
        var (w, _, a, _) = Arena.World();
        w.RaiseIntel(Arena.ADistrict, level, GameDate.Start);
        Assert.True(Arena.RunnerFor(w, a, Arena.Wins()).Start(Arena.Catalogue.Get("patrol"), Arena.Team(a, 1), Arena.In(w, Arena.ADistrict), GameDate.Start).Started);
        var v = View(w, "player", Arena.ADistrict);
        Assert.Equal(level, v.Level);
        Assert.True(v.NotificationsEnabled);
        Assert.Equal(detail, v.Notices);
        Assert.IsType<DistrictVisibility.Known>(v.Owner);   // includes level 1
        Assert.Empty(v.Holdings);
        Assert.Empty(v.Characters);
        Assert.Empty(v.Missions);
    }

    [Fact]
    public void Level5_ShowsRivalHoldingsCharactersAndRunningMissions_AndIncludesTheLowerLevels()
    {
        var (w, p, a, b) = Arena.World();
        w.AddHolding("a", new Holding("a_storehouse", Holding.StorehouseKind, "Storehouse", Arena.ADistrict));
        w.AddHolding("b", new Holding("b_safehouse", Holding.SafehouseKind, "Safehouse", Arena.ADistrict));
        // a1 goes out on a Patrol in its own district, b1 starts a Patrol in a's district.
        var patrol = Arena.Catalogue.Get("patrol");
        Assert.True(Arena.RunnerFor(w, a, Arena.Wins()).Start(patrol, Arena.Team(a, 1), Arena.In(w, Arena.ADistrict), GameDate.Start).Started);
        Assert.True(Arena.RunnerFor(w, b, Arena.Wins()).Start(patrol, Arena.Team(b, 1), Arena.In(w, Arena.ADistrict), GameDate.Start).Started);
        Assert.True(Arena.RunnerFor(w, p, Arena.Wins()).Start(patrol, Arena.Team(p, 1), Arena.In(w, Arena.ADistrict), GameDate.Start).Started);   // the player's own: not in the view
        w.RaiseIntel(Arena.ADistrict, 5, GameDate.Start);

        var v = View(w, "player", Arena.ADistrict);
        Assert.Equal(5, v.Level);
        Assert.True(v.SeesContents);
        Assert.Equal(NoticeDetail.DistrictMissionAndGuild, v.Notices);
        Assert.IsType<DistrictVisibility.Known>(v.Owner);
        Assert.Equal(new[] { ("a", "a_hq"), ("a", "a_storehouse"), ("b", "b_safehouse") }, v.Holdings.Select(h => (h.GuildId, h.Holding.Id)));
        Assert.Equal(new[] { "a1", "a2", "a3", "b1" }, v.Characters.Select(c => c.CharacterId));
        Assert.All(v.Characters, c => Assert.NotEqual("player", c.GuildId));
        var first = v.Characters[0];
        Assert.Equal(("a", a.Characters[0].Name, a.Characters[0].Role, a.Characters[0].PortraitId), (first.GuildId, first.Name, first.Role, first.PortraitId));
        Assert.Equal(new[] { ("a", "Patrol"), ("b", "Patrol") }, v.Missions.Select(m => (m.GuildId, m.MissionName)));
    }

    [Fact]
    public void ALevel5View_IsPerGuild_TheRivalSeesThePlayersHoldingsAndCharactersOnlyWhereItsOwnIntelIs5()
    {
        var (w, p, _, _) = Arena.World();
        w.SetIntel(Arena.PlayerDistrict, 5);                       // the PLAYER's intel only
        Assert.Empty(View(w, "a", Arena.PlayerDistrict).Characters);
        w.SetIntel("a", Arena.PlayerDistrict, 4);
        Assert.Empty(View(w, "a", Arena.PlayerDistrict).Holdings);
        w.SetIntel("a", Arena.PlayerDistrict, 5);
        var v = View(w, "a", Arena.PlayerDistrict);
        Assert.Equal(new[] { "player_hq" }, v.Holdings.Select(h => h.Holding.Id));
        Assert.Equal(new[] { "p1", "p2", "p3" }, v.Characters.Select(c => c.CharacterId));
        Assert.Equal(5, w.IntelOf(Arena.PlayerDistrict));          // the player's own level is untouched
    }

    [Fact]
    public void AnEliminatedGuild_IsNotInAnyView_AndTheViewNeverShowsTheViewersOwnThings()
    {
        var (w, _, a, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 5);
        Assert.Equal(3, View(w, "player", Arena.ADistrict).Characters.Count);
        w.Eliminate(a, EliminationCause.NoCharacters);
        var v = View(w, "player", Arena.ADistrict);
        Assert.Empty(v.Characters);
        Assert.Empty(v.Holdings);
        w.SetIntel(Arena.PlayerDistrict, 5);
        Assert.Empty(View(w, "player", Arena.PlayerDistrict).Holdings);   // the player's own HQ is not a rival holding
    }

    [Fact]
    public void ACharacterWhoMovedAway_IsNoLongerInTheDistrictsView_ButInTheNewOne()
    {
        var (w, _, a, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 5);
        w.SetIntel("market", 5);
        Assert.Contains("a1", View(w, "player", Arena.ADistrict).Characters.Select(c => c.CharacterId));
        Assert.True(Arena.RunnerFor(w, a, Arena.Wins()).Start(Arena.Catalogue.Get("patrol"), Arena.Team(a, 1), Arena.In(w, "market"), GameDate.Start).Started);
        Assert.DoesNotContain("a1", View(w, "player", Arena.ADistrict).Characters.Select(c => c.CharacterId));
        Assert.Equal(new[] { "a1" }, View(w, "player", "market").Characters.Select(c => c.CharacterId));
        Assert.Equal(new[] { "Patrol" }, View(w, "player", "market").Missions.Select(m => m.MissionName));
    }

    [Fact]
    public void ARivalsSnapshotFollowsTheSameRules_AsThePlayers()
    {
        var (w, _, _, _) = Arena.World();
        // Direct set: no snapshot, still unknown (as for the player).
        w.SetIntel("a", Arena.BDistrict, 1);
        Assert.IsType<DistrictVisibility.Unknown>(View(w, "a", Arena.BDistrict).Owner);
        w.RaiseIntel("a", Arena.BDistrict, 1, new GameDate(3));
        var snap = w.SnapshotOf("a", Arena.BDistrict)!;
        Assert.Equal("b", snap.OwnerGuildId);
        Assert.Null(w.SnapshotOf(Arena.BDistrict));          // the player took none
        var k = Assert.IsType<DistrictVisibility.Known>(View(w, "a", Arena.BDistrict).Owner);
        Assert.Equal("b", k.OwnerGuildId);
        w.SetControl("b", Arena.BDistrict, 0);               // the world changes; the rival's knowledge does not until it refreshes
        w.SetControl("player", Arena.BDistrict, 70);
        Assert.Equal("b", Assert.IsType<DistrictVisibility.Known>(View(w, "a", Arena.BDistrict).Owner).OwnerGuildId);
        w.RefreshSnapshots(new GameDate(10));
        var fresh = Assert.IsType<DistrictVisibility.Known>(View(w, "a", Arena.BDistrict).Owner);
        Assert.Equal("player", fresh.OwnerGuildId);
        Assert.Equal(0, fresh.AgeDays);
        // The rival's own district is always known to it.
        Assert.Equal("a", Assert.IsType<DistrictVisibility.Known>(View(w, "a", Arena.ADistrict).Owner).OwnerGuildId);
    }

    [Fact]
    public void ThePlayersVisibleDistrictInfo_IsTheViewsOwner_UnchangedByTheGeneralisation()
    {
        var (w, _, _, _) = Arena.World();
        w.RaiseIntel(Arena.BDistrict, 1, GameDate.Start);
        var district = w.Map.Find(Arena.BDistrict)!;
        Assert.Equal(WorldState.VisibleDistrictInfo(w, district), View(w, "player", Arena.BDistrict).Owner);
        Assert.Equal(WorldState.VisibleDistrictInfo(w, w.Player.Id, district), WorldState.VisibleDistrictInfo(w, district));
    }

    [Fact]
    public void TheViewIsPure_AskingChangesNothing()
    {
        var (w, _, _, _) = Arena.World();
        w.SetIntel(Arena.ADistrict, 5);
        int events = w.Events.Count;
        _ = View(w, "player", Arena.ADistrict);
        _ = View(w, "player", Arena.ADistrict);
        Assert.Equal(events, w.Events.Count);
        Assert.Equal(5, w.IntelOf(Arena.ADistrict));
        Assert.Throws<ArgumentException>(() => w.IntelViewOf("nobody", Arena.ADistrict));
        Assert.Throws<ArgumentException>(() => w.IntelViewOf("player", "nowhere"));
    }
}

/// <summary>Where characters are (owner 2026-12-30: "Characters have to be in a district. They start in your HQ district. They move to a district when sent on a mission there and stay until the next mission.").</summary>
public class CharacterLocationTests
{
    static readonly HireCandidate Candidate =
        new("Hire", "Thief", new AbilityScores(10, 10, 10, 10, 10, 10), new Dictionary<string, int> { ["Stealth"] = 1 }, 10, 0, "City", 9);

    [Fact]
    public void ANewGame_PutsEveryCharacterOfEveryGuild_InThatGuildsHeadquartersDistrict()
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            var w = WorldFixtures.NewWorld(seed);
            foreach (var g in w.Guilds)
            {
                Assert.NotEmpty(g.Characters);
                Assert.All(g.Characters, c => Assert.Equal(g.Headquarters!.DistrictId, c.LocationDistrictId));
                Assert.Equal(g.Headquarters!.DistrictId, g.State!.HomeDistrictId);
            }
        }
    }

    [Fact]
    public void Hires_JoinInTheHeadquartersDistrict_EvenAfterTheGuildMovedAbout()
    {
        var (w, p, _, _) = Arena.World();
        var runner = Arena.RunnerFor(w, p, Arena.Wins());
        Assert.True(runner.Start(Arena.Catalogue.Get("patrol"), Arena.Team(p, 2), Arena.In(w, "market"), GameDate.Start).Started);
        var hired = p.State!.TryHire(Candidate, "newbie").Member!;
        Assert.Equal(Arena.PlayerDistrict, hired.LocationDistrictId);
        Assert.Equal("market", p.Characters[0].LocationDistrictId);
    }

    [Fact]
    public void ARivalsRecruitsStartInItsHeadquartersDistrictToo()
    {
        var (w, _, a, _) = Arena.World();
        Assert.Equal(Arena.ADistrict, a.State!.TryHire(Candidate, "arecruit").Member!.LocationDistrictId);
        Assert.All(a.Characters, c => Assert.Equal(Arena.ADistrict, c.LocationDistrictId));
    }

    [Fact]
    public void StartingAMission_MovesEveryParticipantAtOnce_AndOnlyThem()
    {
        var (w, p, _, _) = Arena.World();
        var runner = Arena.RunnerFor(w, p, Arena.Wins());
        var team = Arena.Team(p, 2);
        Assert.True(runner.Start(Arena.Catalogue.Get("patrol"), team, Arena.In(w, "market"), GameDate.Start).Started);
        Assert.Equal(new[] { "market", "market", Arena.PlayerDistrict }, p.Characters.Select(c => c.LocationDistrictId));
    }

    [Fact]
    public void ARefusedStart_MovesNobody()
    {
        var (w, p, _, _) = Arena.World();
        var runner = Arena.RunnerFor(w, p, Arena.Wins());
        var r = runner.Start(Arena.CallInHit, Arena.Team(p, 1), Arena.In(w, Arena.ADistrict), GameDate.Start, new MissionTarget("a", null, "a1"));
        Assert.False(r.Started);
        Assert.All(p.Characters, c => Assert.Equal(Arena.PlayerDistrict, c.LocationDistrictId));
    }

    [Fact]
    public void ACharacterOnAMissionInDistrictA_IsInDistrictA_ForAsLongAsItRuns()
    {
        var (w, p, _, _) = Arena.World();
        var runner = Arena.RunnerFor(w, p, Arena.Wins());
        var patrol = Arena.Catalogue.Get("patrol");
        Assert.True(runner.Start(patrol, Arena.Team(p, 1), Arena.In(w, "market"), GameDate.Start).Started);
        var onIt = p.Characters[0];
        for (int day = 0; day < patrol.DurationDays; day++)
        {
            Assert.Equal(StatusKind.Busy, onIt.Status.Kind);
            Assert.Equal("market", onIt.LocationDistrictId);
            runner.Advance(GameDate.Start.AddDays(day));
        }
        Assert.Single(runner.Active);
    }

    [Fact]
    public void TheLocationPersistsAfterTheMission_UntilTheNextOne_ThenMovesAgain()
    {
        var (w, p, _, _) = Arena.World();
        var runner = Arena.RunnerFor(w, p, Arena.Wins());
        var patrol = Arena.Catalogue.Get("patrol");
        Arena.Finish(runner, patrol, Arena.Team(p, 1), Arena.In(w, "market"), null);
        Assert.Equal("market", p.Characters[0].LocationDistrictId);
        Assert.True(p.Characters[0].Status.IsAvailable);
        Assert.True(runner.Start(patrol, Arena.Team(p, 1), Arena.In(w, "docks"), GameDate.Start.AddDays(40)).Started);
        Assert.Equal("docks", p.Characters[0].LocationDistrictId);
    }

    [Fact]
    public void WoundedAndImprisonedCharacters_KeepTheirLocation()
    {
        foreach (var (score, kind) in new[] { (30, StatusKind.Wounded), (10, StatusKind.Imprisoned) })
        {
            var (w, p, _, _) = Arena.World();
            var burglary = Arena.Catalogue.Get("burglary");   // bands: killed 0-3, captured to 20, wounded to 35
            var res = Arena.Finish(Arena.RunnerFor(w, p, Arena.Loses(score, 0)), Arena.Catalogue.Get("patrol") with { FailureBands = burglary.FailureBands },
                Arena.Team(p, 1), Arena.In(w, "market"), null);
            Assert.Equal(kind, p.Characters[0].Status.Kind);
            Assert.Equal("market", p.Characters[0].LocationDistrictId);
        }
    }

    [Fact]
    public void AKilledCharacter_LeavesTheirDistrict_AndSoDoTheDisbandedOfAnEliminatedGuild()
    {
        var (w, p, a, _) = Arena.World();
        var killed = p.Characters[0];
        var runner = Arena.RunnerFor(w, p, Arena.Loses(0, 0));
        var alwaysKills = ResolutionFixtures.AlwaysKills(Arena.Catalogue.Get("patrol"));
        Arena.Finish(runner, alwaysKills, Arena.Team(p, 1), Arena.In(w, "market"), null);
        Assert.DoesNotContain(killed, p.Characters);
        Assert.Null(killed.LocationDistrictId);

        var members = a.Characters.ToList();
        w.Eliminate(a, EliminationCause.NoHoldings);
        Assert.Empty(a.Characters);
        Assert.All(members, m => Assert.Null(m.LocationDistrictId));
    }

    [Fact]
    public void ARivalGuildsCharactersMoveAndStayLikeThePlayers()
    {
        var (w, _, a, _) = Arena.World();
        var runner = Arena.RunnerFor(w, a, Arena.Wins());
        Arena.Finish(runner, Arena.Catalogue.Get("patrol"), Arena.Team(a, 2), Arena.In(w, "docks"), null);
        Assert.Equal(new[] { "docks", "docks", Arena.ADistrict }, a.Characters.Select(c => c.LocationDistrictId));
    }

    [Fact]
    public void ThePlannersRivals_AreAlwaysSomewhere_AndInTheDistrictOfTheirMission()
    {
        var w = WorldFixtures.NewWorld(5);
        var planner = new RivalPlanner(w, MissionCatalogue.Default, DistrictIncomeTable.Default, new Random(5));
        for (int day = 0; day < 60; day++)
        {
            planner.OnDayAdvanced(new GameDate(day));
            foreach (var rival in w.Rivals.Where(r => r.IsStanding))
            {
                Assert.All(rival.Characters, c => Assert.NotNull(c.LocationDistrictId));
                foreach (var m in planner.RunnerOf(rival.Id)!.Active)
                    Assert.All(m.Team, t => Assert.Equal(m.District.Id, t.LocationDistrictId));
            }
        }
        Assert.Equal(0, planner.RefusedTotal);
    }
}

/// <summary>The planner hooks: its rivals' own IntelView and notice feed (the planner card builds on them).</summary>
public class PlannerHookTests
{
    [Fact]
    public void ThePlannerExposesTheActingGuildsIntelView_AtItsOwnLevel()
    {
        var (w, _, _, _) = Arena.World();
        var planner = new RivalPlanner(w, Arena.Catalogue, DistrictIncomeTable.Default, new Random(1));
        w.SetIntel("a", Arena.PlayerDistrict, 3);
        Assert.Empty(planner.IntelFor("a", Arena.PlayerDistrict).Characters);
        w.SetIntel("a", Arena.PlayerDistrict, 5);
        var v = planner.IntelFor("a", Arena.PlayerDistrict);
        Assert.Equal(new[] { "p1", "p2", "p3" }, v.Characters.Select(c => c.CharacterId));
        Assert.Equal(new[] { "player_hq" }, v.Holdings.Select(h => h.Holding.Id));
    }

    [Fact]
    public void ARivalsNoticeFeed_IsExposedToThePlanner_AndStaysInformation()
    {
        var (w, p, a, _) = Arena.World();
        var planner = new RivalPlanner(w, Arena.Catalogue, DistrictIncomeTable.Default, new Random(1));
        w.SetIntel("b", "market", 3);
        Arena.Finish(Arena.RunnerFor(w, p, Arena.Wins()), Arena.Catalogue.Get("patrol"), Arena.Team(p, 1), Arena.In(w, "market"), null);
        var feed = Assert.Single(planner.NoticesFor("b"));
        Assert.Equal("A rival ran Patrol in " + w.Map.Find("market")!.Name + ".", feed.Text);
        Assert.Empty(planner.NoticesFor("a"));
        Assert.Empty(w.Events.Entries);   // the player's own mission is not in the player's log
    }

    [Fact]
    public void ThePlannerStillRunsAWholeYear_WithTheNewTargetRules_RefusingNothing()
    {
        var w = WorldFixtures.NewWorld(9);
        var planner = new RivalPlanner(w, MissionCatalogue.Default, DistrictIncomeTable.Default, new Random(9));
        for (int day = 0; day < 365; day++) planner.OnDayAdvanced(new GameDate(day));
        Assert.Equal(0, planner.RefusedTotal);
        Assert.True(w.Rivals.Sum(r => planner.StartedBy(r.Id)) > 0);
    }
}
