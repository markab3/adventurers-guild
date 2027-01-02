using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>A payout that grows with the acting guild's control: <c>rewardGold x (Base + PerControl x control)</c> for one mission in the listed districts.</summary>
public sealed record ControlPayout(string MissionId, IReadOnlyList<string> DistrictIds, decimal Base, decimal PerControl);

/// <summary>
/// The payout multiplier on a mission's reward gold (card "payout by district", docs/features/district-rewards.md). DATA, not code:
/// <c>game/data/payout_scale.json</c> (embedded). By district type with per-district overrides, plus the scale that grows with control
/// (Market's Shakedown). Applied at resolution to every guild, in the district where the mission was run, held or not:
/// <c>gold = floor(rewardGold x type scale x control scale)</c>. Every number is MOCK, chosen, owner may change.
/// </summary>
public sealed class PayoutScaleTable
{
    public const string ResourceName = "AdventurersGuild.Core.payout_scale.json";

    readonly Dictionary<string, decimal> _byType;
    readonly Dictionary<string, decimal> _byDistrict;

    public PayoutScaleTable(IReadOnlyDictionary<string, decimal>? byType = null, IReadOnlyDictionary<string, decimal>? byDistrict = null,
        IEnumerable<ControlPayout>? byControl = null, IEnumerable<string>? knownTypes = null)
    {
        _byType = new Dictionary<string, decimal>(byType ?? new Dictionary<string, decimal>(), StringComparer.Ordinal);
        _byDistrict = new Dictionary<string, decimal>(byDistrict ?? new Dictionary<string, decimal>(), StringComparer.Ordinal);
        ByControl = (byControl ?? Array.Empty<ControlPayout>()).ToList();
        foreach (var (k, v) in _byType.Concat(_byDistrict))
            if (v < 0) throw new FormatException($"Payout scale for '{k}' must not be negative.");
        foreach (var c in ByControl)
            if (c.Base < 0 || c.PerControl < 0 || string.IsNullOrWhiteSpace(c.MissionId) || c.DistrictIds.Count == 0)
                throw new FormatException($"Control payout for '{c.MissionId}' needs a mission, districts and non-negative numbers.");
        if (knownTypes != null)
        {
            var known = knownTypes.ToHashSet(StringComparer.Ordinal);
            foreach (var t in _byType.Keys)
                if (!known.Contains(t)) throw new FormatException($"Payout scale lists the unknown district type '{t}'.");
        }
    }

    public IReadOnlyDictionary<string, decimal> ByType => _byType;
    public IReadOnlyDictionary<string, decimal> ByDistrict => _byDistrict;
    public IReadOnlyList<ControlPayout> ByControl { get; }

    /// <summary>The type scale of a district: its override when it has one, else its type's entry, else 1 (a type not listed pays unchanged).</summary>
    public decimal TypeScale(string districtId, string districtType)
    {
        if (_byDistrict.TryGetValue(districtId, out var o)) return o;
        return _byType.TryGetValue(districtType, out var t) ? t : 1m;
    }

    /// <summary>The control scale of a mission in a district for a guild with <paramref name="control"/> there: 1 when no entry applies.</summary>
    public decimal ControlScale(string missionId, string districtId, int control)
    {
        decimal scale = 1m;
        foreach (var c in ByControl)
            if (c.MissionId == missionId && c.DistrictIds.Contains(districtId, StringComparer.Ordinal))
                scale *= c.Base + c.PerControl * control;
        return scale;
    }

    /// <summary>The gold a successful mission pays: <paramref name="rewardGold"/> x type scale x control scale x <paramref name="perkScale"/> (the held-district payoutScale perks multiplied), rounded down.</summary>
    public int Apply(int rewardGold, string missionId, string districtId, string districtType, int control, decimal perkScale = 1m)
    {
        if (rewardGold <= 0) return Math.Max(0, rewardGold);
        decimal gold = rewardGold * TypeScale(districtId, districtType) * ControlScale(missionId, districtId, control) * perkScale;
        return (int)Math.Floor(gold);
    }

    static readonly Lazy<PayoutScaleTable> _default = new(() =>
    {
        using var stream = typeof(PayoutScaleTable).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing.");
        using var reader = new System.IO.StreamReader(stream);
        return FromJson(reader.ReadToEnd(), DistrictTypeCatalogue.Default);
    });

    /// <summary>The table from the embedded <c>payout_scale.json</c>.</summary>
    public static PayoutScaleTable Default => _default.Value;

    /// <summary>A table that changes nothing (every scale 1): for tests of mission rewards that do not care about districts.</summary>
    public static PayoutScaleTable Neutral { get; } = new();

    /// <summary>Reads <c>{"byType": {"Noble": 2}, "byDistrict": {"pearl": 3}, "byControl": [{"missionId": "shakedown", "districtIds": ["market"], "base": 0.5, "perControl": 0.01}]}</c>; every part optional.</summary>
    public static PayoutScaleTable FromJson(string json, DistrictTypeCatalogue? catalogue = null)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object) throw new FormatException("The payout scale file must be a JSON object.");
        var byType = root.TryGetProperty("byType", out var t) && t.ValueKind == JsonValueKind.Object ? Read(t) : new Dictionary<string, decimal>();
        var byDistrict = root.TryGetProperty("byDistrict", out var d) && d.ValueKind == JsonValueKind.Object ? Read(d) : new Dictionary<string, decimal>();
        var control = new List<ControlPayout>();
        if (root.TryGetProperty("byControl", out var bc))
        {
            if (bc.ValueKind != JsonValueKind.Array) throw new FormatException("'byControl' must be an array.");
            foreach (var e in bc.EnumerateArray())
            {
                string mission = e.TryGetProperty("missionId", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString() ?? "" : "";
                var ids = e.TryGetProperty("districtIds", out var di) && di.ValueKind == JsonValueKind.Array
                    ? di.EnumerateArray().Select(x => x.GetString() ?? "").ToList() : new List<string>();
                control.Add(new ControlPayout(mission, ids, Number(e, "base"), Number(e, "perControl")));
            }
        }
        return new PayoutScaleTable(byType, byDistrict, control, catalogue?.Types.Select(x => x.Id));
    }

    static decimal Number(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.Number || !v.TryGetDecimal(out var n))
            throw new FormatException($"'{name}' must be a number.");
        return n;
    }

    static Dictionary<string, decimal> Read(JsonElement obj)
    {
        var map = new Dictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var p in obj.EnumerateObject())
        {
            if (p.Value.ValueKind != JsonValueKind.Number || !p.Value.TryGetDecimal(out var v)) throw new FormatException($"Payout scale for '{p.Name}' must be a number.");
            map[p.Name] = v;
        }
        return map;
    }
}
