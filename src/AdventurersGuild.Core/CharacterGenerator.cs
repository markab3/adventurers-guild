using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>The gender a character's portrait shows, which decides the first-name list the generator draws from.</summary>
public enum CharacterGender { Male, Female }

/// <summary>
/// Who a character is: a display name and a portrait. Plain data, so a later save can store it.
/// <see cref="PortraitId"/> runs from 1 to the portrait count (1 is <c>portrait_01.png</c>).
/// <see cref="Gender"/> is the gender of the portrait, which the name was matched to: it is derived from the portrait
/// (<see cref="PortraitGenderTable"/>) and not stored on the character.
/// </summary>
public sealed record CharacterIdentity(string Name, int PortraitId, CharacterGender Gender);

/// <summary>
/// The gender of each portrait (<c>game/data/portrait_gender.json</c>, values <c>M</c> and <c>F</c>). The portrait is
/// the source of truth: a corrected file re-genders future characters only. Every portrait a generator can pick must be
/// in the table; asking for one that is not is an error.
/// </summary>
public sealed class PortraitGenderTable
{
    readonly IReadOnlyDictionary<int, string> _raw;

    public PortraitGenderTable(IReadOnlyDictionary<int, string> raw)
    {
        ArgumentNullException.ThrowIfNull(raw);
        foreach (var (id, v) in raw)
        {
            if (id < 1) throw new FormatException($"Portrait id {id} must be 1 or more.");
            if (!IsValidValue(v)) throw new FormatException($"Portrait {id}: '{v}' is not M or F.");
        }
        _raw = raw;
    }

    public static bool IsValidValue(string? v) => v is "M" or "F";

    /// <summary>The gender of a portrait. Throws <see cref="ArgumentException"/> when the portrait is not in the table.</summary>
    public CharacterGender Of(int portraitId) =>
        _raw.TryGetValue(portraitId, out var v)
            ? (v == "M" ? CharacterGender.Male : CharacterGender.Female)
            : throw new ArgumentException($"Portrait {portraitId} has no gender in the portrait gender table.");

    /// <summary>Reads <c>{"note": "...", "gender": {"1": "F", ...}}</c>; a missing "gender" object or a bad value is a <see cref="FormatException"/>.</summary>
    public static PortraitGenderTable FromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("gender", out var el) || el.ValueKind != JsonValueKind.Object)
            throw new FormatException("Missing object 'gender'.");
        var map = new Dictionary<int, string>();
        foreach (var p in el.EnumerateObject())
        {
            if (!int.TryParse(p.Name, NumberStyles.None, CultureInfo.InvariantCulture, out int id))
                throw new FormatException($"Portrait id '{p.Name}' is not a number.");
            if (p.Value.ValueKind != JsonValueKind.String) throw new FormatException($"Portrait {id}: the value must be a string.");
            map[id] = p.Value.GetString()!;
        }
        return new PortraitGenderTable(map);
    }
}

/// <summary>
/// Male and female first names, the surnames or epithets (one shared list) a character name is built from
/// ("First Surname", for example "Pip" + "the Quiet"), and the gender of each portrait. The owner has not supplied
/// names, so Core holds no defaults: the caller loads the lists (MOCK data in <c>game/data/mock_character_names.json</c>)
/// and the portrait genders (<c>game/data/portrait_gender.json</c>).
/// </summary>
public sealed record CharacterNamePool(
    IReadOnlyList<string> MaleFirstNames, IReadOnlyList<string> FemaleFirstNames, IReadOnlyList<string> Surnames,
    PortraitGenderTable PortraitGenders)
{
    /// <summary>Throws <see cref="ArgumentException"/> when a list is empty or there is no portrait gender table.</summary>
    public void Validate()
    {
        if (MaleFirstNames == null || MaleFirstNames.Count == 0) throw new ArgumentException("MaleFirstNames must not be empty.");
        if (FemaleFirstNames == null || FemaleFirstNames.Count == 0) throw new ArgumentException("FemaleFirstNames must not be empty.");
        if (Surnames == null || Surnames.Count == 0) throw new ArgumentException("Surnames must not be empty.");
        if (PortraitGenders == null) throw new ArgumentException("PortraitGenders must not be null.");
    }

    /// <summary>The gender of a portrait (see <see cref="PortraitGenderTable.Of"/>).</summary>
    public CharacterGender GenderOf(int portraitId) => PortraitGenders.Of(portraitId);

    /// <summary>
    /// Reads <c>{"maleFirstNames": [...], "femaleFirstNames": [...], "surnames": [...]}</c>; other fields (mock flag, note)
    /// are ignored. A missing or empty list is an error. <paramref name="portraitGenderJson"/> is the contents of
    /// <c>portrait_gender.json</c>.
    /// </summary>
    public static CharacterNamePool FromJson(string json, string portraitGenderJson)
    {
        ArgumentNullException.ThrowIfNull(portraitGenderJson);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var pool = new CharacterNamePool(ReadList(root, "maleFirstNames"), ReadList(root, "femaleFirstNames"), ReadList(root, "surnames"),
            PortraitGenderTable.FromJson(portraitGenderJson));
        pool.Validate();
        return pool;
    }

    static List<string> ReadList(JsonElement root, string key)
    {
        if (!root.TryGetProperty(key, out var el) || el.ValueKind != JsonValueKind.Array)
            throw new FormatException($"Missing array '{key}'.");
        return el.EnumerateArray().Select(e => e.GetString() ?? throw new FormatException($"Null in '{key}'.")).ToList();
    }
}

/// <summary>
/// Gives a new character a random name and portrait. Owner statement (2026-12-28): "Each character will get a
/// random portrait and name when created." Owner statement (2027-01-01): "Make sure first names are separated out
/// to male and female and that any generated characters match names to portrait gender." Everything beyond that is
/// chosen, owner may change: the portrait is picked FIRST from the unused ones while any remain (repeats only once all
/// are in use), then the first name from the list matching the portrait's gender, then the surname. The same seeded
/// <see cref="Random"/> state and inputs give the same result.
/// </summary>
public static class CharacterGenerator
{
    /// <summary>Tries to find a name not yet in use before accepting a duplicate (chosen).</summary>
    const int NameAttempts = 20;

    /// <summary>
    /// A random portrait id (1..<paramref name="portraitCount"/>) and a name matching its gender.
    /// <paramref name="usedPortraits"/> are the portrait ids of the characters in the roster and hire list,
    /// <paramref name="usedNames"/> their names. Neither collection is changed.
    /// </summary>
    public static CharacterIdentity Create(
        Random rng, CharacterNamePool pool, int portraitCount,
        IEnumerable<int>? usedPortraits = null, IEnumerable<string>? usedNames = null)
    {
        ArgumentNullException.ThrowIfNull(rng);
        ArgumentNullException.ThrowIfNull(pool);
        pool.Validate();
        if (portraitCount < 1) throw new ArgumentOutOfRangeException(nameof(portraitCount));

        // 1. The portrait, over the whole set (no repeat while any is unused).
        var used = usedPortraits == null ? new HashSet<int>() : new HashSet<int>(usedPortraits);
        var freePortraits = Enumerable.Range(1, portraitCount).Where(id => !used.Contains(id)).ToList();
        int portrait = freePortraits.Count > 0 ? freePortraits[rng.Next(freePortraits.Count)] : rng.Next(portraitCount) + 1;

        // 2. The first-name list from the portrait's gender.
        var gender = pool.GenderOf(portrait);
        var firstNames = gender switch
        {
            CharacterGender.Male => pool.MaleFirstNames,
            _ => pool.FemaleFirstNames,
        };

        // 3. First name, then surname; try for a name not yet in use.
        var names = usedNames == null ? new HashSet<string>() : new HashSet<string>(usedNames);
        string name = "";
        for (int i = 0; i < NameAttempts; i++)
        {
            name = firstNames[rng.Next(firstNames.Count)] + " " + pool.Surnames[rng.Next(pool.Surnames.Count)];
            if (!names.Contains(name)) break;
            if (i == NameAttempts - 1)
            {
                // Unlucky or nearly exhausted: pick from the combinations still free, if any.
                var free = (from f in firstNames from s in pool.Surnames select f + " " + s)
                    .Where(n => !names.Contains(n)).ToList();
                if (free.Count > 0) name = free[rng.Next(free.Count)];
            }
        }
        return new CharacterIdentity(name, portrait, gender);
    }
}
