using System;
using System.Collections.Generic;
using System.Linq;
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
        };

    /// <summary>MOCK state for an id, or a neutral placeholder when the id has no entry.</summary>
    public static DistrictState StateFor(string id) =>
        Districts.TryGetValue(id, out var s)
            ? s
            : new DistrictState(Owner.Neutral, 0, 0, null, null, PlaceholderBonus, false, BasicMissions());
}
