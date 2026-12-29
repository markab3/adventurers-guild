using System.Text.Json;

namespace AdventurersGuild.Core;

/// <summary>A point in map space (the coordinate system of the district data file).</summary>
public readonly record struct MapPoint(double X, double Y);

/// <summary>
/// One district of the city map: identity, display strings and a polygon. Pure data plus a hit test;
/// no game rules. See docs/design/data-model.md for the file format.
/// </summary>
public sealed class District
{
    const double Epsilon = 1e-9;

    public District(string id, string name, string shortName, string districtType,
        IReadOnlyList<MapPoint> polygon, MapPoint label)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("District id is empty.", nameof(id));
        if (polygon.Count < 3) throw new ArgumentException($"District '{id}' needs at least 3 points.", nameof(polygon));
        Id = id;
        Name = name;
        ShortName = string.IsNullOrEmpty(shortName) ? name : shortName;
        DistrictType = districtType;
        Polygon = polygon.ToArray();
        Label = label;
    }

    public string Id { get; }
    public string Name { get; }
    /// <summary>Label drawn on the map; falls back to <see cref="Name"/>.</summary>
    public string ShortName { get; }
    /// <summary>Free text type tag (for example "Market"). The set of types is not decided.</summary>
    public string DistrictType { get; }
    public IReadOnlyList<MapPoint> Polygon { get; }
    public MapPoint Label { get; }

    /// <summary>
    /// True when the point is inside the polygon or on its border. Works for concave polygons
    /// (even-odd rule). The border counts as inside so a tap exactly on an edge still hits;
    /// <see cref="CityMap.HitTest"/> resolves points shared by two districts.
    /// </summary>
    public bool Contains(double x, double y)
    {
        var p = Polygon;
        bool inside = false;
        for (int i = 0, j = p.Count - 1; i < p.Count; j = i++)
        {
            var a = p[j];
            var b = p[i];
            if (OnSegment(a, b, x, y)) return true;
            if ((a.Y > y) != (b.Y > y))
            {
                double xCross = (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X;
                if (x < xCross) inside = !inside;
            }
        }
        return inside;
    }

    static bool OnSegment(MapPoint a, MapPoint b, double x, double y)
    {
        double cross = (b.X - a.X) * (y - a.Y) - (b.Y - a.Y) * (x - a.X);
        double len = Math.Max(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
        if (Math.Abs(cross) > Epsilon * Math.Max(1.0, len)) return false;
        return x >= Math.Min(a.X, b.X) - Epsilon && x <= Math.Max(a.X, b.X) + Epsilon
            && y >= Math.Min(a.Y, b.Y) - Epsilon && y <= Math.Max(a.Y, b.Y) + Epsilon;
    }
}

/// <summary>A set of districts in one coordinate space of <see cref="Width"/> x <see cref="Height"/>.</summary>
public sealed class CityMap
{
    readonly Dictionary<string, District> _byId = new();

    public CityMap(double width, double height, IEnumerable<District> districts, string? name = null)
    {
        if (width <= 0 || height <= 0) throw new ArgumentException("Map size must be positive.");
        Width = width;
        Height = height;
        Name = name ?? "";
        var list = new List<District>();
        foreach (var d in districts)
        {
            if (!_byId.TryAdd(d.Id, d)) throw new FormatException($"Duplicate district id '{d.Id}'.");
            list.Add(d);
        }
        Districts = list;
    }

    public double Width { get; }
    public double Height { get; }
    /// <summary>Display name from the file's optional top-level "name" (empty when absent).</summary>
    public string Name { get; }
    /// <summary>Districts in file order.</summary>
    public IReadOnlyList<District> Districts { get; }

    public District? Find(string id) => _byId.TryGetValue(id, out var d) ? d : null;

    /// <summary>
    /// The district under a map-space point, or null. A point on a border shared by two districts
    /// belongs to the one listed first in the data file, so the result is deterministic.
    /// </summary>
    public District? HitTest(double x, double y)
    {
        foreach (var d in Districts)
            if (d.Contains(x, y)) return d;
        return null;
    }

    /// <summary>
    /// Parses the district file (format in docs/design/data-model.md). Throws
    /// <see cref="FormatException"/> for missing fields, too few points or duplicate ids.
    /// </summary>
    public static CityMap FromJson(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            double w = root.GetProperty("width").GetDouble();
            double h = root.GetProperty("height").GetDouble();
            var districts = new List<District>();
            foreach (var e in root.GetProperty("districts").EnumerateArray())
            {
                var pts = new List<MapPoint>();
                foreach (var p in e.GetProperty("polygon").EnumerateArray())
                    pts.Add(ReadPoint(p));
                string id = e.GetProperty("id").GetString() ?? "";
                string name = e.GetProperty("name").GetString() ?? "";
                string shortName = e.TryGetProperty("shortName", out var sn) ? sn.GetString() ?? "" : "";
                string type = e.GetProperty("type").GetString() ?? "";
                var label = ReadPoint(e.GetProperty("label"));
                districts.Add(new District(id, name, shortName, type, pts, label));
            }
            string mapName = root.TryGetProperty("name", out var nm) && nm.ValueKind == JsonValueKind.String ? nm.GetString() ?? "" : "";
            return new CityMap(w, h, districts, mapName);
        }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or JsonException
                                       or ArgumentException)
        {
            throw new FormatException("Invalid city map data: " + ex.Message, ex);
        }
    }

    static MapPoint ReadPoint(JsonElement e)
    {
        if (e.ValueKind != JsonValueKind.Array || e.GetArrayLength() != 2)
            throw new FormatException("A point must be an array [x, y].");
        return new MapPoint(e[0].GetDouble(), e[1].GetDouble());
    }
}

/// <summary>
/// Uniform scale-and-centre fit of a map into a view area (letterboxed, no pan or zoom).
/// Converts between map space and view space.
/// </summary>
public readonly record struct MapFit(double Scale, double OffsetX, double OffsetY)
{
    public static MapFit Compute(double mapW, double mapH, double viewW, double viewH)
    {
        if (mapW <= 0 || mapH <= 0 || viewW <= 0 || viewH <= 0) return new MapFit(1, 0, 0);
        double s = Math.Min(viewW / mapW, viewH / mapH);
        return new MapFit(s, (viewW - mapW * s) / 2, (viewH - mapH * s) / 2);
    }

    public MapPoint ToView(double mapX, double mapY) => new(mapX * Scale + OffsetX, mapY * Scale + OffsetY);
    public MapPoint ToMap(double viewX, double viewY) => new((viewX - OffsetX) / Scale, (viewY - OffsetY) / Scale);
}
