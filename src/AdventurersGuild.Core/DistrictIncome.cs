using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>Gold one held district yields at a month end: the district id, its display name and the amount.</summary>
public sealed record DistrictIncome(string DistrictId, string Label, int Gold);

/// <summary>
/// The monthly gold a held district pays, by district type with per-district overrides. DATA, not code: <c>Data/district_income.json</c> (embedded).
/// Since the card "payout by district" (owner 2027-01-01: "Want to generally replace straight gold rewards for district control") the table holds
/// ONLY what the owner stated: "If you hold the docks you get 30 gold a month". The MOCK gold of every other district and the default reward (20 gold)
/// are gone: a district with no entry pays nothing, so a held district pays no gold just for being held. Paid at month end to EVERY guild that
/// holds the district (<see cref="WorldState.HolderOf"/>), the player and the rivals alike. Docs: docs/features/district-rewards.md.
/// </summary>
public sealed class DistrictIncomeTable
{
    public const string ResourceName = "AdventurersGuild.Core.district_income.json";

    readonly Dictionary<string, int> _byType;
    readonly Dictionary<string, int> _byDistrict;

    /// <param name="byType">Gold per district type (a type not listed pays 0). May be empty.</param>
    /// <param name="byDistrict">Gold per district id, overriding the type.</param>
    /// <param name="knownTypes">When given, every type in <paramref name="byType"/> must be one of these; throws <see cref="FormatException"/> otherwise.</param>
    public DistrictIncomeTable(IReadOnlyDictionary<string, int>? byType = null, IReadOnlyDictionary<string, int>? byDistrict = null, IEnumerable<string>? knownTypes = null)
    {
        _byType = new Dictionary<string, int>(byType ?? new Dictionary<string, int>(), StringComparer.Ordinal);
        _byDistrict = new Dictionary<string, int>(byDistrict ?? new Dictionary<string, int>(), StringComparer.Ordinal);
        foreach (var (k, v) in _byType.Concat(_byDistrict))
            if (v < 0) throw new FormatException($"Income for '{k}' must not be negative.");
        if (knownTypes != null)
        {
            var known = knownTypes.ToHashSet(StringComparer.Ordinal);
            foreach (var t in _byType.Keys)
                if (!known.Contains(t)) throw new FormatException($"Income lists the unknown district type '{t}'.");
        }
    }

    public IReadOnlyDictionary<string, int> ByType => _byType;
    public IReadOnlyDictionary<string, int> ByDistrict => _byDistrict;

    /// <summary>The monthly gold of a district: its override when it has one, else its type's entry, else 0 (no default reward).</summary>
    public int For(District district)
    {
        ArgumentNullException.ThrowIfNull(district);
        if (_byDistrict.TryGetValue(district.Id, out var o)) return o;
        return _byType.TryGetValue(district.DistrictType, out var t) ? t : 0;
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

    /// <summary>The table from the embedded <c>district_income.json</c> (Docks 30), validated against every legal district type.</summary>
    public static DistrictIncomeTable Default => _default.Value;

    /// <summary>Reads <c>{"byType": {"Docks": 30}, "byDistrict": {"pearl": 40}}</c> (both optional; an empty object or <c>{}</c> pays nothing). With a catalogue, a listed type must be legal.</summary>
    public static DistrictIncomeTable FromJson(string json, DistrictTypeCatalogue? catalogue = null)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object) throw new FormatException("The income file must be a JSON object.");
        var byType = root.TryGetProperty("byType", out var t) && t.ValueKind == JsonValueKind.Object ? Read(t) : new Dictionary<string, int>();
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
