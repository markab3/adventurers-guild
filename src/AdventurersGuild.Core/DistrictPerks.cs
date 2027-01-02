using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>The perk kinds built so far (card "Perk engine A", docs/features/district-rewards.md).</summary>
public static class PerkKinds
{
    public const string ChanceBonus = "chanceBonus";
    public const string FailureScoreBonus = "failureScoreBonus";
    public const string PayoutScale = "payoutScale";
    public const string ControlGainBonus = "controlGainBonus";
    public const string XpScale = "xpScale";
    public const string SafehouseBonus = "safehouseBonus";

    public static readonly IReadOnlyList<string> All = new[] { ChanceBonus, FailureScoreBonus, PayoutScale, ControlGainBonus, XpScale, SafehouseBonus };
}

/// <summary>
/// One typed perk. <see cref="Value"/> is the amount of chanceBonus, failureScoreBonus, controlGainBonus and safehouseBonus, the factor of
/// payoutScale and the percent of xpScale. <see cref="Missions"/> null means any mission. <see cref="Percent"/> (controlGainBonus only) reads
/// <see cref="Value"/> as a percent of the control gained instead of points. <see cref="Path"/> locates the perk in the file for error messages.
/// </summary>
public sealed record PerkDef(string Kind, IReadOnlyList<string>? Missions, string Where, IReadOnlyList<string> DistrictTypes,
    IReadOnlyList<string> Districts, decimal Value, bool Percent = false, string Path = "");

/// <summary>The perks of one district: they belong to whoever HOLDS it.</summary>
public sealed record PerkEntry(string DistrictId, string Label, IReadOnlyList<PerkDef> Perks);

/// <summary>A perk that applied, for the UI: <see cref="Text"/> is the display line ("Perk: Artisans District +10").</summary>
public sealed record PerkEffect(string Kind, string DistrictId, string Label, decimal Value, string Text, bool Percent = false);

/// <summary>What a perk file is checked against at load. A null set skips that check.</summary>
public sealed record PerkValidation(IEnumerable<string>? DistrictIds = null, IEnumerable<string>? MissionIds = null, IEnumerable<string>? DistrictTypes = null);

/// <summary>
/// The district perks (card "Perk engine A"). DATA, not code: <c>game/data/district_perks.json</c> (embedded). A perk belongs to the district
/// HELD (<see cref="WorldState.HolderOf"/>: control at or above the threshold and the highest there): it is evaluated at mission resolution for the
/// acting guild from the CURRENT control, player or rival, never stored, so it stops the moment control is lost. Same kind adds (chance, failure
/// score, flat control), scales multiply (payout, XP, percent control gain). Every number is MOCK, chosen, owner may change.
/// </summary>
public sealed class DistrictPerkTable
{
    public const string ResourceName = "AdventurersGuild.Core.district_perks.json";

    static readonly string[] ChanceWheres = { "anywhere", "thisDistrict", "districtTypes", "districts" };
    static readonly string[] ControlWheres = { "anywhere", "thisDistrict", "neighbours", "districtTypes", "districts" };
    static readonly string[] FailureWheres = { "thisDistrict", "thisAndNeighbours", "types", "anywhere" };
    static readonly string[] XpWheres = { "charactersAtDistrict", "anywhere" };

    public DistrictPerkTable(IEnumerable<PerkEntry> entries)
    {
        Entries = entries.ToList();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < Entries.Count; i++)
            if (!seen.Add(Entries[i].DistrictId)) throw new FormatException($"entries[{i}].districtId: duplicate entry for district '{Entries[i].DistrictId}'.");
    }

    public IReadOnlyList<PerkEntry> Entries { get; }

    /// <summary>The entry of a district, or null.</summary>
    public PerkEntry? For(string districtId) => Entries.FirstOrDefault(e => e.DistrictId == districtId);

    /// <summary>A table with no perks: for tests of mission rules that do not care about perks.</summary>
    public static DistrictPerkTable None { get; } = new(Array.Empty<PerkEntry>());

    static readonly Lazy<DistrictPerkTable> _default = new(() =>
    {
        using var stream = typeof(DistrictPerkTable).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing.");
        using var reader = new System.IO.StreamReader(stream);
        // District ids are checked against the map in use (PerkValidation with the map's ids); mission ids and types are known here.
        return FromJson(reader.ReadToEnd(), new PerkValidation(null, MissionCatalogue.Default.Missions.Select(m => m.Id), DistrictTypeCatalogue.Default.Types.Select(t => t.Id)));
    });

    /// <summary>The table from the embedded <c>district_perks.json</c>.</summary>
    public static DistrictPerkTable Default => _default.Value;

    // ---- loading and validation ----

    /// <summary>
    /// Reads <c>{"entries": [{"districtId": "...", "label": "...", "perks": [{"kind": "chanceBonus", "missions": ["burglary"] | "any", "where": "anywhere", "amount": 10}]}]}</c>.
    /// Throws <see cref="FormatException"/> naming the path of the fault (<c>entries[3].perks[0].missions[1]: unknown mission 'x'</c>) for an unknown
    /// kind, an unknown or misplaced "where", a missing or wrong-typed number, an unknown mission, district or district type (when the
    /// <paramref name="validation"/> lists them), or a duplicate district entry.
    /// </summary>
    public static DistrictPerkTable FromJson(string json, PerkValidation? validation = null)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("entries", out var arr) || arr.ValueKind != JsonValueKind.Array)
            throw new FormatException("entries: missing array 'entries'.");
        var districts = validation?.DistrictIds?.ToHashSet(StringComparer.Ordinal);
        var missions = validation?.MissionIds?.ToHashSet(StringComparer.Ordinal);
        var types = validation?.DistrictTypes?.ToHashSet(StringComparer.Ordinal);
        var list = new List<PerkEntry>();
        int i = 0;
        foreach (var e in arr.EnumerateArray())
        {
            string path = $"entries[{i}]";
            string id = Str(e, "districtId", path);
            if (districts != null && !districts.Contains(id)) throw new FormatException($"{path}.districtId: unknown district '{id}'.");
            string label = e.TryGetProperty("label", out var l) && l.ValueKind == JsonValueKind.String && l.GetString() is { Length: > 0 } s ? s : id;
            if (!e.TryGetProperty("perks", out var perks) || perks.ValueKind != JsonValueKind.Array) throw new FormatException($"{path}.perks: missing array.");
            var defs = new List<PerkDef>();
            int j = 0;
            foreach (var p in perks.EnumerateArray())
                defs.Add(ReadPerk(p, $"{path}.perks[{j++}]", districts, missions, types));
            list.Add(new PerkEntry(id, label, defs));
            i++;
        }
        return new DistrictPerkTable(list);
    }

    static PerkDef ReadPerk(JsonElement p, string path, HashSet<string>? districts, HashSet<string>? missions, HashSet<string>? types)
    {
        string kind = Str(p, "kind", path);
        if (!PerkKinds.All.Contains(kind)) throw new FormatException($"{path}.kind: unknown perk kind '{kind}'.");
        string[] wheres = kind switch
        {
            PerkKinds.ChanceBonus or PerkKinds.PayoutScale => ChanceWheres,
            PerkKinds.ControlGainBonus => ControlWheres,
            PerkKinds.FailureScoreBonus => FailureWheres,
            PerkKinds.XpScale => XpWheres,
            _ => new[] { "thisDistrict" },
        };
        string where = kind == PerkKinds.SafehouseBonus ? "thisDistrict" : Str(p, "where", path);
        if (!wheres.Contains(where))
        {
            string allowed = string.Join(", ", wheres);
            throw new FormatException($"{path}.where: '{where}' is not allowed for {kind} (use {allowed}).");
        }

        IReadOnlyList<string>? missionIds = null;
        bool namesMissions = kind is PerkKinds.ChanceBonus or PerkKinds.PayoutScale or PerkKinds.ControlGainBonus;
        if (namesMissions)
        {
            if (!p.TryGetProperty("missions", out var m)) throw new FormatException($"{path}.missions: missing (a list of mission ids or \"any\").");
            if (m.ValueKind == JsonValueKind.String && m.GetString() == "any") missionIds = null;
            else if (m.ValueKind == JsonValueKind.Array)
            {
                var ids = new List<string>();
                int k = 0;
                foreach (var x in m.EnumerateArray())
                {
                    string mid = x.ValueKind == JsonValueKind.String ? x.GetString() ?? "" : "";
                    if (mid.Length == 0) throw new FormatException($"{path}.missions[{k}]: must be a mission id.");
                    if (missions != null && !missions.Contains(mid)) throw new FormatException($"{path}.missions[{k}]: unknown mission '{mid}'.");
                    ids.Add(mid);
                    k++;
                }
                if (ids.Count == 0) throw new FormatException($"{path}.missions: an empty list (use \"any\" for every mission).");
                missionIds = ids;
            }
            else throw new FormatException($"{path}.missions: must be a list of mission ids or \"any\".");
        }

        var typeList = List(p, "districtTypes", path);
        var districtList = List(p, "districts", path);
        if ((where is "districtTypes" or "types") && typeList.Count == 0) throw new FormatException($"{path}.districtTypes: needed for where '{where}'.");
        if (where == "districts" && districtList.Count == 0) throw new FormatException($"{path}.districts: needed for where 'districts'.");
        for (int k = 0; k < typeList.Count; k++)
            if (types != null && !types.Contains(typeList[k])) throw new FormatException($"{path}.districtTypes[{k}]: unknown district type '{typeList[k]}'.");
        for (int k = 0; k < districtList.Count; k++)
            if (districts != null && !districts.Contains(districtList[k])) throw new FormatException($"{path}.districts[{k}]: unknown district '{districtList[k]}'.");

        string field = kind switch { PerkKinds.PayoutScale => "factor", PerkKinds.XpScale => "percent", _ => "amount" };
        decimal value = Num(p, field, path);
        bool percent = false;
        if (kind == PerkKinds.ControlGainBonus && p.TryGetProperty("unit", out var u))
        {
            string unit = u.ValueKind == JsonValueKind.String ? u.GetString() ?? "" : "";
            if (unit is not ("points" or "percent")) throw new FormatException($"{path}.unit: must be \"points\" or \"percent\".");
            percent = unit == "percent";
        }
        if (kind == PerkKinds.PayoutScale && value <= 0) throw new FormatException($"{path}.factor: must be above 0.");
        if (kind != PerkKinds.PayoutScale && value < 0) throw new FormatException($"{path}.{field}: must not be negative.");
        return new PerkDef(kind, missionIds, where, typeList, districtList, value, percent, path);
    }

    static string Str(JsonElement e, string name, string path)
    {
        if (!e.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(v.GetString()))
            throw new FormatException($"{path}.{name}: missing or not a string.");
        return v.GetString()!;
    }

    static decimal Num(JsonElement e, string name, string path)
    {
        if (!e.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.Number || !v.TryGetDecimal(out var n))
            throw new FormatException($"{path}.{name}: missing or not a number.");
        return n;
    }

    static IReadOnlyList<string> List(JsonElement e, string name, string path)
    {
        if (!e.TryGetProperty(name, out var v)) return Array.Empty<string>();
        if (v.ValueKind != JsonValueKind.Array) throw new FormatException($"{path}.{name}: must be a list of strings.");
        var list = new List<string>();
        foreach (var x in v.EnumerateArray())
        {
            if (x.ValueKind != JsonValueKind.String) throw new FormatException($"{path}.{name}: must be a list of strings.");
            list.Add(x.GetString() ?? "");
        }
        return list;
    }

    // ---- evaluation (at mission resolution, from the current control) ----

    /// <summary>The entries the guild holds right now: the district exists on the map and <see cref="WorldState.HolderOf"/> is this guild.</summary>
    public IEnumerable<PerkEntry> Held(WorldState? world, string? guildId)
    {
        if (world == null || guildId == null) yield break;
        foreach (var e in Entries)
            if (world.Map.Find(e.DistrictId) != null && world.HolderOf(e.DistrictId)?.Id == guildId) yield return e;
    }

    static bool NamesMission(PerkDef p, string missionId) => p.Missions == null || p.Missions.Contains(missionId, StringComparer.Ordinal);

    static bool InScope(PerkDef p, PerkEntry e, CityMap map, MissionDistrict d) => p.Where switch
    {
        "anywhere" => true,
        "thisDistrict" => d.Id == e.DistrictId,
        "neighbours" => map.Neighbours(e.DistrictId).Contains(d.Id, StringComparer.Ordinal),
        "thisAndNeighbours" => d.Id == e.DistrictId || map.Neighbours(e.DistrictId).Contains(d.Id, StringComparer.Ordinal),
        "districtTypes" or "types" => p.DistrictTypes.Contains(d.Type, StringComparer.Ordinal),
        "districts" => p.Districts.Contains(d.Id, StringComparer.Ordinal),
        _ => false,
    };

    static string Fmt(decimal v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    IEnumerable<(PerkEntry entry, PerkDef perk)> Applying(WorldState? world, string? guildId, string kind, string? missionId, MissionDistrict d)
    {
        if (world == null) yield break;
        foreach (var e in Held(world, guildId))
            foreach (var p in e.Perks)
                if (p.Kind == kind && (missionId == null || NamesMission(p, missionId)) && InScope(p, e, world.Map, d))
                    yield return (e, p);
    }

    /// <summary>The chanceBonus perks that apply to <paramref name="missionId"/> run by the guild in <paramref name="district"/>, in table order. Text: "Perk: Artisans District +10".</summary>
    public IReadOnlyList<PerkEffect> ChanceEffects(WorldState? world, string? guildId, string missionId, MissionDistrict district) =>
        Applying(world, guildId, PerkKinds.ChanceBonus, missionId, district)
            .Select(x => new PerkEffect(x.perk.Kind, x.entry.DistrictId, x.entry.Label, x.perk.Value, $"Perk: {x.entry.Label} +{Fmt(x.perk.Value)}")).ToList();

    /// <summary>The failureScoreBonus perks that apply to a mission run in <paramref name="district"/> (the mission does not matter).</summary>
    public IReadOnlyList<PerkEffect> FailureEffects(WorldState? world, string? guildId, MissionDistrict district) =>
        Applying(world, guildId, PerkKinds.FailureScoreBonus, null, district)
            .Select(x => new PerkEffect(x.perk.Kind, x.entry.DistrictId, x.entry.Label, x.perk.Value, $"Perk: {x.entry.Label} +{Fmt(x.perk.Value)}")).ToList();

    /// <summary>The payoutScale perks that apply: each multiplies the reward gold (with the district type multiplier). Text: "Perk: Moonstone x2".</summary>
    public IReadOnlyList<PerkEffect> PayoutEffects(WorldState? world, string? guildId, string missionId, MissionDistrict district) =>
        Applying(world, guildId, PerkKinds.PayoutScale, missionId, district)
            .Select(x => new PerkEffect(x.perk.Kind, x.entry.DistrictId, x.entry.Label, x.perk.Value, $"Perk: {x.entry.Label} x{Fmt(x.perk.Value)}")).ToList();

    /// <summary>The controlGainBonus perks that apply. Text: "Perk: Citadel +5" (points) or "Perk: Bridge +50%" (percent).</summary>
    public IReadOnlyList<PerkEffect> ControlEffects(WorldState? world, string? guildId, string missionId, MissionDistrict district) =>
        Applying(world, guildId, PerkKinds.ControlGainBonus, missionId, district)
            .Select(x => new PerkEffect(x.perk.Kind, x.entry.DistrictId, x.entry.Label, x.perk.Value,
                $"Perk: {x.entry.Label} +{Fmt(x.perk.Value)}{(x.perk.Percent ? "%" : "")}", x.perk.Percent)).ToList();

    /// <summary>
    /// The xpScale perks that apply to one character: "anywhere" to every character, "charactersAtDistrict" to a character whose location is the
    /// perk's district. Text: "Perk: Big Hill +25% XP".
    /// </summary>
    public IReadOnlyList<PerkEffect> XpEffects(WorldState? world, string? guildId, string? characterLocationId)
    {
        var list = new List<PerkEffect>();
        foreach (var e in Held(world, guildId))
            foreach (var p in e.Perks)
                if (p.Kind == PerkKinds.XpScale && (p.Where == "anywhere" || (p.Where == "charactersAtDistrict" && characterLocationId == e.DistrictId)))
                    list.Add(new PerkEffect(p.Kind, e.DistrictId, e.Label, p.Value, $"Perk: {e.Label} +{Fmt(p.Value)}% XP"));
        return list;
    }

    /// <summary>
    /// The Safehouse bonus for a mission in <paramref name="districtId"/>: the largest safehouseBonus amount among the held entries whose
    /// perk district IS that district ("Safehouses in the perk's district"), or null when none applies (the default +20 stays).
    /// </summary>
    public PerkEffect? SafehouseEffect(WorldState? world, string? guildId, string districtId)
    {
        PerkEffect? best = null;
        foreach (var e in Held(world, guildId))
            if (e.DistrictId == districtId)
                foreach (var p in e.Perks.Where(p => p.Kind == PerkKinds.SafehouseBonus))
                    if (best == null || p.Value > best.Value)
                        best = new PerkEffect(p.Kind, e.DistrictId, e.Label, p.Value, $"Perk: {e.Label} Safehouse +{Fmt(p.Value)}");
        return best;
    }

    // ---- combining ----

    /// <summary>Sum of the values (chance, failure score): the same kind adds.</summary>
    public static int Sum(IEnumerable<PerkEffect> effects) => (int)effects.Sum(e => e.Value);

    /// <summary>Product of the payout factors: scales multiply.</summary>
    public static decimal PayoutFactor(IEnumerable<PerkEffect> effects) => effects.Aggregate(1m, (a, e) => a * e.Value);

    /// <summary>Product of (1 + percent / 100) over the XP perks: scales multiply.</summary>
    public static decimal XpFactor(IEnumerable<PerkEffect> effects) => effects.Aggregate(1m, (a, e) => a * (1m + e.Value / 100m));

    /// <summary>
    /// The control a mission gains: (<paramref name="baseGain"/> + the flat point perks) x the product of the percent perks, rounded DOWN to whole
    /// control (chosen: Patrol 5 with Bridge +50% gives 7). A gain of 0 stays 0 (a perk adds nothing to a mission that gives no control).
    /// </summary>
    public static int ControlGain(int baseGain, IEnumerable<PerkEffect> effects)
    {
        if (baseGain <= 0) return Math.Max(0, baseGain);
        var list = effects.ToList();
        decimal flat = baseGain + list.Where(e => !e.Percent).Sum(e => e.Value);
        decimal scale = list.Where(e => e.Percent).Aggregate(1m, (a, e) => a * (1m + e.Value / 100m));
        return (int)Math.Floor(flat * scale);
    }
}
