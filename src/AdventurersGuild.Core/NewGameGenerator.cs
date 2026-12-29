using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>
/// Everything the generator draws from. Core holds no defaults: the caller supplies them (MOCK in the game project).
/// <see cref="Guilds"/> lists the player first, then the rivals. <see cref="Pool"/> must carry a skill catalogue
/// (<see cref="HirePool.Catalogue"/>) so starting skills are legal.
/// </summary>
/// <param name="StartingControl">Control a guild has in its own starting district; must be above the territory threshold (MOCK).</param>
/// <param name="StartingGold">The player's starting gold (MOCK; the owner stated no value). Rival gold is not modelled.</param>
/// <param name="CharactersPerGuild">Owner: four.</param>
public sealed record NewGameSettings(
    CityMap Map,
    WorldSettings World,
    IReadOnlyList<GuildDefinition> Guilds,
    HirePool Pool,
    int CharactersPerGuild,
    int StartingControl,
    int StartingGold,
    int ExtraHireCount,
    string ExtraHireSource,
    string BaseHireSource);

/// <summary>A freshly generated game: the world and the hire candidates on offer.</summary>
public sealed record NewGame(WorldState World, IReadOnlyList<HireCandidate> Hires);

/// <summary>
/// Builds the starting world of a New Game from a seed (owner statement 2026-12-29, docs/features/new-game.md): every guild,
/// the player's and each rival's, starts the same way: four level-1 characters with random stats and one random legal skill,
/// one territory (a random district, never shared) with a headquarters in it, nothing else. Everywhere else control is 0
/// and the player's intel is 0. The same seed and settings give the same world.
/// </summary>
public static class NewGameGenerator
{
    /// <summary>Attempts to redraw a starting character who has no legal skill (all stats below 10) before giving up.</summary>
    const int RedrawLimit = 50;

    public static NewGame Generate(int seed, NewGameSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Validate(settings);
        var rng = new Random(seed);

        // Territories first: shuffle the districts, one each in guild order.
        var districts = settings.Map.Districts.Select(d => d.Id).ToList();
        for (int i = districts.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (districts[i], districts[j]) = (districts[j], districts[i]);
        }

        var usedPortraits = new List<int>();
        var usedNames = new List<string>();
        var records = new List<GuildRecord>();
        for (int g = 0; g < settings.Guilds.Count; g++)
        {
            var def = settings.Guilds[g];
            bool isPlayer = g == 0;
            var members = MakeCharacters(rng, settings, def.Id, usedPortraits, usedNames);
            records.Add(isPlayer
                ? new GuildRecord(def, true, Array.Empty<GuildMember>(), new GuildState(settings.StartingGold, members))
                : new GuildRecord(def, false, members));
        }

        var world = new WorldState(settings.Map, settings.World, records, seed, GameDate.Start);
        for (int g = 0; g < records.Count; g++)
        {
            string district = districts[g];
            world.GrantTerritory(records[g].Id, district, settings.StartingControl);
            world.AddHolding(records[g].Id, new Holding(records[g].Id + "_hq", Holding.HeadquartersKind, Holding.HeadquartersName, district));
        }

        // Fresh candidates, avoiding every starting character's portrait and name.
        var hires = HireGenerator.Generate(rng.Next(), settings.Pool, settings.ExtraHireCount, settings.ExtraHireSource,
            settings.BaseHireSource, usedPortraits, usedNames);
        return new NewGame(world, hires);
    }

    static List<GuildMember> MakeCharacters(Random rng, NewGameSettings s, string guildId, List<int> usedPortraits, List<string> usedNames)
    {
        // The existing hire generator makes the stats, the one legal level-1 skill, the name and the portrait.
        // It always makes 3 base candidates, so ask for the rest as extras.
        int extra = Math.Max(0, s.CharactersPerGuild - HireGenerator.BaseCandidateCount);
        IReadOnlyList<HireCandidate> batch = Array.Empty<HireCandidate>();
        for (int attempt = 0; attempt < RedrawLimit; attempt++)
        {
            batch = HireGenerator.Generate(rng.Next(), s.Pool, extra, "Start", "Start", usedPortraits, usedNames);
            batch = batch.Take(s.CharactersPerGuild).ToList();
            if (batch.All(c => c.Skills.Count == 1)) break;
        }
        var members = new List<GuildMember>();
        for (int i = 0; i < batch.Count; i++)
        {
            var c = batch[i];
            usedPortraits.Add(c.PortraitId);
            usedNames.Add(c.Name);
            members.Add(new GuildMember($"{guildId}_{i + 1}", c.Name, c.Role, c.PortraitId, c.Scores, c.Wage,
                CharacterProgression.NewHire(c.Skills)));
        }
        return members;
    }

    static void Validate(NewGameSettings s)
    {
        if (s.Guilds.Count < 1) throw new ArgumentException("At least the player's guild is needed.");
        if (s.Map.Districts.Count < s.Guilds.Count) throw new ArgumentException("Fewer districts than guilds.");
        if (s.CharactersPerGuild < 1) throw new ArgumentException("CharactersPerGuild must be at least 1.");
        if (s.StartingControl <= s.World.ControlThreshold) throw new ArgumentException("StartingControl must be above the territory threshold.");
        if (s.StartingControl > s.World.ControlMax) throw new ArgumentException("StartingControl is above the control scale.");
        if (s.Pool.Catalogue == null) throw new ArgumentException("The pool needs a skill catalogue.");
        if (s.Guilds.Select(g => g.Id).Distinct().Count() != s.Guilds.Count) throw new ArgumentException("Guild ids must be distinct.");
    }
}
