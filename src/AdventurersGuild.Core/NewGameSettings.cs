using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>
/// What everything the generator draws from besides the player's choices. Core holds no defaults for these: the caller
/// supplies them (MOCK in the game project). <see cref="Guilds"/> lists the player first, then the rival guilds in the
/// order they are used (a game with N enemies uses the first N; the list must hold at least
/// <see cref="NewGameSettings.MaxEnemyGuilds"/> rivals for the full range). <see cref="Pool"/> must carry a skill
/// catalogue (<see cref="HirePool.Catalogue"/>) so starting skills are legal.
/// </summary>
/// <param name="Maps">The static maps, by id.</param>
/// <param name="StartingControl">Control a guild has in its own starting district; must be above the territory threshold (MOCK).</param>
public sealed record NewGameContent(
    MapCatalogue Maps,
    WorldSettings World,
    IReadOnlyList<GuildDefinition> Guilds,
    HirePool Pool,
    int StartingControl,
    int ExtraHireCount,
    string ExtraHireSource,
    string BaseHireSource)
{
    /// <summary>How rival goals are assigned (owner 2026-12-30: default Domination) and the rival hiring settings; the shipped data by default.</summary>
    public RivalSettings Rivals { get; init; } = RivalSettings.Default;
}

/// <summary>
/// The New Game choices (owner statement 2026-12-29, docs/features/new-game.md): number of enemy guilds, map, starting
/// gold, starting recruits per guild and the seed. Nothing else is a setting. Limits and defaults are MOCK (chosen, owner may change).
/// <see cref="Problems"/> says why a value set is refused; <see cref="Clamped"/> forces it into range.
/// </summary>
/// <param name="EnemyGuildCount">Rival guilds, <see cref="MinEnemyGuilds"/>..<see cref="MaxEnemyGuilds"/>.</param>
/// <param name="MapId">Id of a map in the <see cref="MapCatalogue"/>.</param>
/// <param name="StartingGold">The player's starting gold, <see cref="MinStartingGold"/>..<see cref="MaxStartingGold"/>. Rival gold is not modelled.</param>
/// <param name="StartingRecruits">Characters every guild starts with (the player's and each rival's), <see cref="MinStartingRecruits"/>..<see cref="MaxStartingRecruits"/>.</param>
/// <param name="Seed">The seed the world is generated from; the same settings plus the same seed give the identical world.</param>
public sealed record NewGameSettings(int EnemyGuildCount, string MapId, int StartingGold, int StartingRecruits, int Seed)
{
    // MOCK limits and defaults.
    public const int DefaultEnemyGuildCount = 3;
    public const int MinEnemyGuilds = 1;
    public const int MaxEnemyGuilds = 5;
    public const int DefaultStartingGold = 1240;
    public const int MinStartingGold = 0;
    public const int MaxStartingGold = 10000;
    public const int DefaultStartingRecruits = 4;
    public const int MinStartingRecruits = 1;
    public const int MaxStartingRecruits = 8;

    /// <summary>The defaults (3 enemies, the catalogue's default map, 1,240 gold, 4 recruits) with the given seed.</summary>
    public static NewGameSettings Default(NewGameContent content, int seed) =>
        new(DefaultEnemyGuildCount, content.Maps.DefaultMapId, DefaultStartingGold, DefaultStartingRecruits, seed);

    /// <summary>A random non-negative seed (system random; the New Game screen shows it and offers a reroll).</summary>
    public static int RandomSeed() => Random.Shared.Next();

    /// <summary>The defaults with a random seed.</summary>
    public static NewGameSettings Default(NewGameContent content) => Default(content, RandomSeed());

    /// <summary>
    /// The reasons these settings are refused for this content (empty when valid): unknown map, a count or amount out of
    /// range, more enemies than the map has districts for or than guild definitions exist, and more starting characters
    /// (plus the candidate hires) than there are portraits.
    /// </summary>
    public IReadOnlyList<string> Problems(NewGameContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var problems = new List<string>();
        if (!content.Maps.Contains(MapId)) problems.Add($"Unknown map '{MapId}'.");
        if (EnemyGuildCount < MinEnemyGuilds || EnemyGuildCount > MaxEnemyGuilds)
            problems.Add($"Enemy guilds must be {MinEnemyGuilds} to {MaxEnemyGuilds} (got {EnemyGuildCount}).");
        if (EnemyGuildCount > MaxEnemiesFor(content, MapId))
            problems.Add($"At most {MaxEnemiesFor(content, MapId)} enemy guilds fit this map and guild list (got {EnemyGuildCount}).");
        if (StartingGold < MinStartingGold || StartingGold > MaxStartingGold)
            problems.Add($"Starting gold must be {MinStartingGold} to {MaxStartingGold} (got {StartingGold}).");
        if (StartingRecruits < MinStartingRecruits || StartingRecruits > MaxStartingRecruits)
            problems.Add($"Starting recruits must be {MinStartingRecruits} to {MaxStartingRecruits} (got {StartingRecruits}).");
        int guilds = EnemyGuildCount + 1;
        int needed = guilds * StartingRecruits + HireCandidates(content);
        if (guilds > 0 && StartingRecruits > 0 && needed > content.Pool.PortraitCount)
            problems.Add($"{guilds} guilds of {StartingRecruits} characters plus {HireCandidates(content)} candidates need {needed} portraits; only {content.Pool.PortraitCount} exist.");
        return problems;
    }

    /// <summary>These settings forced into range for this content: an unknown map becomes the default map; counts and amounts move to the nearest legal value; recruits shrink until the portraits suffice.</summary>
    public NewGameSettings Clamped(NewGameContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        string map = content.Maps.Contains(MapId) ? MapId : content.Maps.DefaultMapId;
        int enemies = Math.Clamp(EnemyGuildCount, MinEnemyGuilds, Math.Max(MinEnemyGuilds, MaxEnemiesFor(content, map)));
        int gold = Math.Clamp(StartingGold, MinStartingGold, MaxStartingGold);
        int recruits = Math.Clamp(StartingRecruits, MinStartingRecruits, MaxStartingRecruits);
        int byPortraits = (content.Pool.PortraitCount - HireCandidates(content)) / (enemies + 1);
        recruits = Math.Max(MinStartingRecruits, Math.Min(recruits, byPortraits));
        return new NewGameSettings(enemies, map, gold, recruits, Seed);
    }

    /// <summary>Most enemies this map and guild list allow: at most <see cref="MaxEnemyGuilds"/>, one district per guild (the player too), one definition per rival.</summary>
    public static int MaxEnemiesFor(NewGameContent content, string mapId)
    {
        int districts = content.Maps.Contains(mapId) ? content.Maps.Load(mapId).Districts.Count : 0;
        return Math.Min(MaxEnemyGuilds, Math.Min(districts - 1, content.Guilds.Count - 1));
    }

    static int HireCandidates(NewGameContent content) => HireGenerator.BaseCandidateCount + content.ExtraHireCount;
}
