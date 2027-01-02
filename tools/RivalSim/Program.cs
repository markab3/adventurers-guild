using AdventurersGuild.Core;

// Rival simulation (cards "Computer player" and "Aggressive rivals"): plays whole headless games of a New Game on the shipped map, with the rivals
// on the Domination default, and prints per guild the goal, days alive, holdings destroyed, characters killed, missions started by kind and the
// intel reached (test output only: nothing here is shown in the game). Then, over all seeds, how the games ended.
//
//   dotnet run --project tools/RivalSim -c Release -- [--seeds 1,2,3 | --seed-range 1-20] [--days 730] [--enemies 3] [--player idle|bot]
//       [--quiet] [--timing] [--random-goals]
//   --player idle (default): the player does nothing (10,000 gold, so wages never dissolve the guild: only the rivals can end it).
//   --player bot: the planner plays the player's guild like a Domination rival, with the rival hiring rule: a stand-in for a human, to
//                 measure whether the game can be won. It is NOT a measure of a human player.
//   --player-gold N: the player's starting gold (default 10000; the New Game default is 160: use it with --player bot to see whether the player can pay wages).
//   --random-goals: the earlier uniform random goal assignment instead of every rival Domination.
//   --rival-settings JSON: rival settings (the Data/rival_settings.json format) instead of the shipped ones, to try values without editing the data.

var seeds = new List<int> { 1, 2, 3 };
int days = 730, enemies = 3;
int playerGold = 10000;
bool quiet = false, timing = false, bot = false, randomGoals = false;
string? rivalJson = null;
for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--seeds": seeds = args[++i].Split(',').Select(int.Parse).ToList(); break;
        case "--seed-range": { var p = args[++i].Split('-'); seeds = Enumerable.Range(int.Parse(p[0]), int.Parse(p[1]) - int.Parse(p[0]) + 1).ToList(); break; }
        case "--days": days = int.Parse(args[++i]); break;
        case "--enemies": enemies = int.Parse(args[++i]); break;
        case "--player": bot = args[++i] == "bot"; break;
        case "--player-gold": playerGold = int.Parse(args[++i]); break;
        case "--quiet": quiet = true; break;
        case "--timing": timing = true; break;
        case "--random-goals": randomGoals = true; break;
        case "--rival-settings": rivalJson = args[++i]; break;
        default: Console.Error.WriteLine($"Unknown argument '{args[i]}'."); return 2;
    }
}

string root = FindRoot();
var content = new NewGameContent(
    MapCatalogue.FromDirectory(Path.Combine(root, "game", "data", "maps")),
    new WorldSettings(ControlThreshold: 50, ControlMax: 100, IntelMax: 5),
    new GuildDefinition[]
    {
        new("player", "Your guild", "8e44c9"), new("crimson", "Crimson Hand", "c0392b"), new("serpent", "Silver Serpents", "3f9a52"),
        new("syndic", "Iron Syndicate", "3d78b8"), new("lantern", "Ashen Lanterns", "e0a030"), new("knives", "Gilded Knives", "2aa3a3"),
    },
    new HirePool(
        Names: CharacterNamePool.FromJson(File.ReadAllText(Path.Combine(root, "game", "data", "mock_character_names.json")), File.ReadAllText(Path.Combine(root, "game", "data", "portrait_gender.json"))),
        Skills: SkillCatalogue.Default.Skills.Select(s => s.Name).ToArray(),
        StatMin: 7, StatMax: 17, SkillCountMin: 1, SkillCountMax: 3, SkillLevelMin: 1, SkillLevelMax: 3,
        FeeMin: 60, FeeMax: 130, PortraitCount: 54) { Catalogue = SkillCatalogue.Default },
    StartingControl: 60, ExtraHireCount: 0, ExtraHireSource: "Slums", BaseHireSource: "City")
{
    Rivals = (rivalJson != null ? RivalSettings.FromJson(rivalJson) : RivalSettings.Default) with { Assignment = randomGoals ? RivalGoalAssignment.Random : (rivalJson != null ? RivalSettings.FromJson(rivalJson).Assignment : RivalSettings.Default.Assignment) },
};

var results = new List<RivalSimResult>();
foreach (int seed in seeds)
{
    var wall = System.Diagnostics.Stopwatch.StartNew();
    var r = RivalSimulation.Run(content, new RivalSimOptions(seed, enemies, days, PlayerGold: playerGold, PlayerBot: bot));
    wall.Stop();
    results.Add(r);
    if (!quiet)
    {
        Console.WriteLine($"=== seed {seed}, {enemies} rival(s), up to {days} days, player {(bot ? "bot (planner)" : "idle")}: {r.EndKind} on day {r.EndDay}" +
                          (r.PlayerLossCause is { } c ? $" (player lost: {c})" : "") + (r.WinnerId != null ? $", last guild standing: {r.WinnerId}" : "") + " ===");
        foreach (var g in r.Guilds)
        {
            string elim = g.Eliminated ? $" ELIMINATED day {g.DaysAlive} ({g.Cause})" : "";
            Console.WriteLine($"  {g.Name,-16} goal={(g.IsPlayer ? "(player)" : g.Aim),-10} daysAlive={g.DaysAlive,3} holdingsDestroyed={g.HoldingsDestroyed} charsKilled={g.CharactersKilled} " +
                              $"lostOnMissions={g.KilledOnMissions} hired={g.Hired} droppedForWages={g.DroppedForWages} gold={g.FinalGold} chars={g.FinalCharacters} holdings={g.FinalHoldings} " +
                              $"districts={g.FinalDistrictsHeld} infamy={g.Infamy}{elim}");
            Console.WriteLine($"      intel: known={g.DistrictsKnown} atLevel5={g.DistrictsAtLevel5} max={g.MaxIntel} firstLevel5Day={(g.FirstLevel5Day < 0 ? "never" : g.FirstLevel5Day.ToString())}; " +
                              $"started={g.Started}: {string.Join(", ", g.StartedByKind.Select(kv => $"{kv.Key}={kv.Value}"))}");
            if (g.Samples.Count > 0)
                Console.WriteLine("      every 90 days (day gold/chars/held/known/atLevel5): " + string.Join("  ", g.Samples.Select(s => $"d{s.Day} {s.Gold}/{s.Characters}/{s.Held}/{s.Known}/{s.Level5}")));
        }
    }
    if (timing) Console.WriteLine($"seed {seed} timing: {wall.Elapsed.TotalMilliseconds:F0} ms wall for {r.EndDay} days ({wall.Elapsed.TotalMilliseconds * 1000 / Math.Max(1, r.EndDay):F0} us per day)");
    Console.WriteLine($"seed {seed}: {r.EndKind} day {r.EndDay}; rivals eliminated {r.Rivals.Count(x => x.Eliminated)}/{enemies}; holdings destroyed {r.Guilds.Sum(x => x.HoldingsDestroyed)}; " +
                      $"characters killed {r.Guilds.Sum(x => x.CharactersKilled)}; rival missions {r.Rivals.Sum(x => x.Started)}; refused starts {r.RefusedStarts}; hash {r.WorldHash[..12]}");
}

if (results.Count > 1)
{
    Console.WriteLine();
    Console.WriteLine($"--- {results.Count} games, {enemies} rival(s), {days} days max, player {(bot ? "bot" : "idle")} ---");
    foreach (var grp in results.GroupBy(r => r.EndKind).OrderBy(g => g.Key))
        Console.WriteLine($"{grp.Key,-11} {grp.Count(),3} games" + (grp.Any() ? $"; end day min {grp.Min(r => r.EndDay)} median {Median(grp.Select(r => r.EndDay))} max {grp.Max(r => r.EndDay)}" : ""));
    var rivalStats = results.SelectMany(r => r.Rivals).ToList();
    Console.WriteLine($"rivals: {rivalStats.Count}, eliminated {rivalStats.Count(x => x.Eliminated)}, " +
                      $"reached intel 5 somewhere {rivalStats.Count(x => x.FirstLevel5Day >= 0)} (first on day median {Median(rivalStats.Where(x => x.FirstLevel5Day >= 0).Select(x => x.FirstLevel5Day))}), " +
                      $"destroyed a holding {rivalStats.Count(x => x.HoldingsDestroyed > 0)}, killed a character {rivalStats.Count(x => x.CharactersKilled > 0)}, " +
                      $"holdings destroyed total {rivalStats.Sum(x => x.HoldingsDestroyed)}, characters killed total {rivalStats.Sum(x => x.CharactersKilled)}");
    Console.WriteLine($"rival eliminations by cause: no characters {rivalStats.Count(x => x.Cause == EliminationCause.NoCharacters)}, no holdings {rivalStats.Count(x => x.Cause == EliminationCause.NoHoldings)}; " +
                      $"hired {rivalStats.Sum(x => x.Hired)}, dropped for wages {rivalStats.Sum(x => x.DroppedForWages)}, killed on own missions {rivalStats.Sum(x => x.KilledOnMissions)}, " +
                      $"mean days alive {rivalStats.Average(x => x.DaysAlive):F0}; missions by kind: {string.Join(", ", rivalStats.SelectMany(x => x.StartedByKind).GroupBy(kv => kv.Key).OrderByDescending(g => g.Sum(kv => kv.Value)).Select(g => $"{g.Key}={g.Sum(kv => kv.Value)}"))}");
    var lost = results.Where(r => r.Outcome == GameOutcome.Lost).ToList();
    if (lost.Count > 0) Console.WriteLine($"player lost in {lost.Count} games: day min {lost.Min(r => r.EndDay)} median {Median(lost.Select(r => r.EndDay))} max {lost.Max(r => r.EndDay)}; " +
                                          $"by no characters {lost.Count(r => r.PlayerLossCause == EliminationCause.NoCharacters)}, by no holdings {lost.Count(r => r.PlayerLossCause == EliminationCause.NoHoldings)}");
    var pl = results.Select(r => r.Player).ToList();
    Console.WriteLine($"player guild: reached intel 5 {pl.Count(x => x.FirstLevel5Day >= 0)}, mean districts held at the end {pl.Average(x => x.FinalDistrictsHeld):F1}");
}
return 0;

static int Median(IEnumerable<int> xs)
{
    var l = xs.OrderBy(x => x).ToList();
    return l.Count == 0 ? -1 : l[l.Count / 2];
}

static string FindRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AGENTS.md"))) dir = dir.Parent;
    return dir?.FullName ?? throw new InvalidOperationException("Run from inside the repository (AGENTS.md not found above the tool).");
}
