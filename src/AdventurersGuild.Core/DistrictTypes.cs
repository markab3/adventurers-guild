using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>One legal district type: its name (case sensitive, the value of a district's "type") and a short description.</summary>
public sealed record DistrictTypeInfo(string Id, string Description);

/// <summary>
/// The district types a city file may use. DATA, not code: <c>game/data/district_types.json</c> (embedded into Core at build time
/// so Core and its tests need no file path or Godot). The mission catalogue maps a type to the missions a district offers
/// (<see cref="MissionDef.AllowsDistrictType"/>); the mapping is documented in docs/city-files.md. Chosen, owner may change.
/// </summary>
public sealed class DistrictTypeCatalogue
{
    public const string ResourceName = "AdventurersGuild.Core.district_types.json";

    readonly HashSet<string> _ids;

    public DistrictTypeCatalogue(IEnumerable<DistrictTypeInfo> types)
    {
        Types = types.ToList();
        _ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var t in Types)
        {
            if (string.IsNullOrWhiteSpace(t.Id)) throw new FormatException("A district type has no id.");
            if (!_ids.Add(t.Id)) throw new FormatException($"Duplicate district type '{t.Id}'.");
        }
    }

    public IReadOnlyList<DistrictTypeInfo> Types { get; }

    /// <summary>True when the type is legal (exact, case sensitive match).</summary>
    public bool Contains(string? type) => type != null && _ids.Contains(type);

    static readonly Lazy<DistrictTypeCatalogue> _default = new(() =>
    {
        using var stream = typeof(DistrictTypeCatalogue).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing.");
        using var reader = new System.IO.StreamReader(stream);
        return FromJson(reader.ReadToEnd());
    });

    /// <summary>The catalogue from the embedded <c>district_types.json</c>.</summary>
    public static DistrictTypeCatalogue Default => _default.Value;

    /// <summary>Reads <c>{"types": [{"id": "Market", "description": "..."}, ...]}</c>.</summary>
    public static DistrictTypeCatalogue FromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("types", out var arr) || arr.ValueKind != JsonValueKind.Array)
            throw new FormatException("Missing array 'types'.");
        var list = new List<DistrictTypeInfo>();
        foreach (var e in arr.EnumerateArray())
        {
            string id = e.TryGetProperty("id", out var i) && i.ValueKind == JsonValueKind.String ? i.GetString() ?? "" : "";
            string desc = e.TryGetProperty("description", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() ?? "" : "";
            list.Add(new DistrictTypeInfo(id, desc));
        }
        return new DistrictTypeCatalogue(list);
    }
}
