using System;
using System.Collections.Generic;

namespace AdventurersGuild.Core;

/// <summary>The six D&amp;D ability scores the owner listed for characters (STR DEX CON INT WIS CHA).</summary>
public sealed record AbilityScores(int Str, int Dex, int Con, int Int, int Wis, int Cha)
{
    /// <summary>Label and value pairs in the order STR DEX CON INT WIS CHA.</summary>
    public IReadOnlyList<(string Label, int Value)> All => new[]
    {
        ("STR", Str), ("DEX", Dex), ("CON", Con), ("INT", Int), ("WIS", Wis), ("CHA", Cha),
    };

    /// <summary>The score for a <see cref="Stat"/>.</summary>
    public int Get(Stat stat) => stat switch
    {
        Stat.Str => Str, Stat.Dex => Dex, Stat.Con => Con, Stat.Int => Int, Stat.Wis => Wis, Stat.Cha => Cha,
        _ => throw new ArgumentOutOfRangeException(nameof(stat)),
    };
}

/// <summary>
/// A person offering to join the guild. Plain data. <see cref="Source"/> says where the candidate comes from
/// (the city, or an area under the player's control); it is display text.
/// </summary>
public sealed record HireCandidate(
    string Name,
    string Role,
    AbilityScores Scores,
    IReadOnlyDictionary<string, int> Skills,
    int Fee,
    string Source,
    int PortraitId)
{
    /// <summary>The monthly wage the hire will cost: a new recruit is level 1, so <see cref="WagePolicy.Default"/> at level 1 (20). Not stored; the hired character's wage follows their level.</summary>
    public int Wage => WagePolicy.Default.For(1);
}

/// <summary>
/// The pools and ranges the generator draws from. The owner has not decided any of these (names, roles,
/// skills, stat ranges, fees; wages follow the level, WagePolicy), so Core holds no defaults: the caller supplies them (MOCK for now).
/// Names and portraits come from <see cref="CharacterGenerator"/>; <see cref="PortraitCount"/> is how many portraits exist.
/// </summary>
public sealed record HirePool(
    CharacterNamePool Names,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Skills,
    int StatMin, int StatMax,
    int SkillCountMin, int SkillCountMax,
    int SkillLevelMin, int SkillLevelMax,
    int FeeMin, int FeeMax,
    int PortraitCount)
{
    /// <summary>
    /// When set (owner, 2026-12-28), a candidate gets exactly ONE random skill at level 1, chosen from
    /// <see cref="Skills"/> (matched by name) among those their stats allow (stat at least 10); none if no stat
    /// reaches 10. The SkillCount and SkillLevel ranges are then unused. When null, skills and levels are drawn
    /// from those ranges without any stat check (unit-test pools).
    /// </summary>
    public SkillCatalogue? Catalogue { get; init; }

    /// <summary>Throws <see cref="ArgumentException"/> when a list is empty or a range is reversed.</summary>
    public void Validate()
    {
        if (Names == null) throw new ArgumentException("Names must not be null.");
        Names.Validate();
        if (Roles == null || Roles.Count == 0) throw new ArgumentException("Roles must not be empty.");
        if (Skills == null || Skills.Count == 0) throw new ArgumentException("Skills must not be empty.");
        if (PortraitCount < 1) throw new ArgumentException("PortraitCount must be at least 1.");
        Range(StatMin, StatMax, "Stat");
        Range(SkillCountMin, SkillCountMax, "SkillCount");
        Range(SkillLevelMin, SkillLevelMax, "SkillLevel");
        Range(FeeMin, FeeMax, "Fee");
        if (SkillCountMax > Skills.Count) throw new ArgumentException("SkillCountMax exceeds the number of skills.");
    }

    static void Range(int min, int max, string what)
    {
        if (min > max) throw new ArgumentException($"{what} range is reversed.");
    }
}

/// <summary>
/// Randomised hire candidates for one month. Owner statement (2026-12-26): the list of hires "changes every month -
/// base is 3 randomized candidates with possibly more from areas under your control". Only that is encoded here:
/// always <see cref="BaseCandidateCount"/> base candidates plus a caller-chosen number of extra ones. How many
/// extras an area gives is undecided and belongs to the caller. The same seed and inputs give the same candidates.
/// </summary>
public static class HireGenerator
{
    public const int BaseCandidateCount = 3;

    /// <summary>The base city candidates, then <paramref name="extraCandidates"/> extras labelled <paramref name="extraSource"/>.</summary>
    /// <param name="usedPortraits">Portrait ids already in the roster; candidates avoid them (and each other) while unused portraits remain.</param>
    /// <param name="usedNames">Names already in the roster; candidates avoid them where possible.</param>
    public static IReadOnlyList<HireCandidate> Generate(
        int seed, HirePool pool, int extraCandidates = 0, string extraSource = "Territory", string baseSource = "City",
        IEnumerable<int>? usedPortraits = null, IEnumerable<string>? usedNames = null)
    {
        ArgumentNullException.ThrowIfNull(pool);
        if (extraCandidates < 0) throw new ArgumentOutOfRangeException(nameof(extraCandidates));
        pool.Validate();

        var rng = new Random(seed);
        var takenPortraits = usedPortraits == null ? new List<int>() : new List<int>(usedPortraits);
        var takenNames = usedNames == null ? new List<string>() : new List<string>(usedNames);
        var result = new List<HireCandidate>(BaseCandidateCount + extraCandidates);
        for (int i = 0; i < BaseCandidateCount + extraCandidates; i++)
        {
            var who = CharacterGenerator.Create(rng, pool.Names, pool.PortraitCount, takenPortraits, takenNames);
            takenPortraits.Add(who.PortraitId);
            takenNames.Add(who.Name);
            result.Add(MakeOne(rng, pool, who, i < BaseCandidateCount ? baseSource : extraSource));
        }
        return result;
    }

    static HireCandidate MakeOne(Random rng, HirePool pool, CharacterIdentity who, string source)
    {
        int Stat() => rng.Next(pool.StatMin, pool.StatMax + 1);
        string role = pool.Roles[rng.Next(pool.Roles.Count)];
        var scores = new AbilityScores(Stat(), Stat(), Stat(), Stat(), Stat(), Stat());

        var skills = new Dictionary<string, int>();
        if (pool.Catalogue == null)
        {
            int skillCount = rng.Next(pool.SkillCountMin, pool.SkillCountMax + 1);
            var skillBag = new Bag(pool.Skills, rng);
            for (int i = 0; i < skillCount; i++)
                skills[skillBag.Take()] = rng.Next(pool.SkillLevelMin, pool.SkillLevelMax + 1);
        }
        else
        {
            // Owner (2026-12-28): a recruit starts at level 1 with one random skill that their stats allow.
            // Stats are never changed after this point (no stat growth).
            var legal = pool.Skills.Where(s => pool.Catalogue.TryGet(s, out var d) && SkillRules.MaxLevelForStat(scores.Get(d.Stat)) >= 1).ToList();
            if (legal.Count > 0) skills[legal[rng.Next(legal.Count)]] = 1;
        }

        int fee = rng.Next(pool.FeeMin, pool.FeeMax + 1);
        return new HireCandidate(who.Name, role, scores, skills, fee, source, who.PortraitId);
    }

    /// <summary>Draws items without repeats until the list runs out, then starts over.</summary>
    sealed class Bag
    {
        readonly IReadOnlyList<string> _source;
        readonly Random _rng;
        readonly List<string> _left = new();

        public Bag(IReadOnlyList<string> source, Random rng) { _source = source; _rng = rng; }

        public string Take()
        {
            if (_left.Count == 0) _left.AddRange(_source);
            int i = _rng.Next(_left.Count);
            string s = _left[i];
            _left.RemoveAt(i);
            return s;
        }
    }
}
