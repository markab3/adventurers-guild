using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>The six ability scores (owner: typical fantasy/D&amp;D stats).</summary>
public enum Stat { Str, Dex, Con, Int, Wis, Cha }

/// <summary>One skill and its stat basis (owner statement 2026-12-28).</summary>
public sealed record SkillDef(string Name, Stat Stat);

/// <summary>
/// The skill list. The names and stat bases are DATA in <c>Data/skills.json</c> (embedded in this assembly),
/// not hard-coded here. Lookup is by exact name; list order is the file order.
/// </summary>
public sealed class SkillCatalogue
{
    public const string ResourceName = "AdventurersGuild.Core.skills.json";

    readonly Dictionary<string, SkillDef> _byName;
    public IReadOnlyList<SkillDef> Skills { get; }

    public SkillCatalogue(IEnumerable<SkillDef> skills)
    {
        Skills = skills.ToList();
        if (Skills.Count == 0) throw new ArgumentException("A catalogue needs at least one skill.");
        _byName = new Dictionary<string, SkillDef>(StringComparer.Ordinal);
        foreach (var s in Skills)
            if (!_byName.TryAdd(s.Name, s)) throw new ArgumentException($"Duplicate skill '{s.Name}'.");
    }

    static readonly Lazy<SkillCatalogue> _default = new(() =>
    {
        using var stream = typeof(SkillCatalogue).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource {ResourceName} is missing.");
        using var reader = new System.IO.StreamReader(stream);
        return FromJson(reader.ReadToEnd());
    });

    /// <summary>The catalogue from the embedded <c>skills.json</c>.</summary>
    public static SkillCatalogue Default => _default.Value;

    /// <summary>Reads <c>{"skills": [{"name": "...", "stat": "Dex"}, ...]}</c>; other fields are ignored.</summary>
    public static SkillCatalogue FromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("skills", out var arr) || arr.ValueKind != JsonValueKind.Array)
            throw new FormatException("Missing array 'skills'.");
        var list = new List<SkillDef>();
        foreach (var e in arr.EnumerateArray())
        {
            string name = e.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
            string stat = e.TryGetProperty("stat", out var s) ? s.GetString() ?? "" : "";
            if (name.Length == 0) throw new FormatException("A skill has no name.");
            if (!Enum.TryParse<Stat>(stat, ignoreCase: false, out var st) || !Enum.IsDefined(st))
                throw new FormatException($"Skill '{name}' has an unknown stat '{stat}'.");
            list.Add(new SkillDef(name, st));
        }
        return new SkillCatalogue(list);
    }

    public bool Contains(string skill) => _byName.ContainsKey(skill);
    public bool TryGet(string skill, out SkillDef def) => _byName.TryGetValue(skill, out def!);
    public SkillDef Get(string skill) =>
        _byName.TryGetValue(skill, out var d) ? d : throw new ArgumentException($"Unknown skill '{skill}'.", nameof(skill));
}
