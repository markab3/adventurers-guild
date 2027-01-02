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
    /// <summary>The owner's in-world description of the district; empty when the owner wrote none (nothing is shown).</summary>
    public string Flavor { get; init; } = "";
    /// <summary>Optional relative height hint (the data file uses 0 to 100). Decoration; no rule uses it.</summary>
    public double? Elevation { get; init; }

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

/// <summary>A named line on the map (a city wall).</summary>
public sealed record MapLine(string Id, IReadOnlyList<MapPoint> Points);

/// <summary>A city gate: a point on a wall inside the district that contains it.</summary>
public sealed record MapGate(string Id, string Name, string DistrictId, MapPoint Point);

/// <summary>A marker such as the bridge or the lighthouse (<see cref="Kind"/>), inside or on the border of a district.</summary>
public sealed record MapMarker(string Kind, string Name, string DistrictId, MapPoint Point);

/// <summary>
/// Map decoration with NO gameplay effect (docs/design/data-model.md): sea polygons, the river centre line and width,
/// city walls, gates, markers and cliff polylines. Every list is empty when the file has none.
/// </summary>
public sealed class MapDecoration
{
    public IReadOnlyList<IReadOnlyList<MapPoint>> Sea { get; init; } = Array.Empty<IReadOnlyList<MapPoint>>();
    public IReadOnlyList<MapPoint> River { get; init; } = Array.Empty<MapPoint>();
    public double RiverWidth { get; init; }
    public IReadOnlyList<MapLine> Walls { get; init; } = Array.Empty<MapLine>();
    public IReadOnlyList<MapGate> Gates { get; init; } = Array.Empty<MapGate>();
    public IReadOnlyList<MapMarker> Markers { get; init; } = Array.Empty<MapMarker>();
    public IReadOnlyList<IReadOnlyList<MapPoint>> Cliffs { get; init; } = Array.Empty<IReadOnlyList<MapPoint>>();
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
    /// <summary>The file's "id" (city file format, docs/city-files.md); empty for a legacy file without one.</summary>
    public string Id { get; init; } = "";
    /// <summary>The file's optional "author" (free text, empty when absent). Not used by the game.</summary>
    public string Author { get; init; } = "";
    /// <summary>The file's optional "notes" (free text for the editor of the file, empty when absent). Not used by the game.</summary>
    public string Notes { get; init; } = "";
    /// <summary>The file's optional "mock": true, marking placeholder data. Not used by any rule.</summary>
    public bool Mock { get; init; }
    /// <summary>Districts in file order.</summary>
    public IReadOnlyList<District> Districts { get; }
    /// <summary>Sea, river, walls, gates, markers and cliffs; decoration only.</summary>
    public MapDecoration Decoration { get; init; } = new();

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

    Dictionary<string, IReadOnlyList<string>>? _neighbours;

    /// <summary>
    /// The districts that share a border with <paramref name="districtId"/>: some edge of one polygon overlaps an edge of the other along
    /// a stretch of positive length (touching at a single corner does not count). In file order, never the district itself; empty for an
    /// unknown id. Used by the perks "neighbours" (docs/features/district-rewards.md). Pure geometry, computed once per map.
    /// </summary>
    public IReadOnlyList<string> Neighbours(string districtId)
    {
        if (_neighbours == null)
        {
            var map = new Dictionary<string, IReadOnlyList<string>>();
            foreach (var a in Districts)
                map[a.Id] = Districts.Where(b => b.Id != a.Id && SharesBorder(a, b)).Select(b => b.Id).ToList();
            _neighbours = map;
        }
        return _neighbours.TryGetValue(districtId, out var n) ? n : Array.Empty<string>();
    }

    static bool SharesBorder(District a, District b)
    {
        var pa = a.Polygon;
        var pb = b.Polygon;
        for (int i = 0; i < pa.Count; i++)
            for (int j = 0; j < pb.Count; j++)
                if (EdgesOverlap(pa[i], pa[(i + 1) % pa.Count], pb[j], pb[(j + 1) % pb.Count])) return true;
        return false;
    }

    /// <summary>True when segments a1-a2 and b1-b2 are collinear and overlap along a length greater than a tiny tolerance.</summary>
    static bool EdgesOverlap(MapPoint a1, MapPoint a2, MapPoint b1, MapPoint b2)
    {
        const double eps = 1e-6;
        double dx = a2.X - a1.X, dy = a2.Y - a1.Y;
        double len = Math.Sqrt(dx * dx + dy * dy);
        if (len < eps) return false;
        // Both ends of b must lie on the line through a.
        double d1 = Math.Abs(dx * (b1.Y - a1.Y) - dy * (b1.X - a1.X)) / len;
        double d2 = Math.Abs(dx * (b2.Y - a1.Y) - dy * (b2.X - a1.X)) / len;
        if (d1 > eps || d2 > eps) return false;
        // Project onto a's direction: overlap of [0, len] and [t1, t2].
        double t1 = ((b1.X - a1.X) * dx + (b1.Y - a1.Y) * dy) / len;
        double t2 = ((b2.X - a1.X) * dx + (b2.Y - a1.Y) * dy) / len;
        double lo = Math.Max(0, Math.Min(t1, t2)), hi = Math.Min(len, Math.Max(t1, t2));
        return hi - lo > eps;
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
                string flavor = e.TryGetProperty("flavor", out var fl) && fl.ValueKind == JsonValueKind.String ? fl.GetString() ?? "" : "";
                double? elevation = e.TryGetProperty("elevation", out var el) && el.ValueKind == JsonValueKind.Number ? el.GetDouble() : null;
                districts.Add(new District(id, name, shortName, type, pts, label) { Flavor = flavor, Elevation = elevation });
            }
            string mapName = root.TryGetProperty("name", out var nm) && nm.ValueKind == JsonValueKind.String ? nm.GetString() ?? "" : "";
            return new CityMap(w, h, districts, mapName)
            {
                Decoration = ReadDecoration(root),
                Id = OptionalString(root, "id"),
                Author = OptionalString(root, "author"),
                Notes = OptionalString(root, "notes"),
                Mock = root.TryGetProperty("mock", out var mk) && mk.ValueKind == JsonValueKind.True,
            };
        }
        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or JsonException
                                       or ArgumentException)
        {
            throw new FormatException("Invalid city map data: " + ex.Message, ex);
        }
    }

    static string OptionalString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var e) && e.ValueKind == JsonValueKind.String ? e.GetString() ?? "" : "";

    static List<MapPoint> ReadPoints(JsonElement e) => e.EnumerateArray().Select(ReadPoint).ToList();

    static IEnumerable<JsonElement> Items(JsonElement root, string name) =>
        root.TryGetProperty(name, out var a) && a.ValueKind == JsonValueKind.Array ? a.EnumerateArray() : Enumerable.Empty<JsonElement>();

    static MapDecoration ReadDecoration(JsonElement root)
    {
        double riverWidth = 0;
        var river = new List<MapPoint>();
        if (root.TryGetProperty("river", out var r) && r.ValueKind == JsonValueKind.Object)
        {
            riverWidth = r.GetProperty("width").GetDouble();
            river = ReadPoints(r.GetProperty("points"));
        }
        return new MapDecoration
        {
            Sea = Items(root, "sea").Select(s => (IReadOnlyList<MapPoint>)ReadPoints(s)).ToList(),
            River = river,
            RiverWidth = riverWidth,
            Walls = Items(root, "walls").Select(w => new MapLine(w.GetProperty("id").GetString() ?? "", ReadPoints(w.GetProperty("points")))).ToList(),
            Gates = Items(root, "gates").Select(g => new MapGate(g.GetProperty("id").GetString() ?? "", g.GetProperty("name").GetString() ?? "",
                g.GetProperty("districtId").GetString() ?? "", ReadPoint(g.GetProperty("point")))).ToList(),
            Markers = Items(root, "markers").Select(m => new MapMarker(m.GetProperty("kind").GetString() ?? "", m.GetProperty("name").GetString() ?? "",
                m.GetProperty("districtId").GetString() ?? "", ReadPoint(m.GetProperty("point")))).ToList(),
            Cliffs = Items(root, "cliffs").Select(c => (IReadOnlyList<MapPoint>)ReadPoints(c)).ToList(),
        };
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
