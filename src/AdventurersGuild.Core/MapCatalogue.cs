using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>A selectable map: its id (the data file name without extension) and display name.</summary>
public sealed record MapInfo(string Id, string Name);

/// <summary>
/// The static maps a New Game can use, found by id. Each map is one data file in <c>game/data/maps/</c> in the city
/// format (docs/design/data-model.md); the id is the file name without ".json" and the display name is the file's
/// optional top-level "name" (the id when absent). Adding a map means dropping a file in that folder. Maps are listed
/// in id order; the first is the default. Plain C#, no Godot: the caller supplies the file contents
/// (<see cref="FromDirectory"/> reads a folder, the game project reads <c>res://data/maps/</c>).
/// </summary>
public sealed class MapCatalogue
{
    readonly Dictionary<string, CityMap> _maps = new(StringComparer.Ordinal);
    readonly List<MapInfo> _infos = new();

    /// <param name="files">(id, JSON text) pairs. Throws <see cref="FormatException"/> for an empty or duplicate id or an invalid map.</param>
    public MapCatalogue(IEnumerable<(string Id, string Json)> files)
    {
        foreach (var (id, json) in files.OrderBy(f => f.Id, StringComparer.Ordinal))
        {
            if (string.IsNullOrWhiteSpace(id)) throw new FormatException("A map needs an id.");
            if (_maps.ContainsKey(id)) throw new FormatException($"Duplicate map id '{id}'.");
            CityMap map;
            try { map = CityMap.FromJson(json); }
            catch (FormatException e) { throw new FormatException($"Map '{id}': {e.Message}", e); }
            _maps[id] = map;
            _infos.Add(new MapInfo(id, string.IsNullOrWhiteSpace(map.Name) ? id : map.Name));
        }
        if (_infos.Count == 0) throw new FormatException("The map catalogue is empty.");
    }

    /// <summary>The maps in id order.</summary>
    public IReadOnlyList<MapInfo> Maps => _infos;

    /// <summary>The id used when none is chosen: the first map in id order.</summary>
    public string DefaultMapId => _infos[0].Id;

    public bool Contains(string? id) => id != null && _maps.ContainsKey(id);

    /// <summary>The map with this id. Throws <see cref="ArgumentException"/> for an unknown id.</summary>
    public CityMap Load(string id) =>
        id != null && _maps.TryGetValue(id, out var m) ? m : throw new ArgumentException($"Unknown map '{id}'.", nameof(id));

    /// <summary>Reads every "*.json" file in a folder (the file name without extension is the map id).</summary>
    public static MapCatalogue FromDirectory(string directory) =>
        new(Directory.GetFiles(directory, "*.json")
            .Select(p => (Path.GetFileNameWithoutExtension(p), File.ReadAllText(p))));
}
