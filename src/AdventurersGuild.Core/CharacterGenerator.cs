using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>
/// Who a character is: a display name and a portrait. Plain data, so a later save can store it.
/// <see cref="PortraitId"/> runs from 1 to the portrait count (1 is <c>portrait_01.png</c>).
/// </summary>
public sealed record CharacterIdentity(string Name, int PortraitId);

/// <summary>
/// First names and surnames or epithets a character name is built from ("First Surname", for example
/// "Pip" + "the Quiet"). The owner has not supplied names, so Core holds no defaults: the caller loads
/// the lists (MOCK data in <c>game/data/mock_character_names.json</c>).
/// </summary>
public sealed record CharacterNamePool(IReadOnlyList<string> FirstNames, IReadOnlyList<string> Surnames)
{
    /// <summary>Throws <see cref="ArgumentException"/> when either list is empty.</summary>
    public void Validate()
    {
        if (FirstNames == null || FirstNames.Count == 0) throw new ArgumentException("FirstNames must not be empty.");
        if (Surnames == null || Surnames.Count == 0) throw new ArgumentException("Surnames must not be empty.");
    }

    /// <summary>Reads <c>{"firstNames": [...], "surnames": [...]}</c>; other fields (mock flag, note) are ignored.</summary>
    public static CharacterNamePool FromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var pool = new CharacterNamePool(ReadList(root, "firstNames"), ReadList(root, "surnames"));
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
/// random portrait and name when created." Everything beyond that is chosen, owner may change: a portrait is
/// picked from the unused ones while any remain, and repeats only once all are in use. The same seeded
/// <see cref="Random"/> state and inputs give the same result.
/// </summary>
public static class CharacterGenerator
{
    /// <summary>Tries to find a name not yet in use before accepting a duplicate (chosen).</summary>
    const int NameAttempts = 20;

    /// <summary>
    /// A random name and portrait id (1..<paramref name="portraitCount"/>).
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

        var names = usedNames == null ? new HashSet<string>() : new HashSet<string>(usedNames);
        string name = "";
        for (int i = 0; i < NameAttempts; i++)
        {
            name = pool.FirstNames[rng.Next(pool.FirstNames.Count)] + " " + pool.Surnames[rng.Next(pool.Surnames.Count)];
            if (!names.Contains(name)) break;
            if (i == NameAttempts - 1)
            {
                // Unlucky or nearly exhausted: pick from the combinations still free, if any.
                var free = (from f in pool.FirstNames from s in pool.Surnames select f + " " + s)
                    .Where(n => !names.Contains(n)).ToList();
                if (free.Count > 0) name = free[rng.Next(free.Count)];
            }
        }

        var used = usedPortraits == null ? new HashSet<int>() : new HashSet<int>(usedPortraits);
        var freePortraits = Enumerable.Range(1, portraitCount).Where(id => !used.Contains(id)).ToList();
        int portrait = freePortraits.Count > 0 ? freePortraits[rng.Next(freePortraits.Count)] : rng.Next(portraitCount) + 1;
        return new CharacterIdentity(name, portrait);
    }
}
