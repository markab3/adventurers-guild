using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>
/// What controlling one district gives at each month end: <see cref="Gold"/> added to the guild's gold and
/// <see cref="ExtraRecruits"/> candidates added to the next hire list. <see cref="Label"/> is the display name used on the
/// month-end card and as the source tag of the extra candidates. <see cref="GrantIntel"/> with <see cref="RandomDistrict"/> is the
/// Traveller's Hearth kind (owner 2026-12-31: "Traveler's Hearth grants Intel in a random district every month"): at each month end the
/// holder's intel rises by <see cref="GrantIntel"/> in one random district (<see cref="DistrictRewardTable.GrantIntel"/>). On an earned
/// reward (the month-end card) <see cref="IntelDistrictName"/> names the district that got it.
/// </summary>
public sealed record DistrictReward(string DistrictId, string Label, int Gold, int ExtraRecruits,
    int GrantIntel = 0, bool RandomDistrict = false, string? IntelDistrictName = null);

/// <summary>
/// The per-district monthly reward table (recruits). DATA, not code: <c>Data/district_rewards.json</c> (embedded). Owner statements
/// (2026-12-29): the slums give 2 additional recruits per month, the docks 30 gold a month. No other district has an entry.
/// Control means the player holds the district (<see cref="WorldState.HolderOf"/>). The docks gold is in <see cref="DistrictIncomeTable"/> now.
/// </summary>
public sealed class DistrictRewardTable
{
    public const string ResourceName = "AdventurersGuild.Core.district_rewards.json";

    readonly Dictionary<string, DistrictReward> _byDistrict;

    public DistrictRewardTable(IEnumerable<DistrictReward> rewards)
    {
        Rewards = rewards.ToList();
        _byDistrict = new Dictionary<string, DistrictReward>(StringComparer.Ordinal);
        foreach (var r in Rewards)
        {
            if (string.IsNullOrWhiteSpace(r.DistrictId)) throw new FormatException("A reward has no districtId.");
            if (r.Gold < 0 || r.ExtraRecruits < 0 || r.GrantIntel < 0) throw new FormatException($"Reward for '{r.DistrictId}' is negative.");
            if (r.GrantIntel > 0 && !r.RandomDistrict) throw new FormatException($"Reward for '{r.DistrictId}' grants intel but not in a random district (set randomDistrict true: the only intel reward kind).");
            if (!_byDistrict.TryAdd(r.DistrictId, r)) throw new FormatException($"Duplicate reward for district '{r.DistrictId}'.");
        }
    }

    public IReadOnlyList<DistrictReward> Rewards { get; }

    public DistrictReward? For(string districtId) => _byDistrict.TryGetValue(districtId, out var r) ? r : null;

    static readonly Lazy<DistrictRewardTable> _default = new(() =>
    {
        using var stream = typeof(DistrictRewardTable).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing.");
        using var reader = new System.IO.StreamReader(stream);
        return FromJson(reader.ReadToEnd());
    });

    /// <summary>The table from the embedded <c>district_rewards.json</c>.</summary>
    public static DistrictRewardTable Default => _default.Value;

    /// <summary>Reads <c>{"rewards": [{"districtId": "...", "label": "...", "gold": 30, "extraRecruits": 2, "grantIntel": 1, "randomDistrict": true}, ...]}</c>; gold, extraRecruits and grantIntel default to 0, randomDistrict to false, label to the district id.</summary>
    public static DistrictRewardTable FromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("rewards", out var arr) || arr.ValueKind != JsonValueKind.Array)
            throw new FormatException("Missing array 'rewards'.");
        var list = new List<DistrictReward>();
        foreach (var e in arr.EnumerateArray())
        {
            string id = e.TryGetProperty("districtId", out var d) ? d.GetString() ?? "" : "";
            string label = e.TryGetProperty("label", out var l) ? l.GetString() ?? "" : "";
            int gold = e.TryGetProperty("gold", out var g) ? g.GetInt32() : 0;
            int recruits = e.TryGetProperty("extraRecruits", out var x) ? x.GetInt32() : 0;
            int intel = e.TryGetProperty("grantIntel", out var gi) ? gi.GetInt32() : 0;
            bool random = e.TryGetProperty("randomDistrict", out var rd) && rd.ValueKind == JsonValueKind.True;
            list.Add(new DistrictReward(id, label.Length == 0 ? id : label, gold, recruits, intel, random));
        }
        return new DistrictRewardTable(list);
    }

    /// <summary>
    /// The Traveller's Hearth kind (owner 2026-12-31): for every intel reward whose district <paramref name="guildId"/> holds, picks ONE district
    /// uniformly (<paramref name="rng"/>, seeded by the caller) among the districts where that guild's intel is below <see cref="WorldSettings.IntelMax"/>
    /// (any district, its own included, one it already has intel in too) and raises the guild's intel there through <see cref="WorldState.RaiseIntel(string,string,int,GameDate)"/>,
    /// the same call as Gather Intel (snapshot included). Nothing when every district is at the maximum. No notice is sent to any rival.
    /// Returns the earned rewards with <see cref="DistrictReward.IntelDistrictName"/> set, in table order.
    /// </summary>
    public IReadOnlyList<DistrictReward> GrantIntel(WorldState world, string guildId, Random rng)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(rng);
        var granted = new List<DistrictReward>();
        foreach (var r in Rewards.Where(r => r.GrantIntel > 0 && r.RandomDistrict))
        {
            if (world.Map.Find(r.DistrictId) == null || world.HolderOf(r.DistrictId)?.Id != guildId) continue;
            var open = world.Districts.Where(d => world.IntelOf(guildId, d.Id) < world.Settings.IntelMax).ToList();
            if (open.Count == 0) continue;
            var pick = open[rng.Next(open.Count)];
            world.RaiseIntel(guildId, pick.Id, r.GrantIntel, world.Today);
            granted.Add(r with { IntelDistrictName = pick.Name });
        }
        return granted;
    }

    /// <summary>The rewards the player earns at this month end: one per rewarded district where the player's control is at or above the threshold, in table order.</summary>
    public IReadOnlyList<DistrictReward> EarnedBy(WorldState world)
    {
        ArgumentNullException.ThrowIfNull(world);
        return Rewards.Where(r => world.Map.Find(r.DistrictId) != null
            && world.HolderOf(r.DistrictId)?.Id == world.Player.Id).ToList();
    }
}

/// <summary>
/// The hire list for the month that just began (owner, 2026-12-26: base is 3 randomized candidates, possibly more from areas
/// under your control): the three base candidates plus <see cref="MonthEndResult.ExtraRecruits"/> extras tagged with
/// <see cref="MonthEndResult.ExtraRecruitSource"/>. The seed is mixed with the month and year so each month differs and a
/// replay gives the same list.
/// </summary>
public static class MonthlyHires
{
    public static IReadOnlyList<HireCandidate> Generate(
        MonthEndResult month, int baseSeed, HirePool pool, GuildState guild, string baseSource = "City")
    {
        ArgumentNullException.ThrowIfNull(month);
        ArgumentNullException.ThrowIfNull(guild);
        int seed = unchecked(baseSeed * 31 + month.Year * 12 + month.Month);
        return HireGenerator.Generate(seed, pool, month.ExtraRecruits, month.ExtraRecruitSource ?? "Territory", baseSource,
            guild.Roster.Select(m => m.PortraitId), guild.Roster.Select(m => m.Name), month.PerkRecruits);
    }
}
