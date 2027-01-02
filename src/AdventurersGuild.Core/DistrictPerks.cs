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
    // Part B (card "Perk engine B"): costs, recovery, recruits and notices.
    public const string CostScale = "costScale";
    public const string RecoveryScale = "recoveryScale";
    public const string ExtraRecruits = "extraRecruits";
    public const string ExtraCandidates = "extraCandidates";
    public const string FreeNotices = "freeNotices";

    public static readonly IReadOnlyList<string> All = new[]
    {
        ChanceBonus, FailureScoreBonus, PayoutScale, ControlGainBonus, XpScale, SafehouseBonus,
        CostScale, RecoveryScale, ExtraRecruits, ExtraCandidates, FreeNotices,
    };
}

/// <summary>What a costScale perk scales (<c>"what"</c> in the file).</summary>
public static class CostKinds
{
    public const string EstablishStorehouse = "establishStorehouse";
    public const string EstablishSafehouse = "establishSafehouse";
    public const string LevelUpFee = "levelUpFee";
    public const string Wages = "wages";
    public static readonly IReadOnlyList<string> All = new[] { EstablishStorehouse, EstablishSafehouse, LevelUpFee, Wages };
}

/// <summary>The recovery statuses a recoveryScale perk scales (<c>"status"</c> in the file).</summary>
public static class RecoveryStatuses
{
    public const string Wounded = "wounded";
    public const string Imprisoned = "imprisoned";
    public static readonly IReadOnlyList<string> All = new[] { Wounded, Imprisoned };
}

/// <summary>The skill rule of an extraRecruits perk (<c>"skills"</c> in the file): one random legal skill, one random legal Combat skill, or two legal skills (the second skill at level 2).</summary>
public static class RecruitSkills
{
    public const string Any = "any";
    public const string Combat = "combat";
    public const string Second = "second";
    public static readonly IReadOnlyList<string> All = new[] { Any, Combat, Second };

    /// <summary>The skills the "combat" rule draws from: the catalogue names that start with this (owner: Combat: Melee Weapons or Combat: Ranged Weapons).</summary>
    public const string CombatPrefix = "Combat:";
}

/// <summary>
/// One extra candidate a held district adds to the monthly hire list: <see cref="Level"/> 1 (one skill) or 2 (with a second skill),
/// <see cref="Skills"/> one of <see cref="RecruitSkills"/>. <see cref="Label"/> is the district name the Hires screen marks it with.
/// </summary>
public sealed record PerkRecruit(string DistrictId, string Label, int Level, string Skills);

/// <summary>
/// One typed perk. <see cref="Value"/> is the amount of chanceBonus, failureScoreBonus, controlGainBonus and safehouseBonus, the factor of
/// payoutScale and the percent of xpScale; in part B the factor of costScale and recoveryScale (<see cref="Subject"/> is what is scaled: a cost kind or a
/// status) and the count of extraRecruits and extraCandidates (<see cref="Level"/> and <see cref="Skills"/> describe a recruit; freeNotices uses
/// <see cref="Level"/> and the district types). <see cref="Missions"/> null means any mission. <see cref="Percent"/> (controlGainBonus only) reads
/// <see cref="Value"/> as a percent of the control gained instead of points. <see cref="Path"/> locates the perk in the file for error messages.
/// </summary>
public sealed record PerkDef(string Kind, IReadOnlyList<string>? Missions, string Where, IReadOnlyList<string> DistrictTypes,
    IReadOnlyList<string> Districts, decimal Value, bool Percent = false, string Path = "",
    string? Subject = null, int Level = 0, string? Skills = null);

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
    static readonly string[] NoticeWheres = { "anywhere", "districtTypes" };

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
            PerkKinds.FreeNotices => NoticeWheres,
            _ => new[] { "thisDistrict" },
        };
        // These kinds have no "where": they apply to the holder wherever it acts.
        bool noWhere = kind is PerkKinds.SafehouseBonus or PerkKinds.CostScale or PerkKinds.RecoveryScale or PerkKinds.ExtraRecruits or PerkKinds.ExtraCandidates;
        string where = noWhere ? "thisDistrict" : Str(p, "where", path);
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

        if (kind is PerkKinds.CostScale or PerkKinds.RecoveryScale or PerkKinds.ExtraRecruits or PerkKinds.ExtraCandidates or PerkKinds.FreeNotices)
            return ReadPartB(p, kind, where, path, typeList, districtList);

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

    /// <summary>The part B kinds: costScale {what, factor}, recoveryScale {status, factor}, extraRecruits {count, level, skills}, extraCandidates {count}, freeNotices {level, where, districtTypes}.</summary>
    static PerkDef ReadPartB(JsonElement p, string kind, string where, string path, IReadOnlyList<string> typeList, IReadOnlyList<string> districtList)
    {
        static int Whole(JsonElement e, string name, string path, int min)
        {
            decimal n = Num(e, name, path);
            if (n != decimal.Truncate(n)) throw new FormatException($"{path}.{name}: must be a whole number.");
            if (n < min) throw new FormatException($"{path}.{name}: must be at least {min}.");
            return (int)n;
        }
        switch (kind)
        {
            case PerkKinds.CostScale:
            {
                string what = Str(p, "what", path);
                if (!CostKinds.All.Contains(what)) throw new FormatException($"{path}.what: unknown cost '{what}' (use {string.Join(", ", CostKinds.All)}).");
                decimal factor = Num(p, "factor", path);
                if (factor <= 0) throw new FormatException($"{path}.factor: must be above 0.");
                return new PerkDef(kind, null, where, typeList, districtList, factor, false, path, what);
            }
            case PerkKinds.RecoveryScale:
            {
                string status = Str(p, "status", path);
                if (!RecoveryStatuses.All.Contains(status)) throw new FormatException($"{path}.status: unknown status '{status}' (use {string.Join(", ", RecoveryStatuses.All)}).");
                decimal factor = Num(p, "factor", path);
                if (factor <= 0) throw new FormatException($"{path}.factor: must be above 0.");
                return new PerkDef(kind, null, where, typeList, districtList, factor, false, path, status);
            }
            case PerkKinds.ExtraRecruits:
            {
                int count = Whole(p, "count", path, 1);
                int level = Whole(p, "level", path, 1);
                string skills = Str(p, "skills", path);
                if (!RecruitSkills.All.Contains(skills)) throw new FormatException($"{path}.skills: unknown rule '{skills}' (use {string.Join(", ", RecruitSkills.All)}).");
                // One skill level per character level (character-progression.md): one skill is level 1, a second skill makes level 2.
                int expected = skills == RecruitSkills.Second ? 2 : 1;
                if (level != expected) throw new FormatException($"{path}.level: skills '{skills}' gives a level {expected} recruit (one skill level per level).");
                return new PerkDef(kind, null, where, typeList, districtList, count, false, path, null, level, skills);
            }
            case PerkKinds.ExtraCandidates:
                return new PerkDef(kind, null, where, typeList, districtList, Whole(p, "count", path, 1), false, path, null, 1, RecruitSkills.Any);
            default:   // freeNotices
            {
                int level = Whole(p, "level", path, IntelLevel.Notices);
                if (level > 5) throw new FormatException($"{path}.level: must be 2 to 5.");
                return new PerkDef(kind, null, where, typeList, districtList, 0, false, path, null, level);
            }
        }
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

    // ---- part B: costs, recovery, recruits, notices (card "Perk engine B"); read from the CURRENT control, never stored ----

    /// <summary>
    /// The costScale perks the guild holds for <paramref name="what"/> (a <see cref="CostKinds"/> value), in table order. They apply to the holder's
    /// costs wherever it acts, at the moment of payment. Text: "Perk: Warehouse x0.5".
    /// </summary>
    public IReadOnlyList<PerkEffect> CostEffects(WorldState? world, string? guildId, string what)
    {
        var list = new List<PerkEffect>();
        foreach (var e in Held(world, guildId))
            foreach (var p in e.Perks)
                if (p.Kind == PerkKinds.CostScale && p.Subject == what)
                    list.Add(new PerkEffect(p.Kind, e.DistrictId, e.Label, p.Value, $"Perk: {e.Label} x{Fmt(p.Value)}"));
        return list;
    }

    /// <summary>The recoveryScale perks the guild holds for a status (a <see cref="RecoveryStatuses"/> value), in table order. Text: "Perk: Temple x0.5".</summary>
    public IReadOnlyList<PerkEffect> RecoveryEffects(WorldState? world, string? guildId, string status)
    {
        var list = new List<PerkEffect>();
        foreach (var e in Held(world, guildId))
            foreach (var p in e.Perks)
                if (p.Kind == PerkKinds.RecoveryScale && p.Subject == status)
                    list.Add(new PerkEffect(p.Kind, e.DistrictId, e.Label, p.Value, $"Perk: {e.Label} x{Fmt(p.Value)}"));
        return list;
    }

    /// <summary>
    /// A cost after the scales: <paramref name="baseCost"/> times the product of the factors, rounded DOWN (chosen; owner: wages -10% is "rounded down per
    /// character"). Several perks multiply. With no perk the cost is unchanged.
    /// </summary>
    public static int ScaleCost(int baseCost, IEnumerable<PerkEffect> effects)
    {
        if (baseCost <= 0) return Math.Max(0, baseCost);
        return (int)Math.Floor(baseCost * PayoutFactor(effects));
    }

    /// <summary>
    /// A number of recovery days after the scales: days times the product of the factors, rounded UP to whole days (chosen, district-rewards.md
    /// "Rounding": gold rounds down, days round up), at least 1 day. Applied when the status is set.
    /// </summary>
    public static int ScaleDays(int days, IEnumerable<PerkEffect> effects)
    {
        var list = effects.ToList();
        if (list.Count == 0) return days;
        return Math.Max(1, (int)Math.Ceiling(days * PayoutFactor(list)));
    }

    /// <summary>The cost of one of the guild's costs now: <paramref name="baseCost"/> scaled by its held costScale perks of <paramref name="what"/>.</summary>
    public int Cost(WorldState? world, string? guildId, string what, int baseCost) => ScaleCost(baseCost, CostEffects(world, guildId, what));

    /// <summary>One character's monthly wage for the guild now: the base wage scaled by its held "wages" perks, rounded down per character.</summary>
    public int ScaleWage(WorldState? world, string? guildId, int baseWage) => ScaleCost(baseWage, CostEffects(world, guildId, CostKinds.Wages));

    /// <summary>
    /// The extra candidates the guild's held districts add to the monthly hire list (extraRecruits and extraCandidates), in table order, one entry per
    /// candidate. An extraCandidates perk is a plain extra candidate: level 1, one random skill.
    /// </summary>
    public IReadOnlyList<PerkRecruit> Recruits(WorldState? world, string? guildId)
    {
        var list = new List<PerkRecruit>();
        foreach (var e in Held(world, guildId))
            foreach (var p in e.Perks)
                if (p.Kind is PerkKinds.ExtraRecruits or PerkKinds.ExtraCandidates)
                    for (int i = 0; i < (int)p.Value; i++)
                        list.Add(new PerkRecruit(e.DistrictId, e.Label, p.Level, p.Skills ?? RecruitSkills.Any));
        return list;
    }

    /// <summary>
    /// The intel level at which a notice of an operation completed in a district of type <paramref name="districtType"/> is given to the guild
    /// regardless of its own intel (freeNotices), the highest among the held perks; 0 when none applies.
    /// </summary>
    public int FreeNoticeLevel(WorldState? world, string? guildId, string districtType)
    {
        int best = 0;
        foreach (var e in Held(world, guildId))
            foreach (var p in e.Perks)
                if (p.Kind == PerkKinds.FreeNotices && (p.Where == "anywhere" || p.DistrictTypes.Contains(districtType, StringComparer.Ordinal)))
                    best = Math.Max(best, p.Level);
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
