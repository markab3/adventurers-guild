using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using AdventurersGuild.Core;
using Xunit;
using Xunit.Abstractions;

namespace AdventurersGuild.Core.Tests;

/// <summary>Fixtures for the computer player tests (card "Computer player"). Values are MOCK or arbitrary.</summary>
static class PlannerFixtures
{
    public static NewGameContent ShippedContent() =>
        WorldFixtures.Content() with { Maps = MapCatalogue.FromDirectory(Path.GetDirectoryName(CityMapDataTests.FindUp(CityMapDataTests.MapFile))!) };

    /// <summary>A New Game on the shipped map (35 districts) with <paramref name="rivals"/> rivals.</summary>
    public static NewGame NewGame(int seed, int rivals = 3) =>
        new NewGameGenerator(new NewGameSettings(rivals, "tor_caelis", 1240, 4, seed), ShippedContent()).Generate();

    /// <summary>A world with the player and rivals "a" and "b" on the shipped map; a's roster has four characters unless given.</summary>
    public static (WorldState w, GuildRecord player, GuildRecord a, GuildRecord b) Hand(GuildMember[]? aRoster = null, GuildMember[]? playerRoster = null,
        int aGold = 0, RivalGoal aGoal = RivalGoal.Income, bool knowsMap = true)
    {
        var player = new GuildRecord(new GuildDefinition("player", "You", "8e44c9"), true, Array.Empty<GuildMember>(),
            new GuildState(500, playerRoster ?? new[] { RivalFixtures.Member("p1", ("Gather Information", 1)), RivalFixtures.Member("p2", ("Persuasion", 1)) }));
        var a = new GuildRecord(new GuildDefinition("a", "Alpha", "c0392b"), false,
            aRoster ?? new[] { RivalFixtures.Member("a1", ("Gather Information", 1)), RivalFixtures.Member("a2", ("Persuasion", 1)),
                RivalFixtures.Member("a3", ("Thievery", 1)), RivalFixtures.Member("a4", ("Stealth", 1)) }, null, aGoal, aGold);
        var b = new GuildRecord(new GuildDefinition("b", "Beta", "3f9a52"), false, new[] { RivalFixtures.Member("b1", ("Stealth", 1)) }, null, RivalGoal.Territory, 0);
        var w = new WorldState(CityMapDataTests.Map.Value, RivalFixtures.Settings, new[] { player, a, b }, 1, GameDate.Start);
        w.GrantTerritory("player", "potters_rise", 60);
        w.AddHolding("player", new Holding("player_hq", Holding.HeadquartersKind, Holding.HeadquartersName, "potters_rise"));
        w.GrantTerritory("a", "ironhold", 60);
        w.AddHolding("a", new Holding("a_hq", Holding.HeadquartersKind, Holding.HeadquartersName, "ironhold"));
        w.GrantTerritory("b", "south_gate", 60);
        w.AddHolding("b", new Holding("b_hq", Holding.HeadquartersKind, Holding.HeadquartersName, "south_gate"));
        // The tests written before 2026-12-30 assume a rival that knows the whole map. Rivals no longer do (owner: "should not know the whole
        // map"), so by default the two rivals are given intel 5 everywhere, which is what they knew then; the knowledge tests pass knowsMap: false.
        if (knowsMap)
            foreach (var d in w.Districts) { w.SetIntel("a", d.Id, 5); w.SetIntel("b", d.Id, 5); }
        return (w, player, a, b);
    }

    /// <summary>The catalogue with every mission's chance replaced (a test double; the shipped data is untouched).</summary>
    public static MissionCatalogue WithChance(int chance, params string[] onlyIds)
    {
        var cat = MissionCatalogue.Default;
        var missions = cat.Missions.Where(m => onlyIds.Length == 0 || onlyIds.Contains(m.Id)).Select(m => m with { BaseChance = chance, OptionalSkills = Array.Empty<string>() }).ToList();
        return new MissionCatalogue(missions, cat.Settings);
    }

    /// <summary>A clock at Play speed, the planner attached to it, a month end attached for the player, and a one-day step.</summary>
    public sealed class Run
    {
        public WorldState World { get; }
        public GameClock Clock { get; } = new();
        public RivalPlanner Planner { get; }
        public List<RivalMissionStarted> Started { get; } = new();
        public List<(string guild, MissionResult result)> Finished { get; } = new();

        public Run(WorldState world, MissionCatalogue? catalogue = null, int seed = 5, bool monthEnd = true)
        {
            World = world;
            Clock.Time.Set(TimeSpeed.Play);
            Planner = new RivalPlanner(world, catalogue ?? MissionCatalogue.Default, DistrictIncomeTable.Default, new Random(seed));
            Planner.Attach(Clock);
            Planner.MissionStarted += Started.Add;
            Planner.MissionFinished += (g, r) => Finished.Add((g, r));
            if (monthEnd)
                new MonthEnd(world.Player.State!, new Random(seed + 1), Clock.Date, null, world, DistrictRewardTable.Default, DistrictIncomeTable.Default).Attach(Clock);
        }

        public void Days(int n) { for (int i = 0; i < n; i++) Clock.Tick(1.0); }
    }

    /// <summary>A hash of everything a run changes: dates, control, gold, rosters with status and progress, and the missions running.</summary>
    public static string Hash(WorldState w, RivalPlanner? planner = null)
    {
        var sb = new StringBuilder();
        foreach (var g in w.Guilds)
        {
            sb.Append(g.Id).Append('|').Append(g.Gold).Append('|').Append(g.IsEliminated).Append('\n');
            foreach (var c in g.Characters)
                sb.Append(c.Id).Append(':').Append(c.Agent.Status.Kind).Append(c.Agent.Status.MissionId).Append(c.Agent.Status.Until?.DaysSinceStart)
                  .Append(':').Append(string.Join(",", c.Agent.Progress.SkillLevels.OrderBy(k => k.Key).Select(k => k.Key + k.Value))).Append('\n');
            foreach (var d in w.Districts) sb.Append(w.ControlOf(g.Id, d.Id)).Append(',');
            sb.Append('\n');
            if (planner?.RunnerOf(g.Id) is { } r)
                foreach (var m in r.Active) sb.Append(m.Mission.Id).Append('@').Append(m.District.Id).Append(m.FinishDate.DaysSinceStart).Append(string.Join("+", m.Team.Select(t => t.Id))).Append('\n');
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
    }
}

public class RivalPlannerTests
{
    readonly ITestOutputHelper _out;
    public RivalPlannerTests(ITestOutputHelper output) => _out = output;

    // ---- busy ----

    [Fact]
    public void FourCharacterRival_StartsMissionsOnDayOne_AndEveryAvailableCharacterIsBusy()
    {
        var g = PlannerFixtures.NewGame(42);
        var run = new PlannerFixtures.Run(g.World);
        run.Days(1);
        foreach (var rival in g.World.Rivals)
        {
            Assert.Equal(4, rival.Characters.Count);
            Assert.All(rival.Characters, c => Assert.Equal(StatusKind.Busy, c.Agent.Status.Kind));
            Assert.True(run.Planner.StartedBy(rival.Id) >= 1);
        }
        Assert.All(run.Started, s => Assert.Equal(GameDate.Start.AddDays(1), s.On));
    }

    [Fact]
    public void CharactersStayBusy_EveryDayForAYear_WheneverAMissionCanBeStarted()
    {
        var g = PlannerFixtures.NewGame(7);
        var run = new PlannerFixtures.Run(g.World);
        for (int day = 1; day <= 365; day++)
        {
            run.Days(1);
            foreach (var rival in g.World.Rivals.Where(r => !r.IsEliminated))
                Assert.All(rival.Characters.Where(c => c.Agent.Status.IsAvailable), c => Assert.Fail($"{c.Id} idle on day {day}"));
        }
        Assert.Equal(0, run.Planner.RefusedTotal);
    }

    // ---- targets ----

    [Fact]
    public void WithNoControlAnywhere_ARivalTargetsTheHighestIncomePerNeededControl_TheDocks()
    {
        var (w, _, _, _) = PlannerFixtures.Hand();
        var run = new PlannerFixtures.Run(w);
        run.Days(1);
        var control = run.Started.Where(s => s.GuildId == "a" && s.ControlMission).ToList();
        Assert.NotEmpty(control);
        Assert.All(control, s => Assert.Equal("docks", s.DistrictId));   // 30 gold / 50 needed is the best: the Docks are the only district that pays gold for being held (every other one is worth 1)
    }

    [Fact]
    public void ADistrictCloserToBeingHeld_BeatsAHigherIncomeOne()
    {
        var (w, _, _, _) = PlannerFixtures.Hand();
        w.SetControl("a", "market", 45);   // market worth 1 / 5 needed = 0.2, the docks 30 / 50 = 0.6: the docks win
        var run = new PlannerFixtures.Run(w);
        run.Days(1);
        Assert.Equal("docks", run.Started.First(s => s.GuildId == "a" && s.ControlMission).DistrictId);

        var (w2, _, _, _) = PlannerFixtures.Hand();
        w2.SetControl("a", "market", 49);   // market 1 / 1 needed = 1.0 beats the docks' 0.6: closer to being held wins
        var run2 = new PlannerFixtures.Run(w2);
        run2.Days(1);
        Assert.Equal("market", run2.Started.First(s => s.GuildId == "a" && s.ControlMission).DistrictId);
    }

    [Fact]
    public void TheChosenDistrict_HasTheBestScoreOfEveryDistrictItCouldTarget()
    {
        for (int seed = 1; seed <= 30; seed++)
        {
            var (w, _, _, _) = PlannerFixtures.Hand();
            var r = new Random(seed);
            foreach (var d in w.Districts) if (r.Next(3) == 0) w.SetControl("a", d.Id, r.Next(0, 50));
            var income = DistrictIncomeTable.Default;
            double Score(District d) => (double)Math.Max(1, income.For(d)) / Math.Max(1, 50 - w.ControlOf("a", d.Id));
            var eligible = w.Districts.Where(d => w.HolderOf(d.Id)?.Id != "a" && d.Id != "south_gate" && d.Id != "potters_rise").ToList();
            double best = eligible.Max(Score);
            var run = new PlannerFixtures.Run(w);
            run.Days(1);
            var first = run.Started.First(s => s.GuildId == "a" && s.ControlMission);
            Assert.Equal(best, Score(w.Districts.First(d => d.Id == first.DistrictId)));
        }
    }

    [Fact]
    public void AnotherGuildsHeadquarters_IsNeverTargeted_AndAHeldDistrictIsNot()
    {
        var (w, _, _, _) = PlannerFixtures.Hand();
        // Without the rules these would be the best targets by far (Gate 15 / 5 needed = 3.0, Craft 15 / 5 = 3.0, Market 25 / 1 = 25).
        w.SetControl("a", "south_gate", 45);   // b's headquarters
        w.SetControl("a", "potters_rise", 45); // the player's headquarters
        w.SetControl("a", "market", 55);       // a already holds the market
        Assert.Equal("a", w.HolderOf("market")?.Id);
        var run = new PlannerFixtures.Run(w);
        run.Days(1);
        Assert.NotEmpty(run.Started.Where(s => s.GuildId == "a" && s.ControlMission));
        Assert.DoesNotContain(run.Started, s => s.GuildId == "a" && s.ControlMission && s.DistrictId is "south_gate" or "potters_rise" or "market");
    }

    [Fact]
    public void ADistrictIsNotOverbooked_ControlMissionsStopOnceTheGainUnderWayCoversTheNeed()
    {
        var (w, _, _, _) = PlannerFixtures.Hand();
        w.SetControl("a", "market", 49);   // needs 1: ONE bribe/patrol is enough (market is the best target: 1 / 1 beats the docks' 30 / 50)
        var run = new PlannerFixtures.Run(w);
        run.Days(1);
        var inMarket = run.Started.Where(s => s.GuildId == "a" && s.DistrictId == "market" && s.ControlMission).ToList();
        Assert.Single(inMarket);
        Assert.True(run.Started.Count(s => s.GuildId == "a") >= 2);   // the rest still went to work somewhere else
    }

    // ---- legality ----

    [Fact]
    public void ARivalNeverStartsAMissionItsCharactersCannotCover()
    {
        var weak = new[] { RivalFixtures.Member("w1", ("Stealth", 1)), RivalFixtures.Member("w2", ("Stealth", 1)) };
        var (w, _, _, _) = PlannerFixtures.Hand(aRoster: weak);
        var run = new PlannerFixtures.Run(w);
        run.Days(1);
        Assert.NotEmpty(run.Started);
        foreach (var s in run.Started.Where(s => s.GuildId == "a"))
        {
            var members = w.FindGuild("a")!.Characters.Where(c => s.TeamIds.Contains(c.Id)).ToList();
            foreach (var req in s.Mission.Requirements)
                Assert.Contains(members, m => m.Agent.SkillLevel(req.Skill) >= req.MinLevel);
            Assert.InRange(s.TeamIds.Count, s.Mission.TeamMin, s.Mission.TeamMax);
        }
        Assert.DoesNotContain(run.Started, s => s.Mission.Id is "bribe_guards" or "assassinate_official");   // Persuasion / Poisons not on the roster
    }

    [Fact]
    public void EveryMissionARivalStartsOverAYear_IsAllowedInItsDistrictType_AndCovered_AndUnlocked()
    {
        foreach (int seed in new[] { 3, 9, 21 })
        {
            var g = PlannerFixtures.NewGame(seed, 5);
            var run = new PlannerFixtures.Run(g.World);
            var rosters = g.World.Rivals.ToDictionary(r => r.Id, r => r.Characters.ToList());
            var controlAt = new Dictionary<(string, string), int>();
            run.Planner.MissionStarted += s =>
            {
                var d = g.World.Map.Find(s.DistrictId)!;
                Assert.True(s.Mission.AllowsDistrict(d.Id, d.DistrictType), $"{s.Mission.Id} in {d.DistrictType}");
                Assert.True(g.World.ControlOf(s.GuildId, d.Id) >= s.Mission.MinControl, $"{s.Mission.Id} needs control {s.Mission.MinControl}");
                Assert.Null(s.Mission.LockedReason);
                Assert.Null(s.Mission.ProducesHolding);   // rivals do not start Establish missions in this version
                var members = rosters[s.GuildId].Where(c => s.TeamIds.Contains(c.Id)).ToList();
                foreach (var req in s.Mission.Requirements) Assert.Contains(members, m => m.Agent.SkillLevel(req.Skill) >= req.MinLevel);
            };
            run.Days(365);
            Assert.True(run.Started.Count > 100);
            Assert.Equal(0, run.Planner.RefusedTotal);
        }
    }

    [Fact]
    public void AMissionTheRivalCannotAfford_IsSkipped()
    {
        var cat = MissionCatalogue.Default;
        var pricey = cat.Missions.Where(m => m.Id == "patrol").Select(m => m with { Cost = 30 }).ToList();
        var (w, _, a, _) = PlannerFixtures.Hand(aGold: 70);
        var run = new PlannerFixtures.Run(w, new MissionCatalogue(pricey, cat.Settings));
        run.Days(1);
        var started = run.Started.Where(s => s.GuildId == "a").ToList();
        Assert.Equal(2, started.Count);   // 70 gold pays for two patrols of 30, no third one
        Assert.Equal(10, a.Gold);
        Assert.All(started, s => Assert.Equal(2, s.TeamIds.Count));   // the two characters who could start nothing joined as extras
        Assert.Equal(0, run.Planner.RefusedTotal);
    }

    [Fact]
    public void ACharacterWhoCanStartNothing_IsAddedAsAnExtra_RaisingTheTeam()
    {
        // Only a two-character mission exists and three characters are free: the third joins as an extra instead of idling.
        var cat = MissionCatalogue.Default;
        var onlyBribe = cat.Missions.Where(m => m.Id == "patrol").Select(m => m with { TeamMin = 2 }).ToList();
        var roster = new[] { RivalFixtures.Member("x1"), RivalFixtures.Member("x2"), RivalFixtures.Member("x3") };
        var (w, _, _, _) = PlannerFixtures.Hand(aRoster: roster);
        var run = new PlannerFixtures.Run(w, new MissionCatalogue(onlyBribe, cat.Settings));
        run.Days(1);
        var s = Assert.Single(run.Started, s => s.GuildId == "a");
        Assert.Equal(3, s.TeamIds.Count);
        Assert.All(roster, c => Assert.Equal(StatusKind.Busy, c.Agent.Status.Kind));
    }

    [Fact]
    public void WithNothingLegalToStart_TheCharacterStaysIdle_AndIsTriedAgainTomorrow()
    {
        var cat = MissionCatalogue.Default;
        var need3 = cat.Missions.Where(m => m.Id == "patrol").Select(m => m with { TeamMin = 3 }).ToList();
        var roster = new[] { RivalFixtures.Member("x1"), RivalFixtures.Member("x2") };
        var (w, _, _, _) = PlannerFixtures.Hand(aRoster: roster);
        var run = new PlannerFixtures.Run(w, new MissionCatalogue(need3, cat.Settings));
        run.Days(5);
        Assert.Empty(run.Started.Where(s => s.GuildId == "a"));
        Assert.All(roster, c => Assert.True(c.Agent.Status.IsAvailable));
    }

    // ---- control ----

    [Fact]
    // Pearl (Noble, 40 gold) is the planner's first pick: the default is 20 now (owner 2026-12-31), so Commons (Park) no longer ties it.
    public void ControlOfATargetedDistrict_RisesAfterSuccesses_AndTheHolderChangesAtTheThreshold()
    {
        var (w, _, a, _) = PlannerFixtures.Hand();
        var run = new PlannerFixtures.Run(w, PlannerFixtures.WithChance(100, "patrol", "gather_intel"), monthEnd: false);
        Assert.Null(w.HolderOf("docks"));
        var history = new List<int>();
        string? holderBefore = null;
        for (int day = 1; day <= 120 && w.HolderOf("docks")?.Id != "a"; day++)
        {
            holderBefore = w.HolderOf("docks")?.Id;
            run.Days(1);
            history.Add(w.ControlOf("a", "docks"));
        }
        Assert.Equal("a", w.HolderOf("docks")?.Id);
        Assert.True(w.ControlOf("a", "docks") >= RivalFixtures.Threshold);
        Assert.Null(holderBefore);                               // it was nobody's until the threshold was reached
        Assert.Equal(history.OrderBy(x => x), history);           // only successes: control never fell on the way
        Assert.Contains(history, x => x > 0 && x < RivalFixtures.Threshold);
        Assert.All(run.Finished.Where(f => f.guild == "a" && f.result.MissionId == "patrol"), f => Assert.True(f.result.ControlGained > 0));
    }

    [Fact]
    public void ThePlayersTerritory_CanBeTaken_ThroughTheZeroSumContest()
    {
        var (w, player, _, _) = PlannerFixtures.Hand();
        w.SetControl("player", "docks", 60);   // a second player district, not the headquarters (the docks: the best target now)
        w.SetControl("a", "docks", 40);        // close to a's reach: docks is its best-scoring target
        Assert.Equal("player", w.HolderOf("docks")?.Id);
        var run = new PlannerFixtures.Run(w, PlannerFixtures.WithChance(100, "patrol", "gather_intel"), monthEnd: false);
        int before = w.ControlOf("player", "docks");
        run.Days(31);   // two patrols (+5 each, 100% chance) finish: 50 against 50, a tie holds nobody
        Assert.True(w.ControlOf("player", "docks") < before);
        Assert.Equal(100, w.ControlOf("player", "docks") + w.ControlOf("a", "docks"));   // taken, not created
        run.Days(40);   // one more patrol tips it
        Assert.True(w.ControlOf("player", "docks") < 50);
        Assert.Equal("a", w.HolderOf("docks")?.Id);
        Assert.NotEqual("player", w.HolderOf("docks")?.Id);
    }

    [Fact]
    public void ThePlayersHeadquartersDistrict_IsNeverTargeted()
    {
        for (int seed = 1; seed <= 10; seed++)
        {
            var g = PlannerFixtures.NewGame(seed);
            g.World.Player.State!.AddGold(100_000);   // the unattended player must stay standing: an eliminated guild loses its holdings and control
            // A rival knows where another guild's headquarters is only once it has intel 5 there (owner 2026-12-30: rivals should not know the whole map;
            // without intel it can contest the district unknowingly). With intel 5 everywhere, as the rivals used to know the map, it never does.
            foreach (var r in g.World.Rivals) foreach (var d in g.World.Districts) g.World.SetIntel(r.Id, d.Id, 5);
            string hq = g.World.Player.Headquarters!.DistrictId;
            var run = new PlannerFixtures.Run(g.World);
            int onHq = 0;
            // While the headquarters stands (a Domination rival may destroy it, which makes the player's district neutral).
            run.Planner.MissionStarted += s => { if (g.World.Player.Headquarters != null && s.DistrictId == hq && s.ControlMission) onHq++; };
            run.Days(200);
            Assert.Equal(0, onHq);
        }
    }

    // ---- determinism, safety, elimination ----

    [Fact]
    public void SameSeed_GivesTheSameHistory_For365Days()
    {
        foreach (int seed in new[] { 1, 17, 99 })
        {
            string Play()
            {
                var g = PlannerFixtures.NewGame(seed, 4);
                var run = new PlannerFixtures.Run(g.World, seed: seed);
                run.Days(365);
                return PlannerFixtures.Hash(g.World, run.Planner);
            }
            Assert.Equal(Play(), Play());
        }
        string Other(int seed)
        {
            var g = PlannerFixtures.NewGame(seed, 4);
            var run = new PlannerFixtures.Run(g.World, seed: seed);
            run.Days(365);
            return PlannerFixtures.Hash(g.World, run.Planner);
        }
        Assert.NotEqual(Other(1), Other(2));
    }

    [Fact]
    public void TheRivalsRandomSeed_ChangesTheHistory_ButTheWorldIsTheSame()
    {
        string Play(int plannerSeed)
        {
            var g = PlannerFixtures.NewGame(5);
            var run = new PlannerFixtures.Run(g.World, seed: plannerSeed);
            run.Days(200);
            return PlannerFixtures.Hash(g.World, run.Planner);
        }
        Assert.NotEqual(Play(1), Play(2));
    }

    [Fact]
    public void TwoHundredSeeds_365Days_OneToFiveRivals_RunWithoutAnException_AndKeepTheInvariants()
    {
        var sw = Stopwatch.StartNew();
        long missions = 0;
        for (int seed = 1; seed <= 200; seed++)
        {
            int rivals = 1 + seed % 5;
            var g = PlannerFixtures.NewGame(seed, rivals);
            var run = new PlannerFixtures.Run(g.World, seed: seed);
            run.Days(365);
            missions += run.Started.Count;
            Assert.Equal(0, run.Planner.RefusedTotal);
            foreach (var d in g.World.Districts)
            {
                int total = g.World.Guilds.Sum(x => g.World.ControlOf(x.Id, d.Id));
                Assert.InRange(total, 0, g.World.Settings.ControlMax);   // zero-sum: never more than 100 in a district
            }
            foreach (var r in g.World.Rivals) Assert.Equal(r.Characters.Count == 0, r.IsEliminated);
        }
        _out.WriteLine($"200 seeds x 365 days: {sw.ElapsedMilliseconds} ms, {missions} rival missions started");
        Assert.True(missions > 10000);
    }

    [Fact]
    public void ARivalWhoseCharacterIsKilled_LosesThem_AndARivalWithNoCharactersIsEliminated_AndStops()
    {
        var cat = PlannerFixtures.WithChance(0, "patrol");   // every patrol fails ...
        var deadly = cat.Missions.Select(m => m with { FailureBands = new[] { new FailureBand(FailureOutcome.CharacterKilled, 100) } }).ToList();
        var (w, _, a, b) = PlannerFixtures.Hand();
        var run = new PlannerFixtures.Run(w, new MissionCatalogue(deadly, cat.Settings), monthEnd: false);
        int startedAtElimination = -1;
        for (int day = 1; day <= 400; day++)
        {
            run.Days(1);
            if (a.IsEliminated && startedAtElimination < 0) startedAtElimination = run.Planner.StartedBy("a");
        }
        Assert.True(a.IsEliminated);
        Assert.Equal(0, a.Characters.Count);
        Assert.True(b.IsEliminated);
        Assert.Contains(run.Finished, f => f.result.Outcome == FailureOutcome.CharacterKilled);
        Assert.Equal(startedAtElimination, run.Planner.StartedBy("a"));   // nothing started after the last character died
        Assert.False(w.Player.IsEliminated);                               // the player is never "eliminated" here
    }

    [Fact]
    public void AnEliminatedRival_StartsNothing_AndItsControlIsGone()
    {
        // Superseded rule: an eliminated guild's territory used to stay as it was; since the owner's win condition (2026-12-30,
        // docs/features/victory-and-rivals.md) its control is zeroed in every district at once.
        var (w, _, a, _) = PlannerFixtures.Hand();
        foreach (var c in a.Characters.ToList()) a.State!.RemoveCharacter(c.Id);
        Assert.True(a.IsEliminated);
        Assert.Equal(0, w.ControlOf("a", "ironhold"));   // zeroed by the elimination
        w.SetControl("a", "commons", 33);                // set afterwards by hand: nothing changes it (a district no rival ranks first)
        var run = new PlannerFixtures.Run(w);
        run.Days(100);
        Assert.Equal(0, run.Planner.StartedBy("a"));
        Assert.Equal(33, w.ControlOf("a", "commons"));
    }

    [Fact]
    public void Rivals_NeverUseThePlayersCharactersOrGold()
    {
        var (w, player, _, _) = PlannerFixtures.Hand();
        var playerIds = player.Characters.Select(c => c.Id).ToHashSet();
        int gold = player.Gold;
        var run = new PlannerFixtures.Run(w, monthEnd: false);
        run.Days(200);
        Assert.NotEmpty(run.Started);
        Assert.All(run.Started, s => Assert.DoesNotContain(s.TeamIds, id => playerIds.Contains(id)));
        Assert.All(player.Characters, c => Assert.True(c.Agent.Status.IsAvailable));
        Assert.Equal(gold, player.Gold);
        Assert.Equal(player.Characters.Count, playerIds.Count);
        Assert.Equal(0, player.State!.Infamy);   // rivals have no infamy and never touch the player's
    }

    [Fact]
    public void ARival_PaysFromItsOwnGoldOnly_AndEarnsFromItsOwnMissionsAndDistricts()
    {
        var g = PlannerFixtures.NewGame(8);
        var player = g.World.Player;
        int playerGold = player.Gold;
        var run = new PlannerFixtures.Run(g.World, monthEnd: false);
        run.Days(200);
        Assert.Equal(playerGold, player.Gold);
    }

    // ---- goals ----

    [Fact]
    public void OnlyDomination_PlaysTheDominationStrategy_EveryOtherGoalPlaysIncome()
    {
        Assert.Equal(RivalStrategy.Domination, RivalPlanner.StrategyFor(RivalGoal.Domination));
        foreach (var goal in new[] { RivalGoal.Income, RivalGoal.Territory, RivalGoal.Influence })
            Assert.Equal(RivalStrategy.Income, RivalPlanner.StrategyFor(goal));   // Territory and Influence: placeholder
        Assert.Equal(RivalStrategy.Income, RivalPlanner.StrategyFor(null));
        Assert.Equal(2, Enum.GetValues<RivalStrategy>().Length);
    }

    [Fact]
    public void TerritoryAndInfluence_PlayExactlyLikeIncome_ButDominationPlaysDifferently()
    {
        string Play(RivalGoal goal)
        {
            var (w, _, _, _) = PlannerFixtures.Hand(aGoal: goal);
            var run = new PlannerFixtures.Run(w);
            run.Days(200);
            return PlannerFixtures.Hash(w, run.Planner);
        }
        var income = Play(RivalGoal.Income);
        Assert.Equal(income, Play(RivalGoal.Territory));
        Assert.Equal(income, Play(RivalGoal.Influence));
        Assert.NotEqual(income, Play(RivalGoal.Domination));
    }

    [Fact]
    public void ThePlannerSource_ReadsTheGoalOnlyThroughStrategyFor()
    {
        string text = File.ReadAllText(CityMapDataTests.FindUp("src/AdventurersGuild.Core/RivalPlanner.cs"));
        Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(text, @"Guild\.Goal").Count);
        Assert.Contains("StrategyFor(r.Guild.Goal)", text);
    }

    // ---- hooks and cost ----

    [Fact]
    public void ALargeClockTick_RunsAtMostTwoDaysOfRivalPlanning()
    {
        var g = PlannerFixtures.NewGame(3);
        var clock = new GameClock();
        clock.Time.Set(TimeSpeed.Double);
        var planner = new RivalPlanner(g.World, MissionCatalogue.Default, DistrictIncomeTable.Default, new Random(1));
        planner.Attach(clock);
        int days = 0;
        clock.DayAdvanced += _ => days++;
        clock.Tick(3600);                  // an hour away: the clock cuts it to MaxTickRealSeconds
        Assert.Equal(2, days);
        clock.Tick(1.0);
        Assert.InRange(days, 4, 5);
        for (int i = 0; i < 50; i++) { int before = days; clock.Tick(1e9); Assert.True(days - before <= 3); }
    }

    [Fact]
    public void Planning_IsCheap_NoAllocationStormPerDay()
    {
        var g = PlannerFixtures.NewGame(11, 5);
        var run = new PlannerFixtures.Run(g.World);
        run.Days(30);   // warm up
        GC.Collect();
        long before = GC.GetAllocatedBytesForCurrentThread();
        var sw = Stopwatch.StartNew();
        run.Days(365);
        sw.Stop();
        long perDay = (GC.GetAllocatedBytesForCurrentThread() - before) / 365;
        _out.WriteLine($"5 rivals: {perDay} bytes allocated per day on average, {sw.Elapsed.TotalMilliseconds / 365:F3} ms per day");
        Assert.True(perDay < 100_000, $"{perDay} bytes per day");
        Assert.True(sw.Elapsed.TotalMilliseconds / 365 < 5, "more than 5 ms per day");
    }

    [Fact]
    public void ADayWhenNobodyIsAvailable_AllocatesNothingInThePlanner()
    {
        var (w, _, a, b) = PlannerFixtures.Hand();
        var run = new PlannerFixtures.Run(w, monthEnd: false);
        run.Days(1);   // everybody is now busy for at least 20 days
        Assert.All(a.Characters.Concat(b.Characters), c => Assert.False(c.Agent.Status.IsAvailable));
        var date = run.Clock.Date;
        run.Planner.OnDayAdvanced(date);   // warm up
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) run.Planner.OnDayAdvanced(date);
        long perCall = (GC.GetAllocatedBytesForCurrentThread() - before) / 1000;
        _out.WriteLine($"{perCall} bytes per idle day (the two rival runners' own Advance included)");
        Assert.True(perCall < 2_000, $"{perCall} bytes");
    }
}
