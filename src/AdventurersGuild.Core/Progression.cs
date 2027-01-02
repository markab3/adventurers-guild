using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>
/// How much experience a level-up needs. Owner statement (2026-12-28): 1, 2, 3, 5, 8, 13, 21, 34, 55,
/// "Repeat at 55". Chosen, owner may change: each number is the experience needed for the NEXT level, counted since
/// the previous level-up (not a cumulative total); characters start at level 1; there is no maximum level.
/// Since 2027-01-01 the numbers count experience points (a mission's points shared among its participants,
/// <see cref="ExperienceRules"/>), no longer successful missions; the numbers themselves are unchanged.
/// </summary>
public static class LevelThresholds
{
    public static readonly IReadOnlyList<int> Sequence = new[] { 1, 2, 3, 5, 8, 13, 21, 34, 55 };

    /// <summary>Experience since the last level-up that a character of <paramref name="level"/> needs to reach the next level.</summary>
    public static int ExperienceNeeded(int level)
    {
        if (level < 1) throw new ArgumentOutOfRangeException(nameof(level), "Levels start at 1.");
        return Sequence[Math.Min(level - 1, Sequence.Count - 1)];
    }
}

/// <summary>
/// Experience points (owner statement 2027-01-01, docs/features/character-progression.md). A mission is worth points from its REQUIRED
/// items only: +1 per required skill, +1 per level of a required skill above 1, +1 per required "warm body" (chosen formula:
/// <c>max(0, TeamMin - distinct required skills)</c>). On success the points are divided equally among ALL participants (required and
/// extra), each share rounded UP to hundredths (owner: "Round up instead of down"). All arithmetic is <see cref="decimal"/>.
/// </summary>
public static class ExperienceRules
{
    /// <summary>Precision of a share: two decimals (chosen, owner may change; the owner's examples need 0.34 and 0.25).</summary>
    public const int ShareDecimals = 2;

    /// <summary>The mission's XP value: required skills + levels above 1 + required warm bodies. Optional skills and extras never count.</summary>
    public static int MissionPoints(MissionDef mission)
    {
        ArgumentNullException.ThrowIfNull(mission);
        var required = mission.Requirements.GroupBy(r => r.Skill, StringComparer.Ordinal).Select(g => g.Max(r => r.MinLevel)).ToList();
        int skills = required.Count;
        int levelsAbove1 = required.Sum(l => Math.Max(0, l - 1));
        int warmBodies = Math.Max(0, mission.TeamMin - skills);
        return skills + levelsAbove1 + warmBodies + MissionEffectRules.BonusXp(mission);   // a bonusXp effect adds its points (Steal a Rare Tome +2)
    }

    /// <summary>One participant's share: points divided by the number of participants, rounded up to hundredths.</summary>
    public static decimal Share(decimal points, int participants)
    {
        if (participants < 1) throw new ArgumentOutOfRangeException(nameof(participants));
        if (points < 0) throw new ArgumentOutOfRangeException(nameof(points));
        return Math.Ceiling(points / participants * 100m) / 100m;
    }

    /// <summary>
    /// One participant's share when the points are scaled by an xpScale perk BEFORE the split (card "Perk engine A", chosen):
    /// points x <paramref name="factor"/> divided by the participants, rounded up to hundredths.
    /// </summary>
    public static decimal Share(decimal points, int participants, decimal factor) => Share(points * factor, participants);

    /// <summary>Up to two decimals, trailing zeros trimmed: 1.25, 0.5, 3, 0.34.</summary>
    public static string Format(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>
/// The level-up fee (owner statement 2027-01-01: "Add a gold charge for leveling up - 20 gold"). DATA: <c>Data/progression.json</c>
/// (embedded). Chosen reading, owner may change: 20 gold per skill level taken, paid when the level-up screen is saved.
/// </summary>
public sealed record ProgressionSettings(int LevelUpGold)
{
    public const string ResourceName = "AdventurersGuild.Core.progression.json";

    static readonly Lazy<ProgressionSettings> _default = new(() =>
    {
        using var stream = typeof(ProgressionSettings).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing.");
        using var reader = new System.IO.StreamReader(stream);
        return FromJson(reader.ReadToEnd());
    });

    public static ProgressionSettings Default => _default.Value;

    /// <summary>Reads <c>{"levelUpGold": 20}</c>: a whole number, 0 or more.</summary>
    public static ProgressionSettings FromJson(string json)
    {
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("levelUpGold", out var e) || e.ValueKind != System.Text.Json.JsonValueKind.Number || !e.TryGetInt32(out var v))
            throw new FormatException("'levelUpGold' must be a whole number.");
        if (v < 0) throw new FormatException("'levelUpGold' must not be negative.");
        return new ProgressionSettings(v);
    }
}

/// <summary>
/// A character's progression: level, mission counts, unspent level-ups and skill levels. Immutable plain data;
/// every change returns a new instance, so a staged copy can be dropped without touching the original.
/// Skills are keyed by catalogue name; a skill not listed is level 0.
/// </summary>
public sealed class CharacterProgression
{
    public int Level { get; }
    public int MissionsAttempted { get; }
    public int MissionsSucceeded { get; }
    /// <summary>
    /// Experience points counted towards the next level (decimal, so 0.25 x 4 is exactly 1). Excess over a threshold carries over
    /// to the next level, so it is always below <see cref="LevelThresholds.ExperienceNeeded"/> of the current level.
    /// </summary>
    public decimal ExperienceSinceLevelUp { get; }
    /// <summary>Levels earned whose skill level has not been taken yet (chosen: one skill level per level).</summary>
    public int PendingLevelUps { get; }
    public IReadOnlyDictionary<string, int> SkillLevels { get; }

    public CharacterProgression(
        int level, int missionsAttempted, int missionsSucceeded, decimal experienceSinceLevelUp, int pendingLevelUps,
        IEnumerable<KeyValuePair<string, int>>? skillLevels = null)
    {
        if (level < 1) throw new ArgumentOutOfRangeException(nameof(level), "Levels start at 1.");
        if (missionsAttempted < 0) throw new ArgumentOutOfRangeException(nameof(missionsAttempted));
        if (missionsSucceeded < 0 || missionsSucceeded > missionsAttempted)
            throw new ArgumentOutOfRangeException(nameof(missionsSucceeded), "Successes cannot exceed attempts.");
        if (experienceSinceLevelUp < 0) throw new ArgumentOutOfRangeException(nameof(experienceSinceLevelUp));
        if (experienceSinceLevelUp >= LevelThresholds.ExperienceNeeded(level))
            throw new ArgumentOutOfRangeException(nameof(experienceSinceLevelUp), "That much experience would already have earned a level.");
        if (pendingLevelUps < 0) throw new ArgumentOutOfRangeException(nameof(pendingLevelUps));
        Level = level;
        MissionsAttempted = missionsAttempted;
        MissionsSucceeded = missionsSucceeded;
        ExperienceSinceLevelUp = experienceSinceLevelUp;
        PendingLevelUps = pendingLevelUps;

        var skills = new Dictionary<string, int>(StringComparer.Ordinal);
        if (skillLevels != null)
            foreach (var (name, lvl) in skillLevels)
            {
                if (lvl < 0 || lvl > SkillRules.MaxSkillLevel)
                    throw new ArgumentOutOfRangeException(nameof(skillLevels), $"Skill '{name}' level {lvl} is outside 0..{SkillRules.MaxSkillLevel}.");
                if (lvl > 0) skills[name] = lvl;
            }
        SkillLevels = skills;
    }

    /// <summary>A new hire: level 1, all counts 0, no pending level-ups, optional starting skill levels.</summary>
    public static CharacterProgression NewHire(IEnumerable<KeyValuePair<string, int>>? skillLevels = null) =>
        new(1, 0, 0, 0, 0, skillLevels);

    public int SkillLevel(string skill) => SkillLevels.TryGetValue(skill, out var l) ? l : 0;

    /// <summary>Experience still needed for the next level.</summary>
    public decimal ExperienceToNextLevel => LevelThresholds.ExperienceNeeded(Level) - ExperienceSinceLevelUp;

    /// <summary>
    /// Records one mission: always one attempt; when <paramref name="success"/> also one success (the count of successful missions the
    /// character took part in) and <paramref name="experience"/> points (this character's share, see <see cref="ExperienceRules"/>;
    /// 1 for the DEBUG controls). A failure gives no experience whatever is passed. While the experience reaches the threshold of the current
    /// level, the threshold is taken off, the level rises and one more level-up becomes pending, so one success can give several levels
    /// and the excess carries over (1.5 points at a threshold of 1 gives a level and keeps 0.5).
    /// </summary>
    public CharacterProgression RecordMission(bool success, decimal experience = 1m)
    {
        if (experience < 0) throw new ArgumentOutOfRangeException(nameof(experience));
        int attempted = MissionsAttempted + 1;
        if (!success)
            return new(Level, attempted, MissionsSucceeded, ExperienceSinceLevelUp, PendingLevelUps, SkillLevels);
        int succeeded = MissionsSucceeded + 1;
        int level = Level, pending = PendingLevelUps;
        decimal xp = ExperienceSinceLevelUp + experience;
        while (xp >= LevelThresholds.ExperienceNeeded(level))
        {
            xp -= LevelThresholds.ExperienceNeeded(level);
            level++;
            pending++;
        }
        return new(level, attempted, succeeded, xp, pending, SkillLevels);
    }

    /// <summary>Internal step of a skill purchase: one more level in the skill, one pending level-up spent. No checks.</summary>
    internal CharacterProgression WithSkillTaken(string skill)
    {
        var skills = SkillLevels.ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal);
        skills[skill] = SkillLevel(skill) + 1;
        return new(Level, MissionsAttempted, MissionsSucceeded, ExperienceSinceLevelUp, PendingLevelUps - 1, skills);
    }
}

/// <summary>Result of a skill purchase check. <see cref="Reason"/> is set exactly when not allowed.</summary>
public readonly record struct SkillCheck(bool Allowed, string? Reason)
{
    public static readonly SkillCheck Ok = new(true, null);
    public static SkillCheck No(string reason) => new(false, reason);
}

/// <summary>
/// Buying skill levels. Owner statement (2026-12-28): the first level of a skill needs 10 in its stat, the second
/// 13, the third 16, taken in order, up to three levels. Chosen, owner may change: a level-up buys one skill level,
/// and the stat is only checked at the moment of purchase.
/// <para>Order of reasons when several apply: unknown skill, already at 3, stat too low, no pending level-up.
/// (The stat reason comes before "no pending" so a skill's own restriction shows even with nothing to spend.)</para>
/// </summary>
public static class SkillRules
{
    public const int MaxSkillLevel = 3;

    /// <summary>Stat needed for skill level 1, 2, 3.</summary>
    public static readonly IReadOnlyList<int> StatRequired = new[] { 10, 13, 16 };

    public static int StatNeededFor(int skillLevel) =>
        skillLevel is >= 1 and <= MaxSkillLevel
            ? StatRequired[skillLevel - 1]
            : throw new ArgumentOutOfRangeException(nameof(skillLevel));

    /// <summary>The highest skill level a stat value allows (0 below 10, 1 at 10-12, 2 at 13-15, 3 at 16+).</summary>
    public static int MaxLevelForStat(int statValue) => StatRequired.Count(r => statValue >= r);

    /// <summary>Whether the character may take the next level of <paramref name="skill"/>, or why not.</summary>
    public static SkillCheck CanTake(AbilityScores scores, CharacterProgression character, SkillCatalogue catalogue, string skill)
    {
        ArgumentNullException.ThrowIfNull(scores);
        ArgumentNullException.ThrowIfNull(character);
        ArgumentNullException.ThrowIfNull(catalogue);
        return Check(scores, character, catalogue, skill, character.SkillLevel(skill) + 1);
    }

    /// <summary>
    /// As <see cref="CanTake"/> but for an explicit skill level. A level the character already holds is refused
    /// ("already at ..."); a level above the next one is refused because the previous level is not held.
    /// </summary>
    public static SkillCheck CanTakeLevel(AbilityScores scores, CharacterProgression character, SkillCatalogue catalogue, string skill, int level)
    {
        ArgumentNullException.ThrowIfNull(scores);
        ArgumentNullException.ThrowIfNull(character);
        ArgumentNullException.ThrowIfNull(catalogue);
        if (level < 1 || level > MaxSkillLevel) return SkillCheck.No($"Skill levels run 1 to {MaxSkillLevel}");
        int has = character.SkillLevel(skill);
        if (level <= has) return SkillCheck.No($"Already has {skill} {level}");
        if (level > has + 1) return SkillCheck.No($"Needs {skill} {level - 1} first");
        return Check(scores, character, catalogue, skill, level);
    }

    static SkillCheck Check(AbilityScores scores, CharacterProgression character, SkillCatalogue catalogue, string skill, int level)
    {
        if (!catalogue.TryGet(skill, out var def)) return SkillCheck.No($"Unknown skill '{skill}'");
        if (level > MaxSkillLevel) return SkillCheck.No($"Already at level {MaxSkillLevel}");
        int need = StatNeededFor(level);
        int has = scores.Get(def.Stat);
        if (has < need) return SkillCheck.No($"Needs {def.Stat} {need} (has {has})");
        if (character.PendingLevelUps < 1) return SkillCheck.No("No pending level-up");
        return SkillCheck.Ok;
    }

    /// <summary>Takes the next level of the skill, spending one pending level-up. Throws <see cref="InvalidOperationException"/> with the reason when not allowed.</summary>
    public static CharacterProgression Take(AbilityScores scores, CharacterProgression character, SkillCatalogue catalogue, string skill)
    {
        var check = CanTake(scores, character, catalogue, skill);
        if (!check.Allowed) throw new InvalidOperationException(check.Reason);
        return character.WithSkillTaken(skill);
    }

    /// <summary>True when every skill the character holds is allowed by the stats, at the level held.</summary>
    public static bool HoldsOnlyAllowedSkills(AbilityScores scores, CharacterProgression character, SkillCatalogue catalogue) =>
        character.SkillLevels.All(kv => catalogue.TryGet(kv.Key, out var def) && kv.Value <= MaxLevelForStat(scores.Get(def.Stat)));
}

/// <summary>
/// The staged choices on the level-up screen. Take stages a skill level against the character's pending level-ups
/// without changing the character. <see cref="Commit"/> (Save) returns the progression with every staged choice
/// applied; <see cref="Cancel"/> (Cancel) discards them and returns the original. Undoing a single staged choice
/// is not supported (open question in docs/features/character-progression.md). After Commit or Cancel the draft
/// is closed and refuses further choices.
/// </summary>
public sealed class LevelUpDraft
{
    readonly AbilityScores _scores;
    readonly SkillCatalogue _catalogue;
    readonly CharacterProgression _original;
    readonly List<string> _staged = new();
    bool _closed;

    /// <param name="availableGold">The guild's gold; a staged level may only be taken while the draft's cost stays within it. Default: unlimited (no fee checks).</param>
    /// <param name="feePerLevel">Gold per skill level taken (<see cref="ProgressionSettings.LevelUpGold"/>), charged by the caller on Save. Default 0.</param>
    public LevelUpDraft(AbilityScores scores, CharacterProgression character, SkillCatalogue catalogue, int availableGold = int.MaxValue, int feePerLevel = 0)
    {
        _scores = scores ?? throw new ArgumentNullException(nameof(scores));
        _original = character ?? throw new ArgumentNullException(nameof(character));
        _catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
        if (feePerLevel < 0) throw new ArgumentOutOfRangeException(nameof(feePerLevel));
        FeePerLevel = feePerLevel;
        AvailableGold = availableGold;
        Current = character;
    }

    /// <summary>
    /// Gold per skill level taken. The screen updates it while open, since the guild's perks can change (the Academy's levelUpFee is read from the
    /// control at the moment of payment, card "Perk engine B"); the cost is always the fee now times the levels staged.
    /// </summary>
    public int FeePerLevel
    {
        get => _feePerLevel;
        set
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
            _feePerLevel = value;
        }
    }
    int _feePerLevel;

    /// <summary>The guild's gold as last told to the draft. The screen updates it while open, since gold can change (month end).</summary>
    public int AvailableGold { get; set; }

    /// <summary>What Save would charge now: the fee times the skill levels staged. Nothing is charged before Save, and Cancel charges nothing.</summary>
    public int Cost => checked(FeePerLevel * _staged.Count);

    /// <summary>Whether Save is allowed: the draft is open and its cost is within the gold. Reason "Not enough gold (need N)" otherwise.</summary>
    public SkillCheck CanSave() =>
        _closed ? SkillCheck.No("The level-up screen is closed")
        : Cost > AvailableGold ? SkillCheck.No($"Not enough gold (need {Cost})")
        : SkillCheck.Ok;

    /// <summary>The character as it would be if saved now (original plus staged choices).</summary>
    public CharacterProgression Current { get; private set; }

    /// <summary>Skills staged so far, in the order taken (a skill appears once per level taken).</summary>
    public IReadOnlyList<string> Staged => _staged;

    public bool HasChanges => _staged.Count > 0;

    /// <summary>Pending level-ups not yet used by staged choices.</summary>
    public int PendingRemaining => Current.PendingLevelUps;

    /// <summary>The skill rules first (stat, level cap, pending level-up), then the gold: the draft's cost with this level must be within the gold.</summary>
    public SkillCheck CanTake(string skill)
    {
        if (_closed) return SkillCheck.No("The level-up screen is closed");
        var check = SkillRules.CanTake(_scores, Current, _catalogue, skill);
        if (!check.Allowed) return check;
        long cost = (long)FeePerLevel * (_staged.Count + 1);
        return cost > AvailableGold ? SkillCheck.No($"Not enough gold (need {cost})") : check;
    }

    /// <summary>Stages the next level of the skill when allowed; the result says whether it was.</summary>
    public SkillCheck Take(string skill)
    {
        var check = CanTake(skill);
        if (!check.Allowed) return check;
        Current = SkillRules.Take(_scores, Current, _catalogue, skill);
        _staged.Add(skill);
        return check;
    }

    /// <summary>
    /// Save: closes the draft and returns the progression with all staged choices applied. Throws (draft stays open) when <see cref="CanSave"/>
    /// refuses. The fee is NOT charged here: the caller pays <see cref="Cost"/> from the guild's gold and stores the result
    /// (<see cref="GuildState.Pay"/>), so one place owns the gold.
    /// </summary>
    public CharacterProgression Commit()
    {
        var save = CanSave();
        if (!save.Allowed) throw new InvalidOperationException(save.Reason);
        _closed = true;
        return Current;
    }

    /// <summary>Cancel: closes the draft, drops the staged choices and returns the unchanged original.</summary>
    public CharacterProgression Cancel()
    {
        _closed = true;
        _staged.Clear();
        Current = _original;
        return _original;
    }
}
