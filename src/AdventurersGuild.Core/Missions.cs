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

/// <summary>
/// The six outcomes of a failed mission (owner statement 2026-12-30), in order of severity: the most severe first, so the
/// numeric order is the order of the bands in a mission's table (most severe closest to 0).
/// </summary>
public enum FailureOutcome { CharacterKilled, CharacterCaptured, CharacterWounded, FightBrokeOut, CloseCall, CleanGetaway }

/// <summary>One band of a mission's failure table: the outcome and the highest score (0 to 100) that still gives it. MOCK numbers.</summary>
public sealed record FailureBand(FailureOutcome Outcome, int UpTo);

/// <summary>
/// A mission as data. Only <see cref="Id"/>, <see cref="Name"/> and the rules in docs/features/mission-resolution.md are
/// owner-stated or chosen; EVERY number is MOCK (loaded from <c>Data/mock_missions.json</c>), none is a rule.
/// </summary>
public sealed record MissionDef(
    string Id,
    string Name,
    IReadOnlyList<string> DistrictTypes,
    IReadOnlyList<SkillRequirement> Requirements,
    int TeamMin,
    int DurationDays,
    int RewardGold)
{
    /// <summary>Most extra characters beyond <see cref="TeamMin"/> (owner statement 2026-12-30: "3 arbitrary extra characters").</summary>
    public const int MaxExtras = 3;

    /// <summary>The largest team: <see cref="TeamMin"/> plus <see cref="MaxExtras"/> (a rule, not data).</summary>
    public int TeamMax => TeamMin + MaxExtras;

    /// <summary>Base success chance in percent: 50, Gather Intel 80 (owner 2026-12-30).</summary>
    public int BaseChance { get; init; } = 50;

    /// <summary>MOCK optional skills: each one covered by any assigned character adds a flat 20 to the chance.</summary>
    public IReadOnlyList<string> OptionalSkills { get; init; } = Array.Empty<string>();

    /// <summary>MOCK failure band table, most severe first, last upper bound 100. Validated by the catalogue.</summary>
    public IReadOnlyList<FailureBand> FailureBands { get; init; } = new[] { new FailureBand(FailureOutcome.CleanGetaway, 100) };

    /// <summary>Districts (by id) the mission is also offered in, in addition to <see cref="DistrictTypes"/>.</summary>
    public IReadOnlyList<string> DistrictIds { get; init; } = Array.Empty<string>();

    /// <summary>Districts (by id) the mission is never offered in.</summary>
    public IReadOnlyList<string> ExcludeDistrictIds { get; init; } = Array.Empty<string>();

    /// <summary>Gold charged when the mission is started and not refunded (50 for both Establish missions, owner 2026-12-30).</summary>
    public int Cost { get; init; }

    /// <summary>The holding kind (<see cref="Holding.StorehouseKind"/> or <see cref="Holding.SafehouseKind"/>) a success adds to the district, or null.</summary>
    public string? ProducesHolding { get; init; }

    /// <summary>MOCK: control the mission's guild gains in the district on SUCCESS (0 = none), taken from the other guilds there (<see cref="WorldState.ChangeControl"/>). The owner said these missions increase control and gave no amounts.</summary>
    public int ControlGain { get; init; }

    /// <summary>MOCK gating: the player's control in the district needed to start this mission (0 = none stated).</summary>
    public int MinControl { get; init; }

    /// <summary>MOCK gating: the player's intel in the district needed to start this mission (0 = none stated).</summary>
    public int MinIntel { get; init; }

    /// <summary>The target kind a start request must carry: <see cref="TargetHolding"/> (one holding of another guild, Root Out Enemy Holding), <see cref="TargetCharacter"/> (one enemy character, Call in Hit), or null for none.</summary>
    public string? NeedsTarget { get; init; }

    public const string TargetHolding = "Holding";
    public const string TargetCharacter = "Character";

    /// <summary>Data flag kept from the first target card: a target mission needs the guild's intel in the district to be <see cref="MissionTargets.MinIntel"/> (5) to list targets there; the mission is listed locked "Need intel 5 here" otherwise.</summary>
    public bool NeedsIntel { get; init; }

    /// <summary>
    /// True for a stealthy mission (owner 2027-01-02: "Infamy makes stealthy missions harder. Intel makes them easier."). Which missions are
    /// stealthy is chosen, owner may change (mock_missions.json <c>stealthy</c>; the loader requires the field). Only stealthy missions get the
    /// infamy and intel terms of the success chance (<see cref="MissionChance.TermsFor"/>).
    /// </summary>
    public bool Stealthy { get; init; }

    /// <summary>
    /// True when the mission is offered only to a guild that HOLDS the district (control at or above the threshold and the highest there):
    /// Bribe Officials (owner: "Need control to do that") and Launder the Evidence (chosen, by analogy). Otherwise it is listed locked
    /// "Need control of this district" (<see cref="MissionAvailability.NeedControlHere"/>) and Start refuses it.
    /// </summary>
    public bool RequiresHold { get; init; }

    /// <summary>The success effects beyond <see cref="RewardGold"/> and <see cref="ControlGain"/> (intel, freeing a prisoner, infamy, bonus XP); see <see cref="MissionEffectKinds"/>.</summary>
    public IReadOnlyList<MissionEffect> Effects { get; init; } = Array.Empty<MissionEffect>();

    /// <summary>MOCK: when set, the mission is listed but always locked with this reason (its real requirement is undecided).</summary>
    public string? LockedReason { get; init; }

    /// <summary>
    /// True when the mission may be run in this district: not in <see cref="ExcludeDistrictIds"/>, and either no district type and no
    /// district id is listed (anywhere), or the type is in <see cref="DistrictTypes"/>, or the id is in <see cref="DistrictIds"/>.
    /// </summary>
    public bool AllowsDistrict(string districtId, string districtType)
    {
        if (ExcludeDistrictIds.Contains(districtId, StringComparer.Ordinal)) return false;
        if (DistrictTypes.Count == 0 && DistrictIds.Count == 0) return true;
        return DistrictTypes.Contains(districtType, StringComparer.Ordinal) || DistrictIds.Contains(districtId, StringComparer.Ordinal);
    }

    /// <summary>The outcome whose band contains <paramref name="score"/> (0 to 100): the first band whose upper bound is at or above it.</summary>
    public FailureOutcome OutcomeFor(int score)
    {
        foreach (var b in FailureBands)
            if (score <= b.UpTo) return b.Outcome;
        return FailureBands[^1].Outcome;
    }
}

/// <summary>
/// MOCK tuning values shared by all missions (not rules): recovery times and control loss, and the two terms a stealthy mission adds to
/// the success chance: percentage points LOST per point of the acting guild's infamy (<see cref="InfamyPerPoint"/>, MOCK 2) and GAINED per
/// level of its intel in the mission's district (<see cref="IntelPerLevel"/>, MOCK 4).
/// </summary>
public sealed record MissionSettings(
    int WoundedDays,
    int ImprisonedDays,
    int ControlLossAmount,
    int InfamyPerPoint,
    int IntelPerLevel);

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
        if (settings.InfamyPerPoint < 0 || settings.IntelPerLevel < 0) throw new FormatException("InfamyPerPoint and IntelPerLevel must not be negative.");
    }

    static void Validate(MissionDef m)
    {
        if (string.IsNullOrWhiteSpace(m.Id) || string.IsNullOrWhiteSpace(m.Name)) throw new FormatException("A mission needs an id and a name.");
        if (m.TeamMin < 1) throw new FormatException($"Mission '{m.Id}' has an invalid team size.");
        if (m.DurationDays < 1) throw new FormatException($"Mission '{m.Id}' must last at least 1 game day.");
        if (m.BaseChance is < 0 or > 100) throw new FormatException($"Mission '{m.Id}' base chance must be 0..100.");
        if (m.RewardGold < 0) throw new FormatException($"Mission '{m.Id}' reward must not be negative.");
        if (m.Cost < 0) throw new FormatException($"Mission '{m.Id}' cost must not be negative.");
        if (m.ControlGain < 0) throw new FormatException($"Mission '{m.Id}' control gain must not be negative.");
        if (m.ProducesHolding is not (null or Holding.StorehouseKind or Holding.SafehouseKind))
            throw new FormatException($"Mission '{m.Id}' produces unknown holding '{m.ProducesHolding}'.");
        if (m.NeedsTarget is not (null or MissionDef.TargetHolding or MissionDef.TargetCharacter))
            throw new FormatException($"Mission '{m.Id}' needs unknown target kind '{m.NeedsTarget}'.");
        foreach (var e in m.Effects) MissionEffectRules.Validate(m.Id, e);
        if (m.Effects.Select(e => e.Kind).Distinct().Count() != m.Effects.Count) throw new FormatException($"Mission '{m.Id}' lists an effect twice.");
        foreach (var r in m.Requirements)
            if (r.MinLevel < 1 || r.MinLevel > SkillRules.MaxSkillLevel)
                throw new FormatException($"Mission '{m.Id}' requirement '{r.Skill}' level must be 1..{SkillRules.MaxSkillLevel}.");
        ValidateBands(m);
    }

    /// <summary>
    /// A failure table must be non-empty, list each outcome at most once, most severe first (the enum order), with strictly rising
    /// upper bounds from 0 upward, the last being 100: so the bands cover 0 to 100 with no gap and no overlap.
    /// </summary>
    static void ValidateBands(MissionDef m)
    {
        var bands = m.FailureBands;
        if (bands.Count == 0) throw new FormatException($"Mission '{m.Id}' has no failure bands.");
        for (int i = 0; i < bands.Count; i++)
        {
            if (!Enum.IsDefined(bands[i].Outcome)) throw new FormatException($"Mission '{m.Id}' has an unknown failure outcome.");
            if (bands[i].UpTo is < 0 or > 100) throw new FormatException($"Mission '{m.Id}' band bound {bands[i].UpTo} must be 0..100.");
            if (i > 0 && bands[i].Outcome <= bands[i - 1].Outcome)
                throw new FormatException($"Mission '{m.Id}' failure bands must be ordered most severe first, each outcome once.");
            if (i > 0 && bands[i].UpTo <= bands[i - 1].UpTo)
                throw new FormatException($"Mission '{m.Id}' failure band bounds must rise.");
        }
        if (bands[^1].UpTo != 100) throw new FormatException($"Mission '{m.Id}' failure bands must reach 100.");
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

    /// <summary>Throws <see cref="FormatException"/> naming the first mission requirement or optional skill whose skill is not in the skill catalogue.</summary>
    public void ValidateSkills(SkillCatalogue skills)
    {
        foreach (var m in Missions)
        {
            foreach (var r in m.Requirements)
                if (!skills.Contains(r.Skill)) throw new FormatException($"Mission '{m.Id}' needs unknown skill '{r.Skill}'.");
            foreach (var o in m.OptionalSkills)
                if (!skills.Contains(o)) throw new FormatException($"Mission '{m.Id}' has unknown optional skill '{o}'.");
        }
    }

    /// <summary>Reads the file format described in docs/design/data-model.md. Throws <see cref="FormatException"/> on bad data.</summary>
    public static MissionCatalogue FromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (!root.TryGetProperty("settings", out var s)) throw new FormatException("Missing 'settings'.");
        if (!root.TryGetProperty("missions", out var arr) || arr.ValueKind != JsonValueKind.Array) throw new FormatException("Missing array 'missions'.");
        var settings = new MissionSettings(Int(s, "woundedDays"), Int(s, "imprisonedDays"), Int(s, "controlLossAmount"),
            Int(s, "infamyPerPoint"), Int(s, "intelPerLevel"));
        var list = new List<MissionDef>();
        foreach (var e in arr.EnumerateArray())
        {
            var reqs = new List<SkillRequirement>();
            if (e.TryGetProperty("requirements", out var rs) && rs.ValueKind == JsonValueKind.Array)
                foreach (var r in rs.EnumerateArray()) reqs.Add(new SkillRequirement(Str(r, "skill"), Int(r, "minLevel")));
            var bands = new List<FailureBand>();
            if (e.TryGetProperty("failureBands", out var fb) && fb.ValueKind == JsonValueKind.Array)
                foreach (var f in fb.EnumerateArray())
                {
                    string name = Str(f, "outcome");
                    if (!Enum.TryParse<FailureOutcome>(name, false, out var o) || !Enum.IsDefined(o))
                        throw new FormatException($"Unknown failure outcome '{name}'.");
                    bands.Add(new FailureBand(o, Int(f, "upTo")));
                }
            list.Add(new MissionDef(Str(e, "id"), Str(e, "name"), Strings(e, "districtTypes"), reqs, Int(e, "teamMin"),
                Int(e, "durationDays"), Int(e, "rewardGold"))
            {
                BaseChance = Int(e, "baseChance"),
                OptionalSkills = Strings(e, "optionalSkills"),
                FailureBands = bands,
                DistrictIds = Strings(e, "districtIds"),
                ExcludeDistrictIds = Strings(e, "excludeDistrictIds"),
                Cost = e.TryGetProperty("cost", out _) ? Int(e, "cost") : 0,
                ProducesHolding = e.TryGetProperty("producesHolding", out _) ? Str(e, "producesHolding") : null,
                ControlGain = e.TryGetProperty("controlGain", out _) ? Int(e, "controlGain") : 0,
                MinControl = e.TryGetProperty("minControl", out _) ? Int(e, "minControl") : 0,
                MinIntel = e.TryGetProperty("minIntel", out _) ? Int(e, "minIntel") : 0,
                LockedReason = e.TryGetProperty("lockedReason", out _) ? Str(e, "lockedReason") : null,
                NeedsTarget = e.TryGetProperty("needsTarget", out _) ? Str(e, "needsTarget") : null,
                NeedsIntel = e.TryGetProperty("needsIntel", out var ni) && ni.ValueKind == JsonValueKind.True,
                Stealthy = Flag(e, "stealthy"),
                RequiresHold = e.TryGetProperty("requiresHold", out var rh) && rh.ValueKind == JsonValueKind.True,
                Effects = Effects(e),
            });
        }
        return new MissionCatalogue(list, settings);
    }

    /// <summary>The optional <c>effects</c> list: <c>{ "kind", "amount", "count" }</c> entries; amount and count default to 0 and the loader validates them by kind.</summary>
    static List<MissionEffect> Effects(JsonElement e)
    {
        var list = new List<MissionEffect>();
        if (!e.TryGetProperty("effects", out var arr)) return list;
        if (arr.ValueKind != JsonValueKind.Array) throw new FormatException("'effects' must be an array.");
        foreach (var x in arr.EnumerateArray())
            list.Add(new MissionEffect(Str(x, "kind"), x.TryGetProperty("amount", out _) ? Int(x, "amount") : 0, x.TryGetProperty("count", out _) ? Int(x, "count") : 0));
        return list;
    }

    static List<string> Strings(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().Select(x => x.GetString() ?? "").ToList() : new List<string>();
    static string Str(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : throw new FormatException($"Missing text '{key}'.");
    /// <summary>A required true/false field (the stealthy flag): missing or not a boolean throws, so a new mission must decide it.</summary>
    static bool Flag(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && (v.ValueKind == JsonValueKind.True || v.ValueKind == JsonValueKind.False) ? v.ValueKind == JsonValueKind.True : throw new FormatException($"Missing true or false '{key}'.");
    static int Int(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : throw new FormatException($"Missing integer '{key}'.");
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
    /// <summary>
    /// The district the character is in (owner 2026-12-30: "Characters have to be in a district"). Starts in the guild's Headquarters district,
    /// moves to the mission's district when a mission starts (<see cref="MissionRunner.Start"/>) and stays there after it, wounded or imprisoned
    /// too. Null only before the guild has a Headquarters, or once the character has left the guild.
    /// </summary>
    public string? LocationDistrictId { get; set; }
    public int SkillLevel(string skill) => Progress.SkillLevel(skill);
}
