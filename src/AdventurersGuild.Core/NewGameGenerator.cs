using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>A freshly generated game: the world and the hire candidates on offer.</summary>
public sealed record NewGame(WorldState World, IReadOnlyList<HireCandidate> Hires);

/// <summary>
/// Builds the starting world of a New Game from <see cref="NewGameSettings"/> (owner statements 2026-12-29, docs/features/new-game.md):
/// every guild, the player's and each rival's, starts the same way: <see cref="NewGameSettings.StartingRecruits"/> level-1
/// characters with random stats and one random legal skill, one territory (a random district, never shared) with a headquarters
/// in it, nothing else. Everywhere else control is 0 and the player's intel is 0. The same settings (seed included) give the same world.
/// </summary>
public sealed class NewGameGenerator
{
    /// <summary>Attempts to redraw a starting character who has no legal skill (all stats below 10) before giving up.</summary>
    const int RedrawLimit = 50;

    readonly NewGameSettings _settings;
    readonly NewGameContent _content;

    /// <summary>Throws <see cref="ArgumentException"/> with the reasons when the settings are not valid for the content (see <see cref="NewGameSettings.Problems"/>).</summary>
    public NewGameGenerator(NewGameSettings settings, NewGameContent content)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(content);
        ValidateContent(content);
        var problems = settings.Problems(content);
        if (problems.Count > 0) throw new ArgumentException(string.Join(" ", problems), nameof(settings));
        _settings = settings;
        _content = content;
    }

    public NewGame Generate() => Generate(null);

    /// <summary>
    /// Generates the world. With <paramref name="playerGuild"/> the player's record is built around that live guild (its roster and gold)
    /// instead of the four generated characters, which are still drawn and then dropped so every rival, territory and hire stays the same
    /// for the seed. The legacy MOCK start uses this: the guild the screens and the mission runner play with must be the guild the world
    /// judges, or rivals kill characters nobody sees and the world ends (Lost) while the screens keep running (finding F-1).
    /// </summary>
    public NewGame Generate(GuildState? playerGuild)
    {
        var map = _content.Maps.Load(_settings.MapId);
        var guilds = _content.Guilds.Take(_settings.EnemyGuildCount + 1).ToList();   // the player, then the first N rivals
        var rng = new Random(_settings.Seed);

        // Territories first: shuffle the districts, one each in guild order.
        var districts = map.Districts.Select(d => d.Id).ToList();
        for (int i = districts.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (districts[i], districts[j]) = (districts[j], districts[i]);
        }

        var usedPortraits = new List<int>();
        var usedNames = new List<string>();
        var records = new List<GuildRecord>();
        for (int g = 0; g < guilds.Count; g++)
        {
            var def = guilds[g];
            bool isPlayer = g == 0;
            var members = MakeCharacters(rng, def.Id, usedPortraits, usedNames);
            records.Add(isPlayer
                ? new GuildRecord(def, true, Array.Empty<GuildMember>(), playerGuild ?? new GuildState(_settings.StartingGold, members))
                : new GuildRecord(def, false, members, null, null, _content.Rivals.StartingGold ?? _settings.StartingGold));   // rivals start with the same gold as the player unless the MOCK rival setting says otherwise
        }

        var world = new WorldState(map, _content.World, records, _settings.Seed, GameDate.Start);
        for (int g = 0; g < records.Count; g++)
        {
            string district = districts[g];
            world.GrantTerritory(records[g].Id, district, _content.StartingControl);
            world.AddHolding(records[g].Id, new Holding(records[g].Id + "_hq", Holding.HeadquartersKind, Holding.HeadquartersName, district));
        }

        // Fresh candidates, avoiding every starting character's portrait and name.
        var hires = HireGenerator.Generate(rng.Next(), _content.Pool, _content.ExtraHireCount, _content.ExtraHireSource,
            _content.BaseHireSource, usedPortraits, usedNames);

        // Rival goals. Owner 2026-12-30: "Actually default rival guilds to Domination": every rival is Domination unless the data setting
        // rivalGoalAssignment says Random (the earlier draw: uniform over the four goals, one draw per rival in guild order, repeats allowed).
        // Drawn LAST, and no draw at all for AllDomination, so the characters, territories and hires of a seed never depend on it. Never shown to the player.
        var goals = Enum.GetValues<RivalGoal>();
        foreach (var rival in records.Where(r => !r.IsPlayer))
            rival.Goal = _content.Rivals.Assignment == RivalGoalAssignment.Random ? goals[rng.Next(goals.Length)] : RivalGoal.Domination;
        return new NewGame(world, hires);
    }

    List<GuildMember> MakeCharacters(Random rng, string guildId, List<int> usedPortraits, List<string> usedNames)
    {
        // The existing hire generator makes the stats, the one legal level-1 skill, the name and the portrait.
        // It always makes 3 base candidates, so ask for the rest as extras.
        int count = _settings.StartingRecruits;
        int extra = Math.Max(0, count - HireGenerator.BaseCandidateCount);
        IReadOnlyList<HireCandidate> batch = Array.Empty<HireCandidate>();
        for (int attempt = 0; attempt < RedrawLimit; attempt++)
        {
            batch = HireGenerator.Generate(rng.Next(), _content.Pool, extra, "Start", "Start", usedPortraits, usedNames);
            batch = batch.Take(count).ToList();
            if (batch.All(c => c.Skills.Count == 1)) break;
        }
        batch = EnsureGatherInformation(rng, batch.ToList());
        var members = new List<GuildMember>();
        for (int i = 0; i < batch.Count; i++)
        {
            var c = batch[i];
            usedPortraits.Add(c.PortraitId);
            usedNames.Add(c.Name);
            members.Add(new GuildMember($"{guildId}_{i + 1}", c.Name, c.Role, c.PortraitId, c.Scores,
                CharacterProgression.NewHire(c.Skills)));
        }
        return members;
    }

    /// <summary>The skill every starting guild must be able to use (owner statement 2026-12-30, docs/features/new-game.md).</summary>
    public const string RequiredStartingSkill = "Gather Information";

    /// <summary>Attempts to re-roll one character's stats until the required stat reaches the level 1 minimum.</summary>
    const int StatRerollLimit = 10000;

    /// <summary>
    /// Owner statement 2026-12-30: at least one initial character has Gather Information. Applied to every guild (chosen, owner
    /// may change). When nobody has it, the character with the highest stat for the skill (Cha; the first one on a tie) gets it at
    /// level 1 as their one starting skill, replacing the random one. When even that stat is below the level 1 minimum (10), that
    /// one character's six stats are re-rolled from the same seeded stream until it is 10 or more. Stats are never changed after
    /// this. Does nothing when the pool has no such skill or its stat range cannot reach the minimum.
    /// </summary>
    IReadOnlyList<HireCandidate> EnsureGatherInformation(Random rng, List<HireCandidate> batch)
    {
        var pool = _content.Pool;
        if (batch.Count == 0 || pool.Catalogue == null || !pool.Skills.Contains(RequiredStartingSkill)
            || !pool.Catalogue.TryGet(RequiredStartingSkill, out var def)) return batch;
        if (batch.Any(c => c.Skills.ContainsKey(RequiredStartingSkill))) return batch;

        int need = SkillRules.StatNeededFor(1);
        if (pool.StatMax < need) return batch;

        int best = 0;
        for (int i = 1; i < batch.Count; i++)
            if (batch[i].Scores.Get(def.Stat) > batch[best].Scores.Get(def.Stat)) best = i;

        var scores = batch[best].Scores;
        for (int attempt = 0; scores.Get(def.Stat) < need; attempt++)
        {
            if (attempt >= StatRerollLimit) throw new InvalidOperationException("Could not roll stats that allow " + RequiredStartingSkill + ".");
            int Stat() => rng.Next(pool.StatMin, pool.StatMax + 1);
            scores = new AbilityScores(Stat(), Stat(), Stat(), Stat(), Stat(), Stat());
        }
        batch[best] = batch[best] with { Scores = scores, Skills = new Dictionary<string, int> { [RequiredStartingSkill] = 1 } };
        return batch;
    }

    static void ValidateContent(NewGameContent c)
    {
        if (c.Guilds.Count < 1) throw new ArgumentException("At least the player's guild is needed.");
        if (c.StartingControl <= c.World.ControlThreshold) throw new ArgumentException("StartingControl must be above the territory threshold.");
        if (c.StartingControl > c.World.ControlMax) throw new ArgumentException("StartingControl is above the control scale.");
        if (c.Pool.Catalogue == null) throw new ArgumentException("The pool needs a skill catalogue.");
        if (c.Guilds.Select(g => g.Id).Distinct().Count() != c.Guilds.Count) throw new ArgumentException("Guild ids must be distinct.");
    }
}
