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

    public const int Gold = 1240;
    public const int WagesDue = 380;
    public const int InfamyPips = 3;
    public const int InfamyPipCount = 6;
    public const int Month = 4;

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

    // ---- Characters and mission teams (MOCK) ----
    // Names, roles, skill levels, injuries and team sizes below are placeholders from the mockups.
    // Only two eligibility rules are real (Pickpocket needs Thievery 1+, away or injured characters
    // are ineligible) and those live in AdventurersGuild.Core.MissionEligibility, not here.

    /// <summary>MOCK character with mutable status so Send can mark it Away. Not the game's character model.</summary>
    public sealed class Character
    {
        public required string Id { get; init; }
        public required string Name { get; init; }
        public required string Role { get; init; }
        /// <summary>Portrait id, 1..PortraitCount (game/assets/portraits/portrait_NN.png). Identity data, saved with the character.</summary>
        public required int PortraitId { get; init; }
        /// <summary>
        /// Level, mission counts, pending level-ups and skill levels (Core logic, docs/features/character-progression.md).
        /// MOCK starting values; replaced by a new instance when a mission is recorded or a level-up is saved.
        /// </summary>
        public CharacterProgression Progress { get; set; } = CharacterProgression.NewHire();
        /// <summary>Skill name to level (1..3); skills at level 0 are not listed. Read from <see cref="Progress"/>.</summary>
        public IReadOnlyDictionary<string, int> Skills => Progress.SkillLevels;
        /// <summary>MOCK ability scores.</summary>
        public AbilityScores Scores { get; init; } = new(10, 10, 10, 10, 10, 10);
        /// <summary>MOCK monthly wage.</summary>
        public int MonthlyWage { get; init; }
        public bool IsAway { get; set; }
        public string? AwayDetail { get; set; }
        public bool IsInjured { get; init; }
        public string? InjuryDetail { get; init; }

        public AgentState ToAgentState() => new(IsAway, AwayDetail, IsInjured, InjuryDetail, Skills);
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

    static List<Character> MakeCharacters()
    {
        var rng = new Random(RosterSeed);
        var takenPortraits = new List<int>();
        var takenNames = new List<string>();
        CharacterIdentity w;
        CharacterIdentity Next()
        {
            var id = CharacterGenerator.Create(rng, NamePool, PortraitCount, takenPortraits, takenNames);
            takenPortraits.Add(id.PortraitId);
            takenNames.Add(id.Name);
            return id;
        }
        return new List<Character>
    {
        new() { Id = "mira", Name = (w = Next()).Name, PortraitId = w.PortraitId, Role = "Pickpocket", Scores = new(8, 17, 10, 11, 13, 14), MonthlyWage = 60,
                Progress = new(3, 6, 4, 1, 1, new Dictionary<string, int> { ["Thievery"] = 3, ["Stealth"] = 2 }) },
        new() { Id = "doran", Name = (w = Next()).Name, PortraitId = w.PortraitId, Role = "Burglar", Scores = new(11, 16, 11, 12, 11, 9), MonthlyWage = 75,
                Progress = new(2, 2, 1, 0, 0, new Dictionary<string, int> { ["Thievery"] = 1, ["Lockpicking"] = 3, ["Stealth"] = 2 }) },
        new() { Id = "brakk", Name = (w = Next()).Name, PortraitId = w.PortraitId, Role = "Strong-arm", Scores = new(17, 10, 16, 10, 9, 7), MonthlyWage = 70,
                Progress = new(1, 0, 0, 0, 0, new Dictionary<string, int> { ["Intimidation"] = 3, ["Combat: Melee Weapons"] = 2 }) },
        new() { Id = "sela", Name = (w = Next()).Name, PortraitId = w.PortraitId, Role = "Burglar", Scores = new(9, 15, 10, 12, 11, 11), MonthlyWage = 80,
                Progress = new(1, 1, 0, 0, 0, new Dictionary<string, int> { ["Lockpicking"] = 2, ["Stealth"] = 2 }),
                IsAway = true, AwayDetail = "Burglary, Noble Qtr" },
        new() { Id = "pim", Name = (w = Next()).Name, PortraitId = w.PortraitId, Role = "Fence", Scores = new(7, 10, 12, 15, 13, 16), MonthlyWage = 55,
                Progress = new(2, 3, 2, 1, 0, new Dictionary<string, int> { ["Thievery"] = 1, ["Magic Items"] = 2, ["Persuasion"] = 3 }) },
        new() { Id = "jory", Name = (w = Next()).Name, PortraitId = w.PortraitId, Role = "Pickpocket", Scores = new(9, 15, 8, 10, 12, 11), MonthlyWage = 40,
                Progress = new(1, 1, 0, 0, 0, new Dictionary<string, int> { ["Thievery"] = 2 }),
                IsInjured = true, InjuryDetail = "recovers next month" },
        };
    }

    /// <summary>MOCK roster, in mockup order. Send mutates it (see <see cref="SendAway"/>).</summary>
    public static List<Character> Characters { get; private set; } = MakeCharacters();

    /// <summary>Restores the initial MOCK roster (used by tests).</summary>
    public static void ResetCharacters()
    {
        Characters = MakeCharacters();
        ResetHires();
    }

    /// <summary>
    /// MOCK Send: marks the character Away. No mission is resolved; there is no outcome, duration or reward
    /// (undecided by the owner).
    /// </summary>
    public static void SendAway(string characterId, string mission, string districtName)
    {
        var c = Characters.FirstOrDefault(x => x.Id == characterId);
        if (c == null) return;
        c.IsAway = true;
        c.AwayDetail = $"{mission}, {districtName}";
    }

    static readonly TeamSize DefaultTeam = new(1, true);

    /// <summary>
    /// MOCK team size per mission. The owner only said some missions are single agent, others need a team and
    /// extras may be added to some; which is which is undecided. These picks are layout examples only.
    /// </summary>
    static readonly IReadOnlyDictionary<string, TeamSize> MissionTeams = new Dictionary<string, TeamSize>
    {
        ["Pickpocket"] = new(1, true),
        ["Gather Intel"] = new(1, false),
        ["Patrol"] = new(1, false),
        ["Bribe Guards"] = new(2, true),
        ["Root Out Enemy Holding"] = new(3, false),
        ["Fence Items"] = new(1, false),
    };

    /// <summary>MOCK team size for a mission name; a single agent with extras when the mission has no entry.</summary>
    public static TeamSize TeamFor(string mission) =>
        MissionTeams.TryGetValue(mission, out var t) ? t : DefaultTeam;

    /// <summary>
    /// MOCK: the skill shown on each character row for a mission. Which skills a mission uses is undecided
    /// except Pickpocket (see <see cref="MissionEligibility.SkillRequirement"/>).
    /// </summary>
    static readonly IReadOnlyDictionary<string, string> MissionSkills = new Dictionary<string, string>
    {
        ["Burglary"] = "Lockpicking",
        ["Shakedown"] = "Intimidation",
        ["Fence Items"] = "Persuasion",
    };

    /// <summary>Skill to show for a mission: the real owner-stated one, else a MOCK pick, else null.</summary>
    public static string? SkillToShow(string mission) =>
        MissionEligibility.SkillRequirement(mission)?.Skill
        ?? (MissionSkills.TryGetValue(mission, out var s) ? s : null);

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
    /// MOCK hire: moves the candidate into the MOCK roster. The fee is not taken from the gold shown in the
    /// status bar (no budget model exists yet) and no rule limits who may be hired.
    /// </summary>
    public static Character? Hire(string hireId)
    {
        var h = Hires.FirstOrDefault(x => x.Id == hireId);
        if (h == null) return null;
        Hires.Remove(h);
        var c = h.Candidate;
        var ch = new Character
        {
            Id = "hired_" + h.Id,
            Name = c.Name,
            Role = c.Role,
            PortraitId = c.PortraitId,
            Progress = CharacterProgression.NewHire(c.Skills),
            Scores = c.Scores,
            MonthlyWage = c.Wage,
        };
        Characters.Add(ch);
        return ch;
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
