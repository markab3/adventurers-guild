using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>
/// One mission requirement: a skill and the minimum level one assigned character must hold. Owner statement
/// (2026-12-28): "lvl 2 lockpicking or better for example"; a mission may have several.
/// </summary>
public sealed record SkillRequirement(string Skill, int MinLevel)
{
    public override string ToString() => $"{Skill} {MinLevel}+";
}

/// <summary>What can happen to the party when a mission fails. Owner: "imprisoned or wounded characters or decreased control in the area" (examples; the full list is TBD).</summary>
public enum FailureKind { Imprisoned, Wounded, ControlLoss }

/// <summary>One row of a failure table: the consequence and its relative weight (weight 0 never happens).</summary>
public sealed record FailureOption(FailureKind Kind, int Weight);

/// <summary>
/// A mission as data. Only <see cref="Id"/>, <see cref="Name"/> and the idea of requirements, a duration, a
/// randomised success, a reward and failure consequences are owner-stated; EVERY number is MOCK (loaded from
/// <c>Data/mock_missions.json</c>), none is a rule.
/// </summary>
public sealed record MissionDef(
    string Id,
    string Name,
    IReadOnlyList<string> DistrictTypes,
    IReadOnlyList<SkillRequirement> Requirements,
    int TeamMin,
    int TeamMax,
    int DurationDays,
    double SuccessChance,
    int RewardGold,
    IReadOnlyList<FailureOption> FailureTable)
{
    /// <summary>MOCK gating: the player's control in the district needed to start this mission (0 = none stated).</summary>
    public int MinControl { get; init; }

    /// <summary>MOCK gating: the player's intel in the district needed to start this mission (0 = none stated).</summary>
    public int MinIntel { get; init; }

    /// <summary>MOCK: when set, the mission is listed but always locked with this reason (its real requirement is undecided).</summary>
    public string? LockedReason { get; init; }

    /// <summary>True when the mission may be run in a district of this type (an empty list means any type).</summary>
    public bool AllowsDistrictType(string districtType) =>
        DistrictTypes.Count == 0 || DistrictTypes.Contains(districtType, StringComparer.Ordinal);
}

/// <summary>MOCK tuning values shared by all missions (not rules): recovery times, control loss, extra-agent bonus.</summary>
public sealed record MissionSettings(
    int WoundedDays,
    int ImprisonedDays,
    int ControlLossAmount,
    double ExtraAgentChanceBonus,
    double MaxSuccessChance);

/// <summary>The mission definitions plus the MOCK settings. Data lives in <c>Data/mock_missions.json</c> (embedded).</summary>
public sealed class MissionCatalogue
{
    public const string ResourceName = "AdventurersGuild.Core.mock_missions.json";

    readonly Dictionary<string, MissionDef> _byId;
    public IReadOnlyList<MissionDef> Missions { get; }
    public MissionSettings Settings { get; }

    public MissionCatalogue(IEnumerable<MissionDef> missions, MissionSettings settings)
    {
        Missions = missions.ToList();
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _byId = new Dictionary<string, MissionDef>(StringComparer.Ordinal);
        foreach (var m in Missions)
        {
            Validate(m);
            if (!_byId.TryAdd(m.Id, m)) throw new FormatException($"Duplicate mission id '{m.Id}'.");
        }
        if (settings.WoundedDays < 1 || settings.ImprisonedDays < 1) throw new FormatException("Recovery days must be at least 1.");
        if (settings.ControlLossAmount < 0) throw new FormatException("ControlLossAmount must not be negative.");
        if (settings.ExtraAgentChanceBonus < 0) throw new FormatException("ExtraAgentChanceBonus must not be negative.");
        if (settings.MaxSuccessChance is < 0 or > 1) throw new FormatException("MaxSuccessChance must be 0..1.");
    }

    static void Validate(MissionDef m)
    {
        if (string.IsNullOrWhiteSpace(m.Id) || string.IsNullOrWhiteSpace(m.Name)) throw new FormatException("A mission needs an id and a name.");
        if (m.TeamMin < 1 || m.TeamMax < m.TeamMin) throw new FormatException($"Mission '{m.Id}' has an invalid team size.");
        if (m.DurationDays < 1) throw new FormatException($"Mission '{m.Id}' must last at least 1 game day.");
        if (m.SuccessChance is < 0 or > 1) throw new FormatException($"Mission '{m.Id}' success chance must be 0..1.");
        if (m.RewardGold < 0) throw new FormatException($"Mission '{m.Id}' reward must not be negative.");
        foreach (var r in m.Requirements)
            if (r.MinLevel < 1 || r.MinLevel > SkillRules.MaxSkillLevel)
                throw new FormatException($"Mission '{m.Id}' requirement '{r.Skill}' level must be 1..{SkillRules.MaxSkillLevel}.");
        if (m.FailureTable.Any(f => f.Weight < 0)) throw new FormatException($"Mission '{m.Id}' has a negative failure weight.");
    }

    static readonly Lazy<MissionCatalogue> _default = new(() =>
    {
        using var stream = typeof(MissionCatalogue).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing.");
        using var reader = new System.IO.StreamReader(stream);
        return FromJson(reader.ReadToEnd());
    });

    /// <summary>The MOCK catalogue from the embedded file.</summary>
    public static MissionCatalogue Default => _default.Value;

    public MissionDef? Find(string id) => _byId.TryGetValue(id, out var m) ? m : null;
    public MissionDef Get(string id) => Find(id) ?? throw new ArgumentException($"Unknown mission '{id}'.", nameof(id));
    public MissionDef? FindByName(string name) => Missions.FirstOrDefault(m => m.Name == name);

    /// <summary>Throws <see cref="FormatException"/> naming the first mission requirement whose skill is not in the skill catalogue.</summary>
    public void ValidateSkills(SkillCatalogue skills)
    {
        foreach (var m in Missions)
            foreach (var r in m.Requirements)
                if (!skills.Contains(r.Skill)) throw new FormatException($"Mission '{m.Id}' needs unknown skill '{r.Skill}'.");
    }

    /// <summary>Reads the file format described in docs/design/data-model.md. Throws <see cref="FormatException"/> on bad data.</summary>
    public static MissionCatalogue FromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (!root.TryGetProperty("settings", out var s)) throw new FormatException("Missing 'settings'.");
        if (!root.TryGetProperty("missions", out var arr) || arr.ValueKind != JsonValueKind.Array) throw new FormatException("Missing array 'missions'.");
        var settings = new MissionSettings(
            Int(s, "woundedDays"), Int(s, "imprisonedDays"), Int(s, "controlLossAmount"),
            Dbl(s, "extraAgentChanceBonus"), Dbl(s, "maxSuccessChance"));
        var list = new List<MissionDef>();
        foreach (var e in arr.EnumerateArray())
        {
            var types = e.TryGetProperty("districtTypes", out var t) && t.ValueKind == JsonValueKind.Array
                ? t.EnumerateArray().Select(x => x.GetString() ?? "").ToList() : new List<string>();
            var reqs = new List<SkillRequirement>();
            if (e.TryGetProperty("requirements", out var rs) && rs.ValueKind == JsonValueKind.Array)
                foreach (var r in rs.EnumerateArray()) reqs.Add(new SkillRequirement(Str(r, "skill"), Int(r, "minLevel")));
            var table = new List<FailureOption>();
            if (e.TryGetProperty("failureTable", out var ft) && ft.ValueKind == JsonValueKind.Array)
                foreach (var f in ft.EnumerateArray())
                {
                    string kind = Str(f, "kind");
                    if (!Enum.TryParse<FailureKind>(kind, false, out var k) || !Enum.IsDefined(k))
                        throw new FormatException($"Unknown failure kind '{kind}'.");
                    table.Add(new FailureOption(k, Int(f, "weight")));
                }
            list.Add(new MissionDef(Str(e, "id"), Str(e, "name"), types, reqs, Int(e, "teamMin"), Int(e, "teamMax"),
                Int(e, "durationDays"), Dbl(e, "successChance"), Int(e, "rewardGold"), table)
            {
                MinControl = e.TryGetProperty("minControl", out _) ? Int(e, "minControl") : 0,
                MinIntel = e.TryGetProperty("minIntel", out _) ? Int(e, "minIntel") : 0,
                LockedReason = e.TryGetProperty("lockedReason", out _) ? Str(e, "lockedReason") : null,
            });
        }
        return new MissionCatalogue(list, settings);
    }

    static string Str(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : throw new FormatException($"Missing text '{key}'.");
    static int Int(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : throw new FormatException($"Missing integer '{key}'.");
    static double Dbl(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : throw new FormatException($"Missing number '{key}'.");
}

/// <summary>What a character is doing. Owner: busy while on a mission; imprisoned and wounded are named as failure examples.</summary>
public enum StatusKind { Available, Busy, Wounded, Imprisoned }

/// <summary>
/// A character's status. <see cref="MissionId"/> is set for Busy; <see cref="Until"/> (game date) is set for
/// Wounded and Imprisoned: the character is Available again when the clock reaches that date. (Names and
/// shape chosen, owner may change.)
/// </summary>
public readonly record struct CharacterStatus(StatusKind Kind, string? MissionId = null, GameDate? Until = null)
{
    public static readonly CharacterStatus Available = new(StatusKind.Available);
    public static CharacterStatus Busy(string missionId) => new(StatusKind.Busy, missionId);
    public static CharacterStatus Wounded(GameDate until) => new(StatusKind.Wounded, null, until);
    public static CharacterStatus Imprisoned(GameDate until) => new(StatusKind.Imprisoned, null, until);
    public bool IsAvailable => Kind == StatusKind.Available;
}

/// <summary>A character as the mission logic sees it: identity, progression (level, counts, skills) and status. Status is changed by <see cref="MissionRunner"/>.</summary>
public sealed class MissionAgent
{
    public MissionAgent(string id, string name, CharacterProgression progress)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Progress = progress ?? throw new ArgumentNullException(nameof(progress));
    }

    public string Id { get; }
    public string Name { get; }
    public CharacterProgression Progress { get; set; }
    public CharacterStatus Status { get; set; } = CharacterStatus.Available;
    public int SkillLevel(string skill) => Progress.SkillLevel(skill);
}
