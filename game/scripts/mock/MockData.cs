using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
namespace AdventurersGuild.Mock;

/// <summary>
/// MOCK DATA. Every value here is a PLACEHOLDER copied from the owner-approved UI mockups
/// (docs/mockups/) so the layout has something to show. None of it is a game rule, default,
/// requirement or threshold. Delete or replace this file when real game state exists.
/// This is the only place mock values may live.
/// </summary>
public static class MockData
{
    public const string Label = "MOCK";

    /// <summary>MOCK starting gold of the guild (owner has not stated one). The live value is <see cref="Guild"/>.Gold.</summary>
    public const int Gold = 1240;
    public const int InfamyPips = 3;
    public const int InfamyPipCount = 6;

    // ---- City map (MOCK) ----
    // District geometry lives in game/data/mock_city_districts.json (also MOCK, see
    // docs/design/data-model.md). Everything below keys on its district ids.

    /// <summary>MOCK: where the district geometry file lives.</summary>
    public const string DistrictFile = "res://data/mock_city_districts.json";

    /// <summary>MOCK: the player's colour on the map.</summary>
    public const string PlayerColor = "8e44c9";

    /// <summary>MOCK: control level at or above which a district counts as territory. Not a game rule.</summary>
    public const int ControlThreshold = 50;

    /// <summary>MOCK: top of the control scale used to draw the control bar.</summary>
    public const int ControlMax = 100;

    /// <summary>MOCK: number of intel pips drawn.</summary>
    public const int IntelPipCount = 6;

    /// <summary>
    /// MOCK guilds: the player first, then the three rival guilds (owner 2026-12-29: "The number of enemy guilds is fine").
    /// Names and colours are MOCK. Which districts they start in is NOT fixed any more: <see cref="NewGameGenerator"/> draws them.
    /// </summary>
    public static readonly GuildDefinition[] Guilds =
    {
        new(PlayerId, "Your guild", PlayerColor),
        new("crimson", "Crimson Hand", "c0392b"),
        new("serpent", "Silver Serpents", "3f9a52"),
        new("syndic", "Iron Syndicate", "3d78b8"),
    };

    /// <summary>Id of the player's guild in the world.</summary>
    public const string PlayerId = "player";

    /// <summary>The three rival guilds (everything after the player).</summary>
    public static IEnumerable<GuildDefinition> Rivals => Guilds.Skip(1);

    /// <summary>MOCK: control a guild has in its own starting district (above <see cref="ControlThreshold"/>, so it counts as territory).</summary>
    public const int StartingControl = 60;

    /// <summary>MOCK: characters each guild starts with. Owner: "four characters".</summary>
    public const int StartingCharacters = 4;

    /// <summary>
    /// MOCK seed of the world the running game uses until the New Game wiring card draws a fresh seed from the system clock
    /// at each New Game (docs/features/new-game.md). Tests of the generator use their own fixed seeds.
    /// </summary>
    public const int WorldSeed = 1;

    /// <summary>MOCK numbers of the world: territory threshold, control scale, intel pips, intel level that reveals an owner.</summary>
    public static readonly WorldSettings WorldSettings = new(ControlThreshold, ControlMax, IntelPipCount);

    const string PlaceholderBonus = "(bonus by district type, TBD)";

    /// <summary>MOCK text of the bonus a controlled district gives, by district type (no bonus rule exists).</summary>
    public static string BonusFor(District district) => district.DistrictType switch
    {
        "Slums" => "Recruitment opportunities each month",
        "Market" => "Money each month (amount TBD)",
        "Docks" => "Contraband items each month",
        _ => PlaceholderBonus,
    };

    static CityMap? _city;

    /// <summary>The city, read from <see cref="DistrictFile"/> (geometry, names and district types are data, not code).</summary>
    public static CityMap City => _city ??= CityMap.FromJson(Godot.FileAccess.GetFileAsString(DistrictFile));

    // ---- Characters (MOCK) ----
    // Names, roles, skill levels and wages below are placeholders from the mockups. A character's mission status is
    // held by Character.Agent (Core MissionAgent) and changed by the mission runner.

    /// <summary>
    /// UI view of a <see cref="GuildMember"/> on the guild's roster (Core, <see cref="Guild"/>). Holds no data of its own:
    /// identity, wage, scores, status and progression all live on the member.
    /// </summary>
    public sealed class Character
    {
        public Character(GuildMember member) { Member = member; }
        public GuildMember Member { get; }
        public string Id => Member.Id;
        public string Name => Member.Name;
        public string Role => Member.Role;
        /// <summary>Portrait id, 1..PortraitCount (game/assets/portraits/portrait_NN.png). Identity data, saved with the character.</summary>
        public int PortraitId => Member.PortraitId;
        /// <summary>
        /// Level, mission counts, pending level-ups and skill levels (Core logic, docs/features/character-progression.md).
        /// Replaced by a new instance when a mission is recorded or a level-up is saved.
        /// </summary>
        public CharacterProgression Progress
        {
            get => Member.Agent.Progress;
            set => Member.Agent.Progress = value;
        }
        /// <summary>The character as the mission logic sees it (status and progression).</summary>
        public MissionAgent Agent => Member.Agent;
        /// <summary>Skill name to level (1..3); skills at level 0 are not listed. Read from <see cref="Progress"/>.</summary>
        public IReadOnlyDictionary<string, int> Skills => Progress.SkillLevels;
        public AbilityScores Scores => Member.Scores;
        /// <summary>Monthly wage (MOCK value for the starting roster; the hire's wage for a hired character).</summary>
        public int MonthlyWage => Member.MonthlyWage;
    }

    // ---- Character names and portraits (MOCK) ----
    // Owner (2026-12-28): "Each character will get a random portrait and name when created." The generator
    // is AdventurersGuild.Core.CharacterGenerator; the name lists are MOCK data in the file below.

    /// <summary>MOCK: where the first name and surname lists live.</summary>
    public const string NamesFile = "res://data/mock_character_names.json";

    /// <summary>Number of portraits in game/assets/portraits (portrait_01.png ... portrait_54.png).</summary>
    public const int PortraitCount = 54;

    /// <summary>MOCK seed for the starting roster's names and portraits.</summary>
    public const int RosterSeed = 2813;

    /// <summary>MOCK first names and surnames, read from <see cref="NamesFile"/>. Declared before the roster and hires that use it.</summary>
    public static readonly CharacterNamePool NamePool = CharacterNamePool.FromJson(Godot.FileAccess.GetFileAsString(NamesFile));

    static GuildState MakeGuild()
    {
        var rng = new Random(RosterSeed);
        var takenPortraits = new List<int>();
        var takenNames = new List<string>();
        GuildMember Mk(string id, string role, AbilityScores scores, int wage, CharacterProgression progress)
        {
            var who = CharacterGenerator.Create(rng, NamePool, PortraitCount, takenPortraits, takenNames);
            takenPortraits.Add(who.PortraitId);
            takenNames.Add(who.Name);
            return new GuildMember(id, who.Name, role, who.PortraitId, scores, wage, progress);
        }
        var roster = new List<GuildMember>
        {
            Mk("mira", "Pickpocket", new(8, 17, 10, 11, 13, 14), 60,
                new(3, 6, 4, 1, 1, new Dictionary<string, int> { ["Thievery"] = 3, ["Stealth"] = 2 })),
            Mk("doran", "Burglar", new(11, 16, 11, 12, 11, 9), 75,
                new(2, 2, 1, 0, 0, new Dictionary<string, int> { ["Thievery"] = 1, ["Lockpicking"] = 3, ["Stealth"] = 2 })),
            Mk("brakk", "Strong-arm", new(17, 10, 16, 10, 9, 7), 70,
                new(1, 0, 0, 0, 0, new Dictionary<string, int> { ["Intimidation"] = 3, ["Combat: Melee Weapons"] = 2 })),
            Mk("sela", "Burglar", new(9, 15, 10, 12, 11, 11), 80,
                new(1, 1, 0, 0, 0, new Dictionary<string, int> { ["Lockpicking"] = 2, ["Stealth"] = 2 })),
            Mk("pim", "Fence", new(7, 10, 12, 15, 13, 16), 55,
                new(2, 3, 2, 1, 1, new Dictionary<string, int> { ["Thievery"] = 1, ["Magic Items"] = 2, ["Persuasion"] = 3 })),
            Mk("jory", "Pickpocket", new(9, 15, 8, 10, 12, 11), 40,
                new(1, 1, 0, 0, 0, new Dictionary<string, int> { ["Thievery"] = 2 })),
        };
        return new GuildState(Gold, roster);
    }

    /// <summary>
    /// The guild's authoritative state (Core): gold and the roster with wages and statuses. Replaces the old MOCK gold and
    /// wage totals. <see cref="ResetCharacters"/> restores the MOCK starting guild (1,240 gold, six characters).
    /// </summary>
    public static GuildState Guild { get; private set; } = MakeGuild();

    /// <summary>
    /// Set by the title screen's New Game (and the DEBUG panel) to the seed of the game about to start; the main scene takes it
    /// in <c>MissionPlay.Begin</c> and clears it. When it is null the main scene starts the legacy MOCK game (the six MOCK
    /// characters on world seed <see cref="WorldSeed"/>), which only tests and a scene run straight from the editor use.
    /// </summary>
    public static int? PendingSeed { get; set; }

    /// <summary>A fresh seed from the system clock (owner: New Game creates random conditions; docs/features/new-game.md).</summary>
    public static int FreshSeed() => (int)((DateTime.UtcNow.Ticks ^ (DateTime.UtcNow.Ticks >> 32)) & int.MaxValue);

    /// <summary>
    /// Starts a generated game: builds the world from <paramref name="seed"/> (<see cref="NewGameGenerator"/>), makes the world's player
    /// guild the live <see cref="Guild"/> (four level 1 characters, 1,240 MOCK gold) and the generated candidates the hire list.
    /// </summary>
    public static NewGame StartGenerated(int seed)
    {
        var game = GenerateWorld(seed);
        Guild = game.World.Player.State!;
        _views.Clear();
        Hires = game.Hires.Select((c, i) => new MockHire($"hire{i}", c)).ToList();
        return game;
    }

    readonly static Dictionary<GuildMember, Character> _views = new();

    /// <summary>The roster as UI views, in roster order. A character dropped at month end is gone from this list.</summary>
    public static IReadOnlyList<Character> Characters =>
        Guild.Roster.Select(m =>
        {
            if (!_views.TryGetValue(m, out var c)) _views[m] = c = new Character(m);
            return c;
        }).ToList();

    /// <summary>Restores the initial MOCK guild and candidate list (used by tests and New Game).</summary>
    public static void ResetCharacters()
    {
        Guild = MakeGuild();
        _views.Clear();
        ResetHires();
    }

    // ---- Mission play (MOCK) ----
    // Mission definitions (names, skill requirements, team sizes, durations, rewards, chances) are MOCK data in
    // src/AdventurersGuild.Core/Data/mock_missions.json (Core: MissionCatalogue). Which missions a district lists is derived from it (Core MissionAvailability),
    // and whether they are locked comes from the catalogue's MOCK minimums and the world's control and intel. Status (Busy, Wounded, Imprisoned) lives on
    // Character.Agent and is changed by the mission runner (see AdventurersGuild.Missions.MissionPlay).

    /// <summary>MOCK: random seed of the mission runner, so a new game plays out the same way each time.</summary>
    public const int MissionSeed = 4217;

    /// <summary>MOCK: random seed of the month-end drops, so a new game plays out the same way each time.</summary>
    public const int MonthEndSeed = 7301;

    /// <summary>MOCK: Sela starts the game already on this mission, in the district below (stands in for the old "Away" mockup row).</summary>
    public const string StartMissionId = "burglary";
    public const string StartMissionDistrictId = "noble_quarter";
    public const string StartMissionCharacterId = "sela";

    /// <summary>MOCK: Jory starts the game wounded for this many game days (stands in for the old "recovers next month" mockup row).</summary>
    public const string StartWoundedCharacterId = "jory";
    public const int StartWoundedDays = 24;

    // ---- Hires (MOCK) ----
    // The only owner statement: the list changes every month, base is 3 randomized candidates, possibly more
    // from areas under the player's control. Everything below (seed, pool, ranges, fees, which area gives how
    // many extras) is a placeholder. There is no month cycle yet, so the list is generated once from a fixed seed.

    /// <summary>MOCK seed for this month's candidates (stands in for "this month").</summary>
    public const int HireSeed = 2610;

    /// <summary>MOCK: number of extra candidates, standing in for one controlled area (the slums).</summary>
    public const int ExtraHireCount = 1;

    /// <summary>MOCK label of the controlled area the extra candidate comes from.</summary>
    public const string ExtraHireSource = "Slums";

    /// <summary>MOCK label for the base candidates.</summary>
    public const string BaseHireSource = "City";

    /// <summary>MOCK names, roles, skills and ranges the generator draws from.</summary>
    public static readonly HirePool HirePool = new(
        Names: NamePool,
        Roles: new[] { "Pickpocket", "Burglar", "Strong-arm", "Lookout", "Fence" },
        Skills: SkillCatalogue.Default.Skills.Select(s => s.Name).ToArray(),
        StatMin: 7, StatMax: 17,
        SkillCountMin: 1, SkillCountMax: 3,
        SkillLevelMin: 1, SkillLevelMax: 3,
        WageMin: 35, WageMax: 80,
        FeeMin: 60, FeeMax: 130,
        PortraitCount: PortraitCount) { Catalogue = SkillCatalogue.Default };

    /// <summary>A MOCK candidate with an id (the generator itself does not name ids).</summary>
    public sealed record MockHire(string Id, HireCandidate Candidate);

    static List<MockHire> MakeHires() =>
        HireGenerator.Generate(HireSeed, HirePool, ExtraHireCount, ExtraHireSource, BaseHireSource,
                usedPortraits: Characters.Select(c => c.PortraitId), usedNames: Characters.Select(c => c.Name))
            .Select((c, i) => new MockHire($"hire{i}", c)).ToList();

    /// <summary>MOCK candidates on offer this month. <see cref="Hire"/> removes entries.</summary>
    public static List<MockHire> Hires { get; private set; } = MakeHires();

    /// <summary>Restores the initial MOCK candidate list (used by tests).</summary>
    public static void ResetHires() => Hires = MakeHires();

    /// <summary>
    /// Hires a candidate through the Core <see cref="Guild"/>: the fee is deducted from the guild's gold and the character
    /// joins the roster. When the guild cannot afford the fee nothing changes (the candidate stays on offer) and the
    /// result carries the shortfall. Returns null for an unknown hire id.
    /// </summary>
    public static HireResult? Hire(string hireId)
    {
        var h = Hires.FirstOrDefault(x => x.Id == hireId);
        if (h == null) return null;
        var result = Guild.TryHire(h.Candidate, "hired_" + h.Id);
        if (result.Hired) Hires.Remove(h);
        return result;
    }
    // ---- New Game (MOCK) ----

    /// <summary>
    /// The inputs of <see cref="NewGameGenerator"/>: the city, the MOCK guilds, the MOCK name, role, stat and skill pools,
    /// four characters per guild, MOCK starting control and the MOCK starting gold. Holdings: the player's only holding is the
    /// headquarters (no storehouses; the owner said they can come later).
    /// </summary>
    public static NewGameSettings NewGameSettings => new(
        City, WorldSettings, Guilds, HirePool, StartingCharacters, StartingControl, Gold,
        NewGameExtraHireCount, ExtraHireSource, BaseHireSource);

    /// <summary>
    /// MOCK: extra candidates at a New Game. None: the MOCK extra stood for a controlled Slums area, and a new guild holds one random
    /// district, so a fresh game offers the three base candidates (card: "Hires: three fresh candidates").
    /// </summary>
    public const int NewGameExtraHireCount = 0;

    /// <summary>Generates a world for a seed (see <see cref="NewGameGenerator"/>).</summary>
    public static NewGame GenerateWorld(int seed) => NewGameGenerator.Generate(seed, NewGameSettings);
}
