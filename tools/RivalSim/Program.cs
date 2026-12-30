using AdventurersGuild.Core;

// Rival simulation (card "Computer player"): plays N game days of a New Game with the player idle and prints, per rival, the goal
// (test output only: it is never shown in the game), districts held over time, gold, missions started and their outcomes, then a
// one-line summary per run. Used to check that rivals act sensibly with the MOCK data.
//
//   dotnet run --project tools/RivalSim -- [--seeds 1,2,3] [--days 365] [--enemies 3] [--quiet] [--timing]
//   --timing also prints, per seed, what one simulated game day cost in this headless run (whole clock tick) and what the planner
//   alone cost per day (mean and worst day). Wall time of this host, NOT a device figure.

var seeds = new List<int> { 1, 2, 3 };
int days = 365, enemies = 3;
bool quiet = false, timing = false;
for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--seeds": seeds = args[++i].Split(',').Select(int.Parse).ToList(); break;
        case "--days": days = int.Parse(args[++i]); break;
        case "--enemies": enemies = int.Parse(args[++i]); break;
        case "--quiet": quiet = true; break;
        case "--timing": timing = true; break;
        default: Console.Error.WriteLine($"Unknown argument '{args[i]}'."); return 2;
    }
}

string root = FindRoot();
var content = new NewGameContent(
    MapCatalogue.FromDirectory(Path.Combine(root, "game", "data", "maps")),
    new WorldSettings(ControlThreshold: 50, ControlMax: 100, IntelMax: 6),
    new GuildDefinition[]
    {
        new("player", "Your guild", "8e44c9"), new("crimson", "Crimson Hand", "c0392b"), new("serpent", "Silver Serpents", "3f9a52"),
        new("syndic", "Iron Syndicate", "3d78b8"), new("lantern", "Ashen Lanterns", "e0a030"), new("knives", "Gilded Knives", "2aa3a3"),
    },
    new HirePool(
        Names: CharacterNamePool.FromJson(File.ReadAllText(Path.Combine(root, "game", "data", "mock_character_names.json"))),
        Roles: new[] { "Pickpocket", "Burglar", "Strong-arm", "Lookout", "Fence" },
        Skills: SkillCatalogue.Default.Skills.Select(s => s.Name).ToArray(),
        StatMin: 7, StatMax: 17, SkillCountMin: 1, SkillCountMax: 3, SkillLevelMin: 1, SkillLevelMax: 3,
        WageMin: 35, WageMax: 80, FeeMin: 60, FeeMax: 130, PortraitCount: 54) { Catalogue = SkillCatalogue.Default },
    StartingControl: 60, ExtraHireCount: 0, ExtraHireSource: "Slums", BaseHireSource: "City");

var checkpoints = new[] { 30, 90, 180, days }.Where(d => d <= days).Distinct().ToArray();
foreach (int seed in seeds)
{
    var g = new NewGameGenerator(new NewGameSettings(enemies, "tor_caelis", 1240, 4, seed), content).Generate();
    var w = g.World;
    var clock = new GameClock(); clock.Time.Set(TimeSpeed.Play);
    var cat = MissionCatalogue.Default;
    var playerRunner = new MissionRunner(cat.Settings, new Random(seed ^ 0x5eed), w.Player.State!, w);
    playerRunner.Attach(clock);
    var planner = new RivalPlanner(w, cat, DistrictIncomeTable.Default, new Random(seed ^ 0xA11));
    planner.Attach(clock);
    var monthEnd = new MonthEnd(w.Player.State!, new Random(seed ^ 0xBEE), clock.Date, playerRunner, w, DistrictRewardTable.Default, DistrictIncomeTable.Default);
    monthEnd.Attach(clock);

    var outcomes = w.Rivals.ToDictionary(r => r.Id, _ => new SortedDictionary<string, int>());
    var kills = w.Rivals.ToDictionary(r => r.Id, _ => 0);
    var firstEliminated = new Dictionary<string, int>();
    planner.MissionFinished += (id, r) =>
    {
        string key = r.Success ? "success" : r.Outcome.ToString()!;
        outcomes[id][key] = outcomes[id].GetValueOrDefault(key) + 1;
        if (r.Outcome == FailureOutcome.CharacterKilled) kills[id]++;
    };
    var byMission = w.Rivals.ToDictionary(r => r.Id, _ => new SortedDictionary<string, int>());
    var firstDays = new List<string>();
    planner.MissionStarted += s =>
    {
        byMission[s.GuildId][s.Mission.Id] = byMission[s.GuildId].GetValueOrDefault(s.Mission.Id) + 1;
        if (firstDays.Count < 12) firstDays.Add($"d{s.On.DaysSinceStart} {s.GuildId} {s.Mission.Id}@{s.DistrictId} x{s.TeamIds.Count}");
    };
    var held = w.Guilds.ToDictionary(x => x.Id, _ => new List<int>());
    var playerLostAt = -1;
    int playerStartHeld = 1;

    if (!quiet) Console.WriteLine($"=== seed {seed}, {enemies} rival(s), {days} days, player idle ===");
    var wall = System.Diagnostics.Stopwatch.StartNew();
    var slowDays = new List<string>();
    long lastTicks = 0;
    for (int day = 1; day <= days; day++)
    {
        clock.Tick(1.0);
        double dayMs = (planner.TotalElapsedTicks - lastTicks) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        lastTicks = planner.TotalElapsedTicks;
        if (dayMs > 1.0) slowDays.Add($"d{day}={dayMs:F1}ms");
        foreach (var r in w.Rivals)
            if (r.IsEliminated && !firstEliminated.ContainsKey(r.Id)) firstEliminated[r.Id] = day;
        if (Array.IndexOf(checkpoints, day) >= 0)
            foreach (var gd in w.Guilds) held[gd.Id].Add(w.Districts.Count(d => w.HolderOf(d.Id)?.Id == gd.Id));
        if (playerLostAt < 0 && w.Districts.All(d => w.HolderOf(d.Id)?.Id != w.Player.Id)) playerLostAt = day;
    }

    wall.Stop();
    if (timing)
        Console.WriteLine($"seed {seed} timing: {wall.Elapsed.TotalMilliseconds / days * 1000:F1} us per simulated day (whole tick: player runner, planner, month end), " +
                          $"planner {planner.MeanDayMicroseconds:F1} us per day on average, worst day {planner.MaxDayMicroseconds:F1} us ({planner.DaysHandled} days, {enemies} rivals); " +
                          $"planner days over 1 ms: {slowDays.Count}" + (slowDays.Count > 0 ? " (" + string.Join(", ", slowDays.Take(8)) + ")" : ""));
    foreach (var r in w.Rivals)
    {
        string elim = firstEliminated.TryGetValue(r.Id, out var e) ? $" ELIMINATED day {e}" : "";
        if (!quiet)
        {
            Console.WriteLine($"  {r.Name,-16} goal={r.Goal,-9} held@{string.Join("/", checkpoints)}={string.Join("/", held[r.Id])} gold={r.Gold} " +
                              $"started={planner.StartedBy(r.Id)} chars={r.Characters.Count} killed={kills[r.Id]}{elim}");
            Console.WriteLine($"      outcomes: {string.Join(", ", outcomes[r.Id].Select(kv => $"{kv.Key}={kv.Value}"))}");
            Console.WriteLine($"      missions: {string.Join(", ", byMission[r.Id].Select(kv => $"{kv.Key}={kv.Value}"))}");
        }
    }
    if (!quiet) Console.WriteLine("      first starts: " + string.Join("; ", firstDays));
    if (!quiet)
        foreach (var gd in w.Guilds)
            Console.WriteLine($"      control {gd.Name}: " + string.Join(", ", w.Districts.Where(d => w.ControlOf(gd.Id, d.Id) > 0)
                .Select(d => $"{d.Id}={w.ControlOf(gd.Id, d.Id)}")));
    int playerHeld = w.Districts.Count(d => w.HolderOf(d.Id)?.Id == w.Player.Id);
    int rivalsHeld = w.Districts.Count(d => w.Rivals.Any(r => w.HolderOf(d.Id)?.Id == r.Id));
    int started = w.Rivals.Sum(r => planner.StartedBy(r.Id));
    string lost = playerLostAt >= 0 ? $", player held nothing from day {playerLostAt}" : "";
    Console.WriteLine($"seed {seed}: after {days} days rivals hold {rivalsHeld} of {w.Districts.Count} districts (player {playerHeld}, started with {playerStartHeld}), " +
                      $"{started} rival missions, {w.Rivals.Count(r => r.IsEliminated)} of {enemies} rivals eliminated{lost}, refused starts {planner.RefusedTotal}");
}
return 0;

static string FindRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AGENTS.md"))) dir = dir.Parent;
    return dir?.FullName ?? throw new InvalidOperationException("Run from inside the repository (AGENTS.md not found above the tool).");
}
