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

    /// <summary>MOCK starting gold of the legacy MOCK guild (the New Game default is 160, owner 2027-01-01, <see cref="NewGameSettings.DefaultStartingGold"/>). The live value is <see cref="Guild"/>.Gold.</summary>
    public const int Gold = 1240;
    /// <summary>Infamy pips drawn in the status bar: the infamy cap of the Core guild state (owner: 10). The lit count is <see cref="Guild"/>.Infamy (0 at New Game).</summary>
    public const int InfamyPipCount = GuildState.InfamyMax;

    // ---- City map (MOCK) ----
    // District geometry lives in the map files of game/data/maps/ (also MOCK, see docs/design/data-model.md).
    // Everything below keys on the district ids of the default map, "Tor-Caelis".

    /// <summary>MOCK: the folder of map files; every "*.json" in it is a selectable map (file name = map id).</summary>
    public const string MapsFolder = "res://data/maps";

    /// <summary>MOCK: where the default map's geometry file lives (the only map for now).</summary>
    public const string DistrictFile = MapsFolder + "/tor_caelis.json";

    /// <summary>MOCK: the player's colour on the map.</summary>
    public const string PlayerColor = "8e44c9";

    /// <summary>MOCK: control level at or above which a district counts as territory. Not a game rule.</summary>
    public const int ControlThreshold = 50;

    /// <summary>MOCK: top of the control scale used to draw the control bar.</summary>
    public const int ControlMax = 100;

    /// <summary>MOCK: number of intel pips drawn.</summary>
    public const int IntelPipCount = 5;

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
        // Two more MOCK rivals so the New Game setting can go up to five enemy guilds.
        new("lantern", "Ashen Lanterns", "e0a030"),
        new("knives", "Gilded Knives", "2aa3a3"),
    };

    /// <summary>Id of the player's guild in the world.</summary>
    public const string PlayerId = "player";

    /// <summary>The three rival guilds (everything after the player).</summary>
    public static IEnumerable<GuildDefinition> Rivals => Guilds.Skip(1);

    /// <summary>MOCK: control a guild has in its own starting district (above <see cref="ControlThreshold"/>, so it counts as territory).</summary>
    public const int StartingControl = 60;

    /// <summary>
    /// MOCK seed of the world the running game uses until the New Game wiring card draws a fresh seed from the system clock
    /// at each New Game (docs/features/new-game.md). Tests of the generator use their own fixed seeds.
    /// </summary>
    public const int WorldSeed = 119;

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

    static MapCatalogue? _builtInMaps;
    static MapCatalogue? _maps;

    /// <summary>The built-in maps: every listed "*.json" file in <see cref="MapsFolder"/> (a name starting with "_" is not listed, see <see cref="MapCatalogue.IsMapFile"/>), by id.</summary>
    public static MapCatalogue BuiltInMaps => _builtInMaps ??= LoadBuiltInMaps();

    /// <summary>
    /// The selectable maps: the built-in ones plus the custom city files of <see cref="CustomMapsFolder"/> (read when first asked and
    /// again by <see cref="ReloadMaps"/>, which the New Game settings screen calls when it opens). A custom file that fails validation is
    /// listed with its first problem and cannot be chosen (docs/city-files.md). Geometry, names and district types are data, not code.
    /// </summary>
    public static MapCatalogue Maps => _maps ??= LoadMaps();

    /// <summary>Reads the custom maps folder again, so a file copied in since the last look is seen. Never throws.</summary>
    public static void ReloadMaps() => _maps = LoadMaps();

    static MapCatalogue LoadBuiltInMaps()
    {
        var files = new List<(string, string)>();
        foreach (var f in Godot.DirAccess.GetFilesAt(MapsFolder))
        {
            // Exported builds may list a file with a ".remap" suffix; the name without it is the resource.
            string name = f.EndsWith(".remap") ? f[..^6] : f;
            if (!MapCatalogue.IsMapFile(name)) continue;
            files.Add((name[..^5], Godot.FileAccess.GetFileAsString(MapsFolder + "/" + name)));
        }
        return new MapCatalogue(files);
    }

    /// <summary>The environment variable that moves the custom maps folder (used by the headless tests; normally unset).</summary>
    public const string CustomMapsFolderVariable = "AG_USER_MAPS";

    /// <summary>
    /// Where custom city files go: <c>user://maps</c> (Godot's per-app user data folder; the real path is shown on the New Game settings
    /// screen and in docs/city-files.md), unless <see cref="CustomMapsFolderVariable"/> names another folder.
    /// </summary>
    public static string CustomMapsFolder
    {
        get
        {
            string over = Godot.OS.GetEnvironment(CustomMapsFolderVariable);
            return string.IsNullOrWhiteSpace(over) ? "user://maps" : over;
        }
    }

    /// <summary>The real file system path of <see cref="CustomMapsFolder"/> (what a person types into a file manager or adb).</summary>
    public static string CustomMapsFolderPath => Godot.ProjectSettings.GlobalizePath(CustomMapsFolder);

    /// <summary>Where "Export maps" writes: the "exports" folder inside <see cref="CustomMapsFolder"/>. Never read back as a map.</summary>
    public static string ExportFolder => CustomMapsFolder + "/exports";

    static MapCatalogue LoadMaps()
    {
        var files = new List<(string, string)>();
        var unreadable = new List<(string, string)>();
        try
        {
            Godot.DirAccess.MakeDirRecursiveAbsolute(Godot.ProjectSettings.GlobalizePath(CustomMapsFolder));   // so the folder exists for a person to find
            foreach (var name in Godot.DirAccess.GetFilesAt(CustomMapsFolder))
            {
                if (!MapCatalogue.IsMapFile(name)) continue;   // not .json, or a name starting with "_"
                try
                {
                    using var file = Godot.FileAccess.Open(CustomMapsFolder + "/" + name, Godot.FileAccess.ModeFlags.Read);
                    if (file == null) { unreadable.Add((name, "The file could not be opened.")); continue; }
                    if (file.GetLength() > CityFile.MaxFileChars * 4L) { unreadable.Add((name, $"$: The file is too large (the limit is {CityFile.MaxFileChars:N0} characters).")); continue; }
                    files.Add((name, file.GetAsText()));
                }
                catch (Exception e)
                {
                    unreadable.Add((name, "The file could not be read: " + e.Message));
                }
            }
        }
        catch (Exception e)
        {
            Godot.GD.PushWarning("Custom maps folder could not be read: " + e.Message);
        }
        try
        {
            return BuiltInMaps.WithCustomMaps(files, unreadable);
        }
        catch (Exception e)
        {
            Godot.GD.PushError("Custom maps ignored: " + e.Message);   // a bad file must never stop the game
            return BuiltInMaps;
        }
    }

    /// <summary>
    /// Writes every built-in map as a city file to <c>&lt;exports folder&gt;/&lt;id&gt;.json</c> and returns the real paths written
    /// (docs/city-files.md). Throws <see cref="InvalidOperationException"/> with the reason when the folder or a file cannot be written.
    /// </summary>
    public static IReadOnlyList<string> ExportBuiltInMaps()
    {
        var written = new List<string>();
        var err = Godot.DirAccess.MakeDirRecursiveAbsolute(Godot.ProjectSettings.GlobalizePath(ExportFolder));
        if (err != Godot.Error.Ok) throw new InvalidOperationException($"Cannot create {Godot.ProjectSettings.GlobalizePath(ExportFolder)}: {err}.");
        foreach (var info in BuiltInMaps.Maps)
        {
            string path = ExportFolder + "/" + info.Id + ".json";
            using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Write)
                ?? throw new InvalidOperationException($"Cannot write {Godot.ProjectSettings.GlobalizePath(path)}: {Godot.FileAccess.GetOpenError()}.");
            file.StoreString(CityFile.ToJson(BuiltInMaps.Load(info.Id), info.Id));
            written.Add(Godot.ProjectSettings.GlobalizePath(path));
        }
        return written;
    }

    /// <summary>The default map (see <see cref="MapCatalogue.DefaultMapId"/>), the city the legacy MOCK start and the screens use.</summary>
    public static CityMap City => Maps.Load(Maps.DefaultMapId);

    // ---- Characters (MOCK) ----
    // Names and skill levels below are placeholders from the mockups. A character's mission status is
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
        /// <summary>Monthly wage: 20 + 5 per level past 1, computed from the current level (Core WagePolicy), after the guild's wages perks (South Shore).</summary>
        public int MonthlyWage => Guild.WageOf(Member);
    }

    // ---- Character names and portraits (MOCK) ----
    // Owner (2026-12-28): "Each character will get a random portrait and name when created." The generator
    // is AdventurersGuild.Core.CharacterGenerator; the name lists are MOCK data in the file below.

    /// <summary>MOCK: where the first name and surname lists live.</summary>
    public const string NamesFile = "res://data/mock_character_names.json";

    /// <summary>Gender of each portrait (owner-correctable data; decides which first-name list a character draws from).</summary>
    public const string PortraitGenderFile = "res://data/portrait_gender.json";

    /// <summary>Number of portraits in game/assets/portraits (portrait_01.png ... portrait_54.png).</summary>
    public const int PortraitCount = 54;

    /// <summary>MOCK seed for the starting roster's names and portraits.</summary>
    public const int RosterSeed = 2813;

    /// <summary>MOCK first names and surnames, read from <see cref="NamesFile"/>. Declared before the roster and hires that use it.</summary>
    public static readonly CharacterNamePool NamePool = CharacterNamePool.FromJson(
        Godot.FileAccess.GetFileAsString(NamesFile), Godot.FileAccess.GetFileAsString(PortraitGenderFile));

    static GuildState MakeGuild()
    {
        var rng = new Random(RosterSeed);
        var takenPortraits = new List<int>();
        var takenNames = new List<string>();
        GuildMember Mk(string id, AbilityScores scores, CharacterProgression progress)
        {
            var who = CharacterGenerator.Create(rng, NamePool, PortraitCount, takenPortraits, takenNames);
            takenPortraits.Add(who.PortraitId);
            takenNames.Add(who.Name);
            return new GuildMember(id, who.Name, who.PortraitId, scores, progress);
        }
        var roster = new List<GuildMember>
        {
            Mk("mira", new(8, 17, 10, 11, 13, 14),
                new(3, 6, 4, 1, 1, new Dictionary<string, int> { ["Thievery"] = 3, ["Stealth"] = 2 })),
            Mk("doran", new(11, 16, 11, 12, 11, 9),
                new(2, 2, 1, 0, 0, new Dictionary<string, int> { ["Thievery"] = 1, ["Lockpicking"] = 3, ["Stealth"] = 2 })),
            Mk("brakk", new(17, 10, 16, 10, 9, 7),
                new(1, 0, 0, 0, 0, new Dictionary<string, int> { ["Intimidation"] = 3, ["Combat: Melee Weapons"] = 2 })),
            Mk("sela", new(9, 15, 10, 12, 11, 11),
                new(1, 1, 0, 0, 0, new Dictionary<string, int> { ["Lockpicking"] = 2, ["Stealth"] = 2 })),
            Mk("pim", new(7, 10, 12, 15, 13, 16),
                new(2, 3, 2, 1, 1, new Dictionary<string, int> { ["Thievery"] = 1, ["Magic Items"] = 2, ["Persuasion"] = 3 })),
            Mk("jory", new(9, 15, 8, 10, 12, 11),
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

    /// <summary>
    /// Set by the New Game settings screen's Start to the full settings of the game about to start (takes precedence over
    /// <see cref="PendingSeed"/>); taken and cleared by <c>MissionPlay.Begin</c>.
    /// </summary>
    public static NewGameSettings? PendingSettings { get; set; }

    /// <summary>A fresh seed from the system clock (owner: New Game creates random conditions; docs/features/new-game.md).</summary>
    public static int FreshSeed() => (int)((DateTime.UtcNow.Ticks ^ (DateTime.UtcNow.Ticks >> 32)) & int.MaxValue);

    /// <summary>
    /// Starts a generated game: builds the world from <paramref name="seed"/> (<see cref="NewGameGenerator"/>), makes the world's player
    /// guild the live <see cref="Guild"/> (four level 1 characters, 1,240 MOCK gold) and the generated candidates the hire list.
    /// </summary>
    public static NewGame StartGenerated(int seed) => StartGenerated(DefaultSettings(seed));

    /// <summary>Starts a generated game from these New Game settings (the settings screen card will call this).</summary>
    public static NewGame StartGenerated(NewGameSettings settings)
    {
        var game = GenerateWorld(settings);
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
    public const string StartMissionDistrictId = "pearl";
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

    /// <summary>MOCK names, skills and ranges the generator draws from.</summary>
    public static readonly HirePool HirePool = new(
        Names: NamePool,
        Skills: SkillCatalogue.Default.Skills.Select(s => s.Name).ToArray(),
        StatMin: 7, StatMax: 17,
        SkillCountMin: 1, SkillCountMax: 3,
        SkillLevelMin: 1, SkillLevelMax: 3,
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

    /// <summary>
    /// Month end: replaces the hire list with the new month's candidates (Core <see cref="MonthlyHires"/>): three base candidates plus
    /// the district extras (the Slums' 2 when controlled), tagged with the district label. Candidates not hired last month are gone.
    /// </summary>
    public static void RegenerateHires(MonthEndResult month) =>
        Hires = MonthlyHires.Generate(month, HireSeed, HirePool, Guild, BaseHireSource)
            .Select((c, i) => new MockHire($"hire{month.Year}_{month.Month}_{i}", c)).ToList();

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
    /// The non-player-chosen inputs of <see cref="NewGameGenerator"/>: the maps, the MOCK guilds (the player, then up to five rivals),
    /// the MOCK name, stat and skill pools and MOCK starting control. The player's choices (enemy count, map, gold, recruits,
    /// seed) are <see cref="NewGameSettings"/>. Holdings: the player's only holding is the headquarters (no storehouses; the owner
    /// said they can come later).
    /// </summary>
    public static NewGameContent NewGameContent => new(
        Maps, WorldSettings, Guilds, HirePool, StartingControl,
        NewGameExtraHireCount, ExtraHireSource, BaseHireSource);

    /// <summary>The default New Game choices (3 enemies, the default map, 160 gold, 2 recruits) with this seed.</summary>
    public static NewGameSettings DefaultSettings(int seed) => NewGameSettings.Default(NewGameContent, seed);

    /// <summary>
    /// MOCK: extra candidates at a New Game. None: the MOCK extra stood for a controlled Slums area, and a new guild holds one random
    /// district, so a fresh game offers the three base candidates (card: "Hires: three fresh candidates").
    /// </summary>
    public const int NewGameExtraHireCount = 0;

    /// <summary>Generates a world for a seed (see <see cref="NewGameGenerator"/>).</summary>
    public static NewGame GenerateWorld(int seed) => GenerateWorld(DefaultSettings(seed));

    /// <summary>Generates a world for these New Game settings.</summary>
    public static NewGame GenerateWorld(NewGameSettings settings) => new NewGameGenerator(settings, NewGameContent).Generate();

    /// <summary>Generates the world for a seed around a live player guild (the legacy MOCK start: its six MOCK characters are the player's guild in the world).</summary>
    public static NewGame GenerateWorld(int seed, GuildState playerGuild) => new NewGameGenerator(LegacySettings(seed), NewGameContent).Generate(playerGuild);

    /// <summary>
    /// The settings of the legacy MOCK start (no New Game chosen: tests and a scene run from the editor): 4 recruits and 1,240 gold, what the New Game defaults were before 2027-01-01, so the
    /// rivals of the legacy world and the screens built on it are unchanged by the new New Game defaults (2 recruits, 160 gold).
    /// </summary>
    public static NewGameSettings LegacySettings(int seed) => DefaultSettings(seed) with { StartingGold = Gold, StartingRecruits = 4 };
}
