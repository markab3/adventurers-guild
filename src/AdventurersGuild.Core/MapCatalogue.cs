using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>
/// An entry of the map list: its id (the data file name without extension for a built-in map, the file's "id" for a custom one) and
/// display name. A custom entry (<see cref="Custom"/>, from the user maps folder) whose file failed validation has a
/// <see cref="Problem"/> (the first problem found) and is not selectable: its Id is "!" plus the file name and it is not in the catalogue.
/// </summary>
public sealed record MapInfo(string Id, string Name)
{
    /// <summary>True for a map loaded from the user maps folder (docs/city-files.md).</summary>
    public bool Custom { get; init; }
    /// <summary>The first problem of a custom file that failed validation; null for a usable map.</summary>
    public string? Problem { get; init; }
    /// <summary>The file name of a custom map (empty for a built-in map).</summary>
    public string FileName { get; init; } = "";
    /// <summary>True when the map can be chosen for a New Game.</summary>
    public bool Selectable => Problem == null;
}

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

    MapCatalogue() { }

    /// <summary>The maps in id order (built-in), then the custom files in file name order (<see cref="WithCustomMaps"/>), including bad ones.</summary>
    public IReadOnlyList<MapInfo> Maps => _infos;

    /// <summary>The id used when none is chosen: the first built-in map in id order.</summary>
    public string DefaultMapId => _infos[0].Id;

    /// <summary>
    /// This catalogue plus custom city files (file name, text), for example the user maps folder. Each file is checked with
    /// <see cref="CityFile.Validate"/>; a valid one is added under its own "id", an invalid one (or one whose id is taken by a
    /// built-in map or an earlier file) is listed with its first problem and cannot be selected. Never throws for bad content.
    /// The built-in maps and this catalogue are not changed.
    /// </summary>
    public MapCatalogue WithCustomMaps(IEnumerable<(string FileName, string Json)> files, IEnumerable<(string FileName, string Problem)>? unreadable = null)
    {
        var result = new MapCatalogue();
        foreach (var kv in _maps) result._maps[kv.Key] = kv.Value;
        foreach (var info in _infos) result._infos.Add(info);
        var owners = _maps.Keys.ToDictionary(k => k, k => $"the built-in map '{k}'", StringComparer.Ordinal);
        // Files the caller could not read (too big, no permission) are listed as bad files with the caller's reason.
        var all = new List<(string FileName, string Json, string? Problem)>();
        foreach (var f in files) all.Add((f.FileName, f.Json, null));
        foreach (var u in unreadable ?? Enumerable.Empty<(string FileName, string Problem)>()) all.Add((u.FileName, "", u.Problem));
        foreach (var (fileName, json, unreadableProblem) in all.OrderBy(f => f.FileName, StringComparer.Ordinal))
        {
            if (unreadableProblem != null)
            {
                result._infos.Add(Bad(fileName, Path.GetFileNameWithoutExtension(fileName), unreadableProblem));
                continue;
            }
            string stem = Path.GetFileNameWithoutExtension(fileName);
            try
            {
                var report = CityFile.Validate(json);
                if (!report.IsValid)
                {
                    result._infos.Add(Bad(fileName, stem, report.FirstProblem));
                    continue;
                }
                var map = report.Map!;
                if (owners.TryGetValue(map.Id, out var owner))
                {
                    result._infos.Add(Bad(fileName, stem, $"$.id: The map id '{map.Id}' is already used by {owner}. Change \"id\" in this file."));
                    continue;
                }
                owners[map.Id] = $"the file '{fileName}'";
                result._maps[map.Id] = map;
                result._infos.Add(new MapInfo(map.Id, map.Name) { Custom = true, FileName = fileName });
            }
            catch (Exception e)
            {
                result._infos.Add(Bad(fileName, stem, "The file could not be read: " + e.Message));
            }
        }
        return result;
    }

    static MapInfo Bad(string fileName, string stem, string problem) =>
        new("!" + fileName, string.IsNullOrWhiteSpace(stem) ? fileName : stem) { Custom = true, Problem = problem, FileName = fileName };

    public bool Contains(string? id) => id != null && _maps.ContainsKey(id);

    /// <summary>The map with this id. Throws <see cref="ArgumentException"/> for an unknown id.</summary>
    public CityMap Load(string id) =>
        id != null && _maps.TryGetValue(id, out var m) ? m : throw new ArgumentException($"Unknown map '{id}'.", nameof(id));

    /// <summary>True for a file name the catalogue lists: a ".json" file whose name does not start with "_" (such as the template <c>_template.json</c>).</summary>
    public static bool IsMapFile(string fileName) =>
        fileName.EndsWith(".json", StringComparison.Ordinal) && !fileName.StartsWith('_');

    /// <summary>Reads every listed map file in a folder (see <see cref="IsMapFile"/>; the file name without extension is the map id).</summary>
    public static MapCatalogue FromDirectory(string directory) =>
        new(Directory.GetFiles(directory, "*.json").Where(p => IsMapFile(Path.GetFileName(p)))
            .Select(p => (Path.GetFileNameWithoutExtension(p), File.ReadAllText(p))));
}
