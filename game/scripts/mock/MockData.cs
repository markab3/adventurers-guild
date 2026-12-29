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

    public enum Owner { Neutral, You, Rival, Unknown }

    public sealed record Rival(string Id, string Name, string Color);

    /// <summary>A mission row. Availability and requirement text are MOCK, not rules.</summary>
    public sealed record Mission(string Name, string Requirement, bool Locked);

    /// <param name="RivalId">Owner is Rival: which rival (last known information).</param>
    /// <param name="AgeMonth">Month the information was last obtained (rival districts only).</param>
    public sealed record DistrictState(
        Owner Owner, int Control, int Intel, string? RivalId, int? AgeMonth,
        string Bonus, bool IsHeadquarters, Mission[] Missions);

    public static readonly Rival[] Rivals =
    {
        new("crimson", "Crimson Hand", "c0392b"),
        new("serpent", "Silver Serpents", "3f9a52"),
        new("syndic", "Iron Syndicate", "3d78b8"),
    };

    public static Rival? FindRival(string? id) => Rivals.FirstOrDefault(r => r.Id == id);

    const string PlaceholderBonus = "(bonus by district type, TBD)";

    static Mission[] BasicMissions() => new[]
    {
        new Mission("Gather Intel", "No minimum", false),
        new Mission("Pickpocket", "No minimum", false),
    };

    /// <summary>MOCK state by district id (ids from game/data/mock_city_districts.json).</summary>
    public static readonly IReadOnlyDictionary<string, DistrictState> Districts =
        new Dictionary<string, DistrictState>
        {
            ["thieves_warren"] = new(Owner.You, 95, 5, null, null, "Your headquarters", true, new[]
            {
                new Mission("Patrol", "No minimum", false),
                new Mission("Fence Items", "Needs items in a storehouse", false),
            }),
            ["slums"] = new(Owner.You, 72, 4, null, null, "Recruitment opportunities each month", false, new[]
            {
                new Mission("Gather Intel", "No minimum", false),
                new Mission("Pickpocket", "No minimum", false),
                new Mission("Patrol", "No minimum", false),
                new Mission("Bribe Guards", "Needs Control 10+", false),
                new Mission("Root Out Enemy Holding", "Needs Intel 3+", false),
            }),
            ["warehouse_row"] = new(Owner.You, 58, 0, null, null, PlaceholderBonus, false, BasicMissions()),
            ["tanneries"] = new(Owner.You, 40, 0, null, null, PlaceholderBonus, false, BasicMissions()),
            ["market_square"] = new(Owner.You, 18, 2, null, null, "Money each month (amount TBD)", false, new[]
            {
                new Mission("Pickpocket", "No minimum", false),
                new Mission("Gather Intel", "No minimum", false),
                new Mission("Bribe Guards", "Needs Control 10+", false),
                new Mission("Shakedown", "Needs high Control (TBD)", true),
                new Mission("Blackmail", "Needs very high Intel (TBD)", true),
                new Mission("Patrol", "Needs Control 10+", false),
            }),
            ["docks"] = new(Owner.Rival, 0, 1, "crimson", 2, "Contraband items each month", false, new[]
            {
                new Mission("Gather Intel", "No minimum", false),
                new Mission("Make Contact with Supplier", "Needs Control 20+", true),
                new Mission("Smuggle Contraband", "Needs a supplier contact", true),
                new Mission("Tail Agent", "Needs Intel 2+", true),
            }),
            ["temple_district"] = new(Owner.Rival, 0, 0, "serpent", 3, PlaceholderBonus, false, BasicMissions()),
            ["museum_quarter"] = new(Owner.Rival, 0, 0, "syndic", 1, PlaceholderBonus, false, BasicMissions()),
            ["noble_quarter"] = new(Owner.Unknown, 0, 0, null, null, PlaceholderBonus, false, BasicMissions()),
            ["graveyard"] = new(Owner.Neutral, 0, 0, null, null, PlaceholderBonus, false, BasicMissions()),
            ["barracks"] = new(Owner.Neutral, 0, 0, null, null, PlaceholderBonus, false, BasicMissions()),
            // The larger map (2026-12-28): more MOCK states spread over the districts. Districts without
            // an entry are neutral (see StateFor).
            ["beggars_row"] = new(Owner.You, 33, 1, null, null, PlaceholderBonus, false, BasicMissions()),
            ["dyers_lane"] = new(Owner.You, 12, 0, null, null, PlaceholderBonus, false, BasicMissions()),
            ["shipyards"] = new(Owner.Rival, 0, 0, "crimson", 3, PlaceholderBonus, false, BasicMissions()),
            ["customs_quay"] = new(Owner.Rival, 0, 0, "crimson", 2, PlaceholderBonus, false, BasicMissions()),
            ["cathedral_close"] = new(Owner.Rival, 0, 0, "serpent", 4, PlaceholderBonus, false, BasicMissions()),
            ["fish_market"] = new(Owner.Rival, 0, 0, "serpent", 2, PlaceholderBonus, false, BasicMissions()),
            ["scholars_court"] = new(Owner.Rival, 0, 0, "syndic", 2, PlaceholderBonus, false, BasicMissions()),
            ["gilded_row"] = new(Owner.Rival, 0, 0, "syndic", 1, PlaceholderBonus, false, BasicMissions()),
            ["bathhouse_row"] = new(Owner.Rival, 0, 0, "syndic", 3, PlaceholderBonus, false, BasicMissions()),
            ["theatre_quarter"] = new(Owner.Unknown, 0, 0, null, null, PlaceholderBonus, false, BasicMissions()),
            ["old_wall_gate"] = new(Owner.Unknown, 0, 0, null, null, PlaceholderBonus, false, BasicMissions()),
        };

    /// <summary>MOCK state for an id, or a neutral placeholder when the id has no entry.</summary>
    public static DistrictState StateFor(string id) =>
        Districts.TryGetValue(id, out var s)
            ? s
            : new DistrictState(Owner.Neutral, 0, 0, null, null, PlaceholderBonus, false, BasicMissions());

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
    // src/AdventurersGuild.Core/Data/mock_missions.json (Core: MissionCatalogue). Which missions a district lists,
    // and whether they are locked, stays in this file (Districts above). Status (Busy, Wounded, Imprisoned) lives on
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

    // ---- Holdings (MOCK) ----

    /// <summary>MOCK building. Kind is "Headquarters" or "Storehouse". Slot counts are placeholders, not a capacity rule.</summary>
    public sealed record Building(string Id, string Kind, string Name, string District, int SlotsUsed, int SlotsTotal, IReadOnlyList<InventoryItem> Items);

    /// <summary>MOCK inventory line: item name and count.</summary>
    public sealed record InventoryItem(string Name, int Count);

    /// <summary>MOCK buildings: a headquarters and two storehouses, with placeholder inventories.</summary>
    public static readonly IReadOnlyList<Building> Buildings = new[]
    {
        new Building("hq", "Headquarters", "Thieves' Warren", "Thieves' Warren district", 0, 0, Array.Empty<InventoryItem>()),
        new Building("store_slums", "Storehouse", "Storehouse", "Slums", 14, 40, new[]
        {
            new InventoryItem("Pouch of coin", 5),
            new InventoryItem("Smuggled spirits (contraband)", 6),
            new InventoryItem("Lockpick set", 4),
            new InventoryItem("Silver candlesticks", 2),
            new InventoryItem("Forged writ", 1),
            new InventoryItem("Stolen ledger", 1),
        }),
        new Building("store_warehouse", "Storehouse", "Storehouse", "Warehouse Row", 3, 40, new[]
        {
            new InventoryItem("Crate of cloth", 3),
            new InventoryItem("Barrel of lamp oil", 2),
        }),
    };
}
