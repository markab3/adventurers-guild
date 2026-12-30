using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>Gold one held district yields at a month end: the district id, its display name and the amount.</summary>
public sealed record DistrictIncome(string DistrictId, string Label, int Gold);

/// <summary>
/// The monthly gold income of a district, by district type with per-district overrides. DATA, not code:
/// <c>Data/district_income.json</c> (embedded). Owner statements 2026-12-29: "money for the market", "if you hold the docks you get
/// 30 gold a month"; every other amount is MOCK (chosen 2026-12-30, owner may change). Paid at month end to EVERY guild that
/// holds the district (<see cref="WorldState.HolderOf"/>), the player and the rivals alike.
/// </summary>
public sealed class DistrictIncomeTable
{
    public const string ResourceName = "AdventurersGuild.Core.district_income.json";

    readonly Dictionary<string, int> _byType;
    readonly Dictionary<string, int> _byDistrict;

    /// <param name="knownTypes">When given, every one of these types must have an entry (a 0 is an entry); throws <see cref="FormatException"/> otherwise.</param>
    public DistrictIncomeTable(IReadOnlyDictionary<string, int> byType, IReadOnlyDictionary<string, int>? byDistrict = null,
        IEnumerable<string>? knownTypes = null)
    {
        ArgumentNullException.ThrowIfNull(byType);
        _byType = new Dictionary<string, int>(byType, StringComparer.Ordinal);
        _byDistrict = new Dictionary<string, int>(byDistrict ?? new Dictionary<string, int>(), StringComparer.Ordinal);
        foreach (var (k, v) in _byType.Concat(_byDistrict))
            if (v < 0) throw new FormatException($"Income for '{k}' must not be negative.");
        if (knownTypes != null)
            foreach (var t in knownTypes)
                if (!_byType.ContainsKey(t)) throw new FormatException($"No income entry for district type '{t}' (use 0 for none).");
    }

    public IReadOnlyDictionary<string, int> ByType => _byType;
    public IReadOnlyDictionary<string, int> ByDistrict => _byDistrict;

    /// <summary>The income of a district: its override when it has one, else its type's entry (0 for an unlisted type).</summary>
    public int For(District district)
    {
        ArgumentNullException.ThrowIfNull(district);
        if (_byDistrict.TryGetValue(district.Id, out var o)) return o;
        return _byType.TryGetValue(district.DistrictType, out var t) ? t : 0;
    }

    /// <summary>Throws <see cref="FormatException"/> naming a district type of the map with no entry, or an override for a district the map lacks.</summary>
    public void ValidateFor(CityMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        foreach (var t in map.Districts.Select(d => d.DistrictType).Distinct())
            if (!_byType.ContainsKey(t)) throw new FormatException($"No income entry for district type '{t}' (use 0 for none).");
    }

    /// <summary>What a guild earns at a month end: one entry per district it holds with income above 0, in map order.</summary>
    public IReadOnlyList<DistrictIncome> EarnedBy(WorldState world, string guildId)
    {
        ArgumentNullException.ThrowIfNull(world);
        var list = new List<DistrictIncome>();
        foreach (var d in world.Districts)
        {
            int gold = For(d);
            if (gold > 0 && world.HolderOf(d.Id)?.Id == guildId) list.Add(new DistrictIncome(d.Id, d.Name, gold));
        }
        return list;
    }

    static readonly Lazy<DistrictIncomeTable> _default = new(() =>
    {
        using var stream = typeof(DistrictIncomeTable).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing.");
        using var reader = new System.IO.StreamReader(stream);
        return FromJson(reader.ReadToEnd(), DistrictTypeCatalogue.Default);
    });

    /// <summary>The table from the embedded <c>district_income.json</c>, validated against every legal district type.</summary>
    public static DistrictIncomeTable Default => _default.Value;

    /// <summary>Reads <c>{"byType": {"Market": 25, ...}, "byDistrict": {"pearl": 40}}</c> (byDistrict optional). With a catalogue, every type must have an entry.</summary>
    public static DistrictIncomeTable FromJson(string json, DistrictTypeCatalogue? catalogue = null)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (!root.TryGetProperty("byType", out var t) || t.ValueKind != JsonValueKind.Object) throw new FormatException("Missing object 'byType'.");
        var byType = Read(t);
        var byDistrict = root.TryGetProperty("byDistrict", out var d) && d.ValueKind == JsonValueKind.Object ? Read(d) : new Dictionary<string, int>();
        return new DistrictIncomeTable(byType, byDistrict, catalogue?.Types.Select(x => x.Id));
    }

    static Dictionary<string, int> Read(JsonElement obj)
    {
        var map = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var p in obj.EnumerateObject())
        {
            if (p.Value.ValueKind != JsonValueKind.Number || !p.Value.TryGetInt32(out var v)) throw new FormatException($"Income for '{p.Name}' must be a whole number.");
            map[p.Name] = v;
        }
        return map;
    }
}
