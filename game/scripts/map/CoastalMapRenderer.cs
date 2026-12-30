using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AdventurersGuild.Core;
using Godot;

namespace AdventurersGuild.Map;

/// <summary>
/// The coastal medieval city look (owner: "I like water and walls."; the river "makes the map more immersive").
/// Everything is procedural: no imported art, no copyrighted assets. All colours, sizes and the building texture are
/// look choices (chosen, owner may change). Decoration (sea, river, walls, gates, markers, cliffs) comes from
/// <see cref="CityMap.Decoration"/> and has NO effect on taps: the layers are <see cref="Node2D"/>s (they take no input)
/// and <see cref="MapView"/> alone decides what a tap selects, from the district polygons.
///
/// How it stays cheap on a phone: the picture is split into layers that are drawn once in map space and only moved and
/// scaled by the camera (Godot keeps the recorded draw commands, so pan and zoom cost no redraw):
/// back (open ground outside the wall, sea, shore, waves), land (district land and building texture), districts (owner colours, hatching, borders,
/// selection ring), overlay (river, bridge, cliffs, walls, towers, gates, lighthouse). Only the labels are redrawn on
/// every pan or zoom step, because they keep a fixed pixel size. The back, land and overlay layers are redrawn only when
/// the map changes; the districts layer when the display data or the selection changes, or the zoom moves to another
/// step (so thin lines keep a constant pixel width).
/// </summary>
public sealed class CoastalMapRenderer : IMapRenderer
{
    // ---- colours (chosen, owner may change) ----
    static readonly Color SeaDeep = new("2e6c92");
    static readonly Color SeaShallow = new("8cc3d6");
    static readonly Color Foam = new("eef6f4");
    static readonly Color RiverBody = new("4b8fc2");
    static readonly Color RiverEdge = new("1f4f78");
    static readonly Color RiverGlint = new("9cccea");
    // Open ground: the land outside the wall (owner statement 2026-12-30: land to the south-east and a margin of land between
    // the wall and the map edge). A slightly greener, darker tone than the city parchment.
    static readonly Color GroundBase = new("c6c893");
    static readonly Color GroundField = new("d4d29b");
    static readonly Color GroundFieldDark = new("b9c186");
    static readonly Color GroundInk = new("8f9d58");
    static readonly Color FurrowInk = new("9d9c63");
    static readonly Color WallBody = new("b6ad9b");
    static readonly Color WallEdge = new("2e2a24");
    static readonly Color WallTop = new("dcd5c3");
    static readonly Color CliffInk = new("4e3f31");
    static readonly Color BaseUnknown = new("2f2b26");
    static readonly Color TerritoryBorder = new("d9b3ff");
    static readonly Color Edge = new("1a1712");
    static readonly Color Ring = new("ffe08a");
    static readonly Color LabelColor = new("f6eed8");
    static readonly Color LabelOutline = new("0d0b08");

    /// <summary>Hatch spacing in map units.</summary>
    const float HatchSpacing = 8f;
    const int LabelSize = 12;
    const int AgeSize = 9;
    /// <summary>Zoom steps of the districts layer: a new step redraws it (so a line keeps about the same pixel width).</summary>
    const double ZoomStep = 1.25;

    sealed record Building(Vector2[] Poly, Color Colour);

    sealed class Geo
    {
        public Vector2[] Poly = Array.Empty<Vector2>();
        public Rect2 Bounds;
        public float Area;
        public Color Land;
        public Building[] Buildings = Array.Empty<Building>();
        public Vector2[][]? Hatch;
    }

    readonly Dictionary<string, Geo> _geo = new();
    readonly Dictionary<string, long> _counters = new();
    CityMap? _map;
    Vector2[][] _sea = Array.Empty<Vector2[]>();

    CanvasItem? _host;
    MapLayer? _back, _land, _districts, _overlay, _labels;
    MapScene? _scene;
    object? _builtDisplay;
    string? _builtSelection;
    int _builtStep = int.MinValue;
    bool _staticDirty = true;
    bool _districtsDirty = true;

    public long Counter(string name) => _counters.TryGetValue(name, out var v) ? v : 0;

    void Count(string name, long by = 1) => _counters[name] = Counter(name) + by;

    // ---------------------------------------------------------------- lifecycle

    public void Prepare(MapScene scene)
    {
        // Called on every resize too: the geometry only depends on the map, so only a new map rebuilds it.
        if (ReferenceEquals(_map, scene.Map) && _geo.Count == scene.Map.Districts.Count)
        {
            _districtsDirty = true;
            return;
        }
        var sw = Stopwatch.StartNew();
        _map = scene.Map;
        _geo.Clear();
        foreach (var d in scene.Map.Districts) _geo[d.Id] = BuildGeo(d);
        _sea = scene.Map.Decoration.Sea.Select(ToV).ToArray();
        _staticDirty = true;
        _districtsDirty = true;
        Count("geometry_builds");
        Count("geometry_us", sw.ElapsedTicks * 1_000_000 / Stopwatch.Frequency);
    }

    public void Detach()
    {
        foreach (var l in new[] { _back, _land, _districts, _overlay, _labels })
            if (l != null && GodotObject.IsInstanceValid(l)) { l.GetParent()?.RemoveChild(l); l.QueueFree(); }
        _back = _land = _districts = _overlay = _labels = null;
        _host = null;
        _builtDisplay = null;
    }

    void EnsureLayers(CanvasItem host)
    {
        if (_host == host && _back != null && GodotObject.IsInstanceValid(_back)) return;
        Detach();
        _host = host;
        MapLayer Add(string name, Action<CanvasItem> painter, bool behind = false)
        {
            var l = new MapLayer { Name = name, Painter = painter, ShowBehindParent = behind };
            host.AddChild(l);
            return l;
        }
        _back = Add("SeaLayer", PaintBack, behind: true);
        _land = Add("LandLayer", PaintLand);
        _districts = Add("DistrictLayer", PaintDistricts);
        _overlay = Add("DecorationLayer", PaintOverlay);
        _labels = Add("LabelLayer", PaintLabels);
        _staticDirty = true;
        _districtsDirty = true;
    }

    public void Draw(CanvasItem canvas, MapScene scene)
    {
        if (!ReferenceEquals(_map, scene.Map) || _geo.Count != scene.Map.Districts.Count) Prepare(scene);
        EnsureLayers(canvas);
        _scene = scene;
        Count("draw_calls");

        float s = (float)scene.Fit.Scale;
        var offset = new Vector2((float)scene.Fit.OffsetX, (float)scene.Fit.OffsetY);
        foreach (var l in new[] { _back!, _land!, _districts!, _overlay! })
        {
            l.Position = offset;
            l.Scale = new Vector2(s, s);
        }

        if (_staticDirty)
        {
            _back!.QueueRedraw();
            _land!.QueueRedraw();
            _overlay!.QueueRedraw();
            _staticDirty = false;
        }

        int step = (int)Math.Round(Math.Log(Math.Max(scene.Fit.Scale, 1e-6)) / Math.Log(ZoomStep));
        if (_districtsDirty || !ReferenceEquals(_builtDisplay, scene.Display) || _builtSelection != scene.SelectedId || step != _builtStep)
        {
            _districts!.QueueRedraw();
            _builtDisplay = scene.Display;
            _builtSelection = scene.SelectedId;
            _builtStep = step;
            _districtsDirty = false;
        }

        _labels!.QueueRedraw();   // fixed pixel size: redrawn on every pan or zoom step
    }

    // ---------------------------------------------------------------- geometry (once per map)

    static Vector2[] ToV(IReadOnlyList<MapPoint> pts) => pts.Select(p => new Vector2((float)p.X, (float)p.Y)).ToArray();

    static uint Hash(string s)
    {
        uint h = 2166136261;
        foreach (var ch in s) { h ^= ch; h *= 16777619; }
        return h;
    }

    static Geo BuildGeo(District d)
    {
        var poly = ToV(d.Polygon);
        var rect = new Rect2(poly[0], Vector2.Zero);
        foreach (var p in poly) rect = rect.Expand(p);
        var g = new Geo { Poly = poly, Bounds = rect, Area = Mathf.Abs(PolyArea(poly)) };
        float lift = d.Elevation is { } e && e > 50 ? Mathf.Clamp((float)(e - 50) / 50f, 0f, 1f) * 0.16f : 0f;
        g.Land = LandColour(d.DistrictType).Lerp(Colors.White, lift);
        g.Buildings = BuildBuildings(d, poly, rect);
        return g;
    }

    static Color LandColour(string type) => type switch
    {
        "Park" => new Color("cdd6a6"),
        "Military" or "Civic" or "Gate" => new Color("d3ccbb"),
        "Slums" => new Color("cfc09e"),
        "Docks" or "Warehouses" or "Craft" => new Color("d9cca9"),
        _ => new Color("e4d8b6"),
    };

    static Color[] RoofPalette(string type) => type switch
    {
        "Slums" => new[] { new Color("8c7b66"), new Color("7a6a58"), new Color("6e6354") },
        "Noble" or "Temple" or "Academy" => new[] { new Color("d6c8a6"), new Color("c2b08a"), new Color("a8b0b4") },
        "Warehouses" or "Docks" or "Craft" => new[] { new Color("9a8b78"), new Color("8a7d6c"), new Color("a2917a") },
        "Military" or "Civic" or "Gate" => new[] { new Color("a29c90"), new Color("8f897d"), new Color("b0aa9e") },
        "Market" => new[] { new Color("c8785a"), new Color("d5a24a"), new Color("b86a4a"), new Color("c9b38a") },
        "Inns" => new[] { new Color("b5875e"), new Color("a77852"), new Color("c4a47c") },
        "Park" => new[] { new Color("7f9b5a"), new Color("6c8a4c"), new Color("8aa764") },
        _ => new[] { new Color("c4a47c"), new Color("b08a62"), new Color("a9795a"), new Color("9b9488") },
    };

    /// <summary>
    /// Building texture: a slightly rotated grid of small roofs with streets left out, deterministic per district.
    /// Parks get small round tree crowns instead. A roof is kept only if it lies well inside the district and away from the label.
    /// </summary>
    static Building[] BuildBuildings(District d, Vector2[] poly, Rect2 bounds)
    {
        var rng = new Random((int)(Hash(d.Id) & 0x7fffffff));
        var palette = RoofPalette(d.DistrictType);
        bool park = d.DistrictType == "Park";
        var result = new List<Building>();
        var label = new Vector2((float)d.Label.X, (float)d.Label.Y);
        float angle = (rng.Next(70) - 35) / 100f;
        var ax = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        var ay = new Vector2(-ax.Y, ax.X);
        var centre = bounds.GetCenter();
        float half = bounds.Size.Length() / 2f;
        float stepU = park ? 17f : 15f, stepV = park ? 17f : 13f;
        for (float u = -half; u <= half; u += stepU)
        {
            for (float v = -half; v <= half; v += stepV)
            {
                int iu = (int)Math.Round(u / stepU), iv = (int)Math.Round(v / stepV);
                if (!park && (Mod(iu, 5) == 4 || Mod(iv, 4) == 3)) continue;   // streets
                if (rng.NextDouble() < (park ? 0.55 : 0.2)) continue;
                var p = centre + ax * (u + (float)(rng.NextDouble() - 0.5) * 2.5f) + ay * (v + (float)(rng.NextDouble() - 0.5) * 2.5f);
                if (!bounds.HasPoint(p) || p.DistanceTo(label) < 22f) continue;
                float w = park ? 5f + (float)rng.NextDouble() * 3f : 6f + (float)rng.NextDouble() * 5f;
                float h = park ? w : 5f + (float)rng.NextDouble() * 3f;
                float mw = w / 2f + 2.5f, mh = h / 2f + 2.5f;
                if (!Geometry2D.IsPointInPolygon(p, poly)
                    || !Geometry2D.IsPointInPolygon(p + ax * mw + ay * mh, poly)
                    || !Geometry2D.IsPointInPolygon(p - ax * mw + ay * mh, poly)
                    || !Geometry2D.IsPointInPolygon(p + ax * mw - ay * mh, poly)
                    || !Geometry2D.IsPointInPolygon(p - ax * mw - ay * mh, poly)) continue;
                var colour = palette[rng.Next(palette.Length)].Lerp(Colors.Black, (float)rng.NextDouble() * 0.12f);
                Vector2[] shape;
                if (park)
                {
                    shape = new Vector2[8];
                    for (int i = 0; i < 8; i++) shape[i] = p + new Vector2(Mathf.Cos(i * Mathf.Pi / 4), Mathf.Sin(i * Mathf.Pi / 4)) * (w / 2f);
                }
                else
                {
                    shape = new[] { p - ax * (w / 2) - ay * (h / 2), p + ax * (w / 2) - ay * (h / 2), p + ax * (w / 2) + ay * (h / 2), p - ax * (w / 2) + ay * (h / 2) };
                }
                result.Add(new Building(shape, colour));
            }
        }
        return result.ToArray();
    }

    static int Mod(int a, int m) => ((a % m) + m) % m;

    // ---------------------------------------------------------------- painters

    long NowTicks() => Stopwatch.GetTimestamp();

    void Timed(string name, long start)
    {
        Count(name + "_builds");
        Count(name + "_us", (Stopwatch.GetTimestamp() - start) * 1_000_000 / Stopwatch.Frequency);
    }

    /// <summary>Sea, soft shoreline (wide translucent bands, then a foam line) and wave marks. Coast edges only: the map frame gets no shore.</summary>
    void PaintBack(CanvasItem c)
    {
        if (_map == null) return;
        long t0 = NowTicks();
        double w = _map.Width, h = _map.Height;
        bool OnFrame(Vector2 a, Vector2 b) =>
            (a.X <= 0.01f && b.X <= 0.01f) || (a.Y <= 0.01f && b.Y <= 0.01f)
            || (a.X >= w - 0.01 && b.X >= w - 0.01) || (a.Y >= h - 0.01 && b.Y >= h - 0.01);

        // Open ground under everything: the margin and the south-east beyond the wall; the sea and the districts cover the rest.
        DrawGround(c, w, h);
        foreach (var sea in _sea)
            if (sea.Length >= 3) c.DrawColoredPolygon(sea, SeaDeep);

        // Wave marks: short wavy strokes scattered over the sea (deterministic).
        var rng = new Random(7);
        int placed = 0;
        for (int tries = 0; tries < 900 && placed < 150; tries++)
        {
            var p = new Vector2((float)(rng.NextDouble() * w), (float)(rng.NextDouble() * h));
            if (!_sea.Any(s => s.Length >= 3 && Geometry2D.IsPointInPolygon(p, s))) continue;
            var pts = new Vector2[7];
            for (int i = 0; i < pts.Length; i++) pts[i] = p + new Vector2(i * 3.2f, Mathf.Sin(i * 1.1f) * 1.7f);
            c.DrawPolyline(pts, new Color(1, 1, 1, 0.16f), 1.2f, true);
            placed++;
        }

        // Shore: runs of coast edges (not on the frame), drawn as widening translucent bands, then foam.
        foreach (var sea in _sea)
        {
            var run = new List<Vector2>();
            void Flush()
            {
                if (run.Count >= 2)
                {
                    var line = run.ToArray();
                    c.DrawPolyline(line, new Color(SeaShallow, 0.16f), 34f, true);
                    c.DrawPolyline(line, new Color(SeaShallow, 0.22f), 22f, true);
                    c.DrawPolyline(line, new Color(SeaShallow, 0.34f), 11f, true);
                    c.DrawPolyline(line, new Color(Foam, 0.7f), 2f, true);
                }
                run.Clear();
            }
            for (int i = 0; i < sea.Length; i++)
            {
                var a = sea[i];
                var b = sea[(i + 1) % sea.Length];
                if (OnFrame(a, b)) { Flush(); continue; }
                if (run.Count == 0) run.Add(a);
                run.Add(b);
            }
            Flush();
        }
        Timed("back", t0);
    }

    /// <summary>
    /// The land outside the wall as open ground: a flat tone, grass tufts and a scatter of ploughed field plots (procedural,
    /// seeded, so the same every time). Nothing is drawn on a district, on the sea, on the river or near the wall. It has no
    /// effect on taps: only the district polygons select.
    /// </summary>
    void DrawGround(CanvasItem c, double w, double h)
    {
        c.DrawRect(new Rect2(0, 0, (float)w, (float)h), GroundBase);
        var districts = _geo.Values.ToArray();
        var walls = _map!.Decoration.Walls.Select(x => ToV(x.Points)).ToArray();
        var river = ToV(_map.Decoration.River);
        float riverClear = (float)_map.Decoration.RiverWidth / 2f;

        bool Free(Vector2 p, float clearance)
        {
            if (p.X < 4 || p.Y < 4 || p.X > w - 4 || p.Y > h - 4) return false;
            foreach (var g in districts)
                if (g.Bounds.Grow(clearance).HasPoint(p) && (Geometry2D.IsPointInPolygon(p, g.Poly) || PolyDist(g.Poly, p) < clearance)) return false;
            foreach (var s in _sea)
                if (s.Length >= 3 && Geometry2D.IsPointInPolygon(p, s)) return false;
            foreach (var wl in walls)
                if (LineDist(wl, p) < clearance + 6f) return false;
            return river.Length < 2 || LineDist(river, p) >= clearance + riverClear;
        }

        var rng = new Random(23);
        // Grass tufts: three short strokes each.
        int tufts = 0;
        for (int tries = 0; tries < 2600 && tufts < 700; tries++)
        {
            var p = new Vector2((float)(rng.NextDouble() * w), (float)(rng.NextDouble() * h));
            if (!Free(p, 8f)) continue;
            for (int k = -1; k <= 1; k++)
                c.DrawLine(p + new Vector2(k * 2.2f, 0), p + new Vector2(k * 3.4f, -4.5f - (float)rng.NextDouble() * 2.5f), new Color(GroundInk, 0.7f), 1.1f, true);
            tufts++;
        }
        // Field plots: a rotated rectangle in a lighter or darker tone, with furrows and a hedge line.
        int fields = 0;
        var fieldCentres = new List<Vector2>();
        for (int tries = 0; tries < 700 && fields < 60; tries++)
        {
            var centre = new Vector2((float)(rng.NextDouble() * w), (float)(rng.NextDouble() * h));
            float hw = 26f + (float)rng.NextDouble() * 34f, hh = 16f + (float)rng.NextDouble() * 22f;
            float ang = ((float)rng.NextDouble() - 0.5f) * 0.7f;
            var t = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            var n = new Vector2(-t.Y, t.X);
            var corners = new[] { centre - t * hw - n * hh, centre + t * hw - n * hh, centre + t * hw + n * hh, centre - t * hw + n * hh };
            bool ok = Free(centre, 12f) && corners.All(q => Free(q, 12f)) && Free(centre + t * hw * 0.5f, 12f) && Free(centre - t * hw * 0.5f, 12f);
            // plots do not overlap each other (the previous plots' centres)
            if (!ok || fieldCentres.Any(f => f.DistanceTo(centre) < 58f)) { continue; }
            fieldCentres.Add(centre);
            c.DrawColoredPolygon(corners, rng.NextDouble() < 0.5 ? GroundField : GroundFieldDark);
            for (float d = -hh + 3f; d < hh - 1f; d += 4.5f)
                c.DrawLine(centre - t * (hw - 1.5f) + n * d, centre + t * (hw - 1.5f) + n * d, new Color(FurrowInk, 0.4f), 1f, true);
            c.DrawPolyline(new[] { corners[0], corners[1], corners[2], corners[3], corners[0] }, new Color(GroundInk, 0.8f), 1.6f, true);
            fields++;
        }
        Count("ground_tufts", tufts);
        Count("ground_fields", fields);
    }

    static float LineDist(Vector2[] line, Vector2 p)
    {
        float best = float.MaxValue;
        for (int i = 0; i + 1 < line.Length; i++)
            best = Mathf.Min(best, Geometry2D.GetClosestPointToSegment(p, line[i], line[i + 1]).DistanceTo(p));
        return best;
    }

    static float PolyDist(Vector2[] poly, Vector2 p)
    {
        float best = float.MaxValue;
        for (int i = 0; i < poly.Length; i++)
            best = Mathf.Min(best, Geometry2D.GetClosestPointToSegment(p, poly[i], poly[(i + 1) % poly.Length]).DistanceTo(p));
        return best;
    }

    /// <summary>District land in a parchment or stone tone with a building texture and a light shade on high ground.</summary>
    void PaintLand(CanvasItem c)
    {
        if (_map == null) return;
        long t0 = NowTicks();
        foreach (var d in _map.Districts)
        {
            var g = _geo[d.Id];
            c.DrawColoredPolygon(g.Poly, g.Land);
            foreach (var b in g.Buildings)
            {
                if (d.DistrictType == "Park")
                {
                    c.DrawColoredPolygon(b.Poly, b.Colour);
                    continue;
                }
                var shadow = new Vector2[b.Poly.Length];
                for (int i = 0; i < shadow.Length; i++) shadow[i] = b.Poly[i] + new Vector2(1.3f, 1.3f);
                c.DrawColoredPolygon(shadow, new Color(0.15f, 0.1f, 0.05f, 0.35f));
                c.DrawColoredPolygon(b.Poly, b.Colour);
            }
        }
        Timed("land", t0);
    }

    /// <summary>Owner colours, hatching for old rival information and unknown districts, thin dark borders, the selection ring.</summary>
    void PaintDistricts(CanvasItem c)
    {
        if (_map == null || _scene == null) return;
        long t0 = NowTicks();
        var scene = _scene;
        float s = (float)Math.Max(scene.Fit.Scale, 1e-6);
        float px(float screenPixels) => screenPixels / s;

        foreach (var d in _map.Districts)
        {
            var g = _geo[d.Id];
            scene.Display.TryGetValue(d.Id, out var disp);
            var owner = disp?.Owner ?? DisplayOwner.Neutral;
            switch (owner)
            {
                case DisplayOwner.You:
                    float t = disp!.ControlMax > 0 ? Mathf.Clamp(disp.Control / (float)disp.ControlMax, 0f, 1f) : 0f;
                    c.DrawColoredPolygon(g.Poly, new Color(disp.OwnerColor, 0.1f + t * 0.78f));
                    break;
                case DisplayOwner.Rival:
                    c.DrawColoredPolygon(g.Poly, new Color(disp!.OwnerColor, 0.42f));
                    if (disp.AgeLabel != null) DrawHatch(c, g, 1f, px(1.6f));
                    break;
                case DisplayOwner.Unknown:
                    c.DrawColoredPolygon(g.Poly, new Color(BaseUnknown, 0.36f));
                    DrawHatch(c, g, 0.45f, px(1.6f));
                    break;
            }
            var closed = Closed(g.Poly);
            if (owner == DisplayOwner.You)
            {
                if (disp!.IsTerritory) c.DrawPolyline(closed, TerritoryBorder, px(2.4f), true);
                else for (int i = 0; i < g.Poly.Length; i++)
                        c.DrawDashedLine(g.Poly[i], g.Poly[(i + 1) % g.Poly.Length], TerritoryBorder, px(1.2f), px(4f));
            }
            c.DrawPolyline(closed, new Color(Edge, 0.9f), px(1.1f), true);
        }

        if (scene.SelectedId != null && _geo.TryGetValue(scene.SelectedId, out var sel))
            c.DrawPolyline(Closed(sel.Poly), Ring, px(3.2f), true);
        Timed("district", t0);
    }

    static void DrawHatch(CanvasItem c, Geo g, float strength, float width)
    {
        c.DrawColoredPolygon(g.Poly, new Color(0, 0, 0, 0.18f * strength));
        g.Hatch ??= BuildHatch(g.Poly, g.Bounds);
        foreach (var l in g.Hatch) c.DrawPolyline(l, new Color(0, 0, 0, 0.4f * strength), width);
    }

    /// <summary>River, bridge, cliff hatching, walls with towers, gates and the lighthouse.</summary>
    void PaintOverlay(CanvasItem c)
    {
        if (_map == null) return;
        long t0 = NowTicks();
        var deco = _map.Decoration;

        // River: wide wavy blue band with a darker edge, from the north to the sea.
        Vector2[] river = Array.Empty<Vector2>();
        if (deco.River.Count >= 2)
        {
            river = WavyRiver(ToV(deco.River), (float)deco.RiverWidth);
            float rw = (float)Math.Max(deco.RiverWidth, 2);
            c.DrawPolyline(river, RiverEdge, rw + 5f, true);
            c.DrawPolyline(river, RiverBody, rw, true);
            c.DrawPolyline(river, new Color(RiverGlint, 0.45f), rw * 0.3f, true);
            c.DrawCircle(river[^1], (rw + 5f) / 2f, RiverEdge);
            c.DrawCircle(river[^1], rw / 2f, RiverBody);
        }

        // Cliffs: dark base line with short strokes pointing inland.
        foreach (var cliff in deco.Cliffs)
            DrawCliff(c, ToV(cliff));

        // Bridge across the river at its marker.
        foreach (var m in deco.Markers.Where(m => m.Kind == "bridge"))
            DrawBridge(c, new Vector2((float)m.Point.X, (float)m.Point.Y), ToV(deco.River), (float)deco.RiverWidth);

        // Walls: thick stone line, towers along it, gates on it.
        var gatePoints = deco.Gates.Select(g => new Vector2((float)g.Point.X, (float)g.Point.Y)).ToArray();
        var walls = deco.Walls.Select(w => ToV(w.Points)).ToArray();
        foreach (var w in walls)
        {
            c.DrawPolyline(w, new Color(0f, 0f, 0f, 0.14f), 22f, true);   // soft shadow on the open ground
            c.DrawPolyline(w, WallEdge, 12.5f, true);
            c.DrawPolyline(w, WallBody, 8.4f, true);
            c.DrawPolyline(w, new Color(WallTop, 0.8f), 2f, true);
        }
        foreach (var w in walls) DrawTowers(c, w, gatePoints);
        foreach (var p in gatePoints) DrawGate(c, p, walls);

        foreach (var m in deco.Markers.Where(m => m.Kind == "lighthouse"))
            DrawLighthouse(c, new Vector2((float)m.Point.X, (float)m.Point.Y));
        Timed("overlay", t0);
    }

    static Vector2[] WavyRiver(Vector2[] src, float width)
    {
        // Extend the mouth a little into the sea, then resample and push each sample sideways by a small sum of sines.
        var line = src.ToList();
        var last = line[^1];
        var dir = (last - line[^2]).Normalized();
        line.Add(last + dir * 14f);
        var samples = new List<(Vector2 P, float S)>();
        float arc = 0;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            var a = line[i];
            var b = line[i + 1];
            float len = a.DistanceTo(b);
            int n = Math.Max(1, (int)Math.Ceiling(len / 5f));
            for (int k = 0; k < n; k++) samples.Add((a.Lerp(b, k / (float)n), arc + len * k / n));
            arc += len;
        }
        samples.Add((line[^1], arc));
        var result = new Vector2[samples.Count];
        for (int i = 0; i < samples.Count; i++)
        {
            var prev = samples[Math.Max(0, i - 1)].P;
            var next = samples[Math.Min(samples.Count - 1, i + 1)].P;
            var tangent = (next - prev).Normalized();
            var normal = new Vector2(-tangent.Y, tangent.X);
            float s = samples[i].S;
            float amp = width * 0.11f;
            result[i] = samples[i].P + normal * amp * (Mathf.Sin(s / 12f) + 0.55f * Mathf.Sin(s / 4.9f + 1.3f));
        }
        return result;
    }

    static Vector2 NearestTangent(Vector2[] line, Vector2 p)
    {
        float best = float.MaxValue;
        var tangent = Vector2.Right;
        for (int i = 0; i + 1 < line.Length; i++)
        {
            var q = Geometry2D.GetClosestPointToSegment(p, line[i], line[i + 1]);
            float d = q.DistanceTo(p);
            if (d < best && line[i].DistanceTo(line[i + 1]) > 0.01f) { best = d; tangent = (line[i + 1] - line[i]).Normalized(); }
        }
        return tangent;
    }

    static Vector2[] Quad(Vector2 centre, Vector2 t, Vector2 n, float halfT, float halfN) => new[]
    {
        centre - t * halfT - n * halfN, centre + t * halfT - n * halfN, centre + t * halfT + n * halfN, centre - t * halfT + n * halfN,
    };

    static void Block(CanvasItem c, Vector2 centre, Vector2 t, Vector2 n, float halfT, float halfN, Color fill)
    {
        c.DrawColoredPolygon(Quad(centre, t, n, halfT + 1.4f, halfN + 1.4f), WallEdge);
        c.DrawColoredPolygon(Quad(centre, t, n, halfT, halfN), fill);
    }

    static void DrawBridge(CanvasItem c, Vector2 at, Vector2[] river, float riverWidth)
    {
        var t = NearestTangent(river, at);
        var n = new Vector2(-t.Y, t.X);
        float halfAcross = riverWidth / 2f + 11f;   // along the normal: across the river, onto both banks
        c.DrawColoredPolygon(Quad(at, t, n, 6.5f, halfAcross + 1.6f), new Color("3a2f24"));
        c.DrawColoredPolygon(Quad(at, t, n, 5f, halfAcross), new Color("c3b393"));
        c.DrawLine(at - t * 4.2f - n * halfAcross, at - t * 4.2f + n * halfAcross, new Color("6d5e47"), 1.4f, true);
        c.DrawLine(at + t * 4.2f - n * halfAcross, at + t * 4.2f + n * halfAcross, new Color("6d5e47"), 1.4f, true);
        for (int i = -3; i <= 3; i++)
            c.DrawLine(at + n * (i * halfAcross / 3.5f) - t * 4.5f, at + n * (i * halfAcross / 3.5f) + t * 4.5f, new Color("8e7e62"), 0.9f);
    }

    void DrawCliff(CanvasItem c, Vector2[] line)
    {
        if (line.Length < 2) return;
        c.DrawPolyline(line, new Color(CliffInk, 0.9f), 2.6f, true);
        var rng = new Random(11 + line.Length);
        float carry = 0;
        for (int i = 0; i + 1 < line.Length; i++)
        {
            var a = line[i];
            var b = line[i + 1];
            float len = a.DistanceTo(b);
            if (len < 0.01f) continue;
            var t = (b - a) / len;
            var n = new Vector2(-t.Y, t.X);
            float d = carry;
            for (; d < len; d += 6f)
            {
                var p = a + t * d;
                // Strokes point inland: away from the sea.
                var sign = _seaContains(p + n * 6f) ? -1f : 1f;
                float l = 7f + (float)rng.NextDouble() * 6f;
                c.DrawLine(p, p + n * sign * l + t * 1.5f, new Color(CliffInk, 0.75f), 1.5f, true);
            }
            carry = d - len;
        }
    }

    bool _seaContains(Vector2 p) => _sea.Any(s => s.Length >= 3 && Geometry2D.IsPointInPolygon(p, s));

    static void DrawTowers(CanvasItem c, Vector2[] wall, Vector2[] gates)
    {
        float next = 55f, arc = 0;
        for (int i = 0; i + 1 < wall.Length; i++)
        {
            var a = wall[i];
            var b = wall[i + 1];
            float len = a.DistanceTo(b);
            if (len < 0.01f) continue;
            var t = (b - a) / len;
            var n = new Vector2(-t.Y, t.X);
            while (next <= arc + len)
            {
                var p = a + t * (next - arc);
                if (!gates.Any(g => g.DistanceTo(p) < 34f))
                {
                    Block(c, p, t, n, 6.5f, 6.5f, new Color("a39b88"));
                    c.DrawColoredPolygon(Quad(p, t, n, 3f, 3f), new Color("c7bfac"));
                }
                next += 105f;
            }
            arc += len;
        }
        // Corner towers at both ends of each wall and wherever the wall turns by more than about 20 degrees.
        var corners = new List<Vector2> { wall[0], wall[^1] };
        for (int i = 1; i + 1 < wall.Length; i++)
        {
            var d1 = (wall[i] - wall[i - 1]).Normalized();
            var d2 = (wall[i + 1] - wall[i]).Normalized();
            if (d1.Dot(d2) < 0.94f && wall[i].DistanceTo(wall[i - 1]) > 1f && wall[i + 1].DistanceTo(wall[i]) > 1f) corners.Add(wall[i]);
        }
        foreach (var p in corners)
        {
            if (gates.Any(g => g.DistanceTo(p) < 34f)) continue;
            Block(c, p, Vector2.Right, Vector2.Down, 7.5f, 7.5f, new Color("a39b88"));
        }
    }

    static void DrawGate(CanvasItem c, Vector2 p, Vector2[][] walls)
    {
        var t = Vector2.Right;
        float best = float.MaxValue;
        foreach (var w in walls)
        {
            float d = float.MaxValue;
            for (int i = 0; i + 1 < w.Length; i++) d = Mathf.Min(d, Geometry2D.GetClosestPointToSegment(p, w[i], w[i + 1]).DistanceTo(p));
            if (d < best) { best = d; t = NearestTangent(w, p); }
        }
        var n = new Vector2(-t.Y, t.X);
        // Two flanking towers, the gatehouse between them, a dark passage through the wall with a gold portcullis.
        Block(c, p - t * 16f, t, n, 8f, 9.5f, new Color("a39b88"));
        Block(c, p + t * 16f, t, n, 8f, 9.5f, new Color("a39b88"));
        Block(c, p, t, n, 10f, 8f, new Color("b9b09d"));
        c.DrawColoredPolygon(Quad(p, t, n, 4f, 8f), new Color("231d16"));
        for (int i = -1; i <= 1; i++)
            c.DrawLine(p + n * (i * 4f) - t * 3.4f, p + n * (i * 4f) + t * 3.4f, new Color("d2ad55"), 1.1f);
    }

    static void DrawLighthouse(CanvasItem c, Vector2 p)
    {
        c.DrawCircle(p + new Vector2(0, -24f), 22f, new Color(1f, 0.9f, 0.55f, 0.18f));
        c.DrawCircle(p + new Vector2(0, -24f), 12f, new Color(1f, 0.9f, 0.55f, 0.22f));
        var outline = new[] { p + new Vector2(-7.5f, 3f), p + new Vector2(7.5f, 3f), p + new Vector2(4.5f, -22f), p + new Vector2(-4.5f, -22f) };
        c.DrawColoredPolygon(outline, WallEdge);
        c.DrawColoredPolygon(new[] { p + new Vector2(-6f, 2f), p + new Vector2(6f, 2f), p + new Vector2(3.8f, -21f), p + new Vector2(-3.8f, -21f) }, new Color("f1ecdf"));
        c.DrawColoredPolygon(new[] { p + new Vector2(-5.3f, -6f), p + new Vector2(5.3f, -6f), p + new Vector2(4.6f, -11f), p + new Vector2(-4.6f, -11f) }, new Color("c0443a"));
        c.DrawColoredPolygon(new[] { p + new Vector2(-4.2f, -16f), p + new Vector2(4.2f, -16f), p + new Vector2(3.8f, -21f), p + new Vector2(-3.8f, -21f) }, new Color("c0443a"));
        c.DrawRect(new Rect2(p + new Vector2(-4f, -27f), new Vector2(8f, 6f)), new Color("ffd45a"));
        c.DrawColoredPolygon(new[] { p + new Vector2(-5.5f, -27f), p + new Vector2(5.5f, -27f), p + new Vector2(0, -33f) }, new Color("7a2f29"));
    }

    // ---------------------------------------------------------------- labels (view space, every pan or zoom step)

    void PaintLabels(CanvasItem c)
    {
        if (_map == null || _scene == null) return;
        long t0 = NowTicks();
        var scene = _scene;
        var font = ThemeDB.FallbackFont;
        float s = (float)scene.Fit.Scale;
        var offset = new Vector2((float)scene.Fit.OffsetX, (float)scene.Fit.OffsetY);
        var viewRect = new Rect2(Vector2.Zero, scene.ViewSize).Grow(8);
        Vector2 ToView(Vector2 p) => p * s + offset;

        var infos = new Dictionary<string, (Vector2 At, string? Sub, bool Hq)>();
        var candidates = new List<LabelCandidate>();
        foreach (var d in _map.Districts)
        {
            var g = _geo[d.Id];
            var vb = new Rect2(ToView(g.Bounds.Position), g.Bounds.Size * s);
            if (!viewRect.Intersects(vb)) continue;
            var poly = new Vector2[g.Poly.Length];
            for (int i = 0; i < poly.Length; i++) poly[i] = ToView(g.Poly[i]);
            scene.Display.TryGetValue(d.Id, out var disp);
            var at = ToView(new Vector2((float)d.Label.X, (float)d.Label.Y));
            string? sub = disp?.Owner switch
            {
                DisplayOwner.Unknown => "no information",
                DisplayOwner.Rival when disp.AgeLabel != null => $"last known: {disp.AgeLabel}",
                _ => null,
            };
            bool hq = HoldingMarks.Count(disp) > 0;   // the star and the holding marks need room above the label
            infos[d.Id] = (at, sub, hq);

            float w = font.GetStringSize(d.ShortName, HorizontalAlignment.Left, -1, LabelSize).X;
            if (sub != null) w = Mathf.Max(w, font.GetStringSize(sub, HorizontalAlignment.Left, -1, AgeSize).X);
            float top = at.Y - 9 - (hq ? 14 : 0);
            float height = (sub != null ? 29 : 17) + (hq ? 14 : 0);
            var rect = new Rect2(at.X - w / 2 - 3, top, w + 6, height);
            bool fits = poly.Length >= 3 && Corners(rect).All(p => Geometry2D.IsPointInPolygon(p, poly));
            float ownerRank = disp?.Owner switch { DisplayOwner.You => 5e8f, DisplayOwner.Rival => 2e8f, _ => 0f };
            float priority = (disp?.IsHeadquarters == true ? 1e9f : 0f) + (hq ? 1e8f : 0f) + ownerRank + g.Area * s * s;
            candidates.Add(new LabelCandidate(d.Id, rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y, fits, priority));
        }

        foreach (var id in LabelPlacement.Choose(candidates))
        {
            var (at, sub, hq) = infos[id];
            var d = scene.Map.Find(id)!;
            DrawCentered(c, font, d.ShortName, at, LabelSize);
            if (sub != null) DrawCentered(c, font, sub, at + new Vector2(0, 11), AgeSize);
            if (hq) HoldingMarks.Draw(c, scene.Display[id], at + new Vector2(0, -16), LabelOutline);
        }
        Count("label_passes");
        Count("label_us", (Stopwatch.GetTimestamp() - t0) * 1_000_000 / Stopwatch.Frequency);
    }

    // ---------------------------------------------------------------- small helpers

    static Vector2[] Corners(Rect2 r) => new[]
    {
        r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y),
    };

    static Vector2[][] BuildHatch(Vector2[] poly, Rect2 rect)
    {
        var result = new List<Vector2[]>();
        float step = HatchSpacing * Mathf.Sqrt2;
        float cMin = rect.Position.X - rect.End.Y;
        float cMax = rect.End.X - rect.Position.Y;
        for (float c = cMin; c <= cMax; c += step)
        {
            var a = new Vector2(c + rect.Position.Y, rect.Position.Y);
            var b = new Vector2(c + rect.End.Y, rect.End.Y);
            foreach (var seg in Geometry2D.IntersectPolylineWithPolygon(new[] { a, b }, poly)) result.Add(seg);
        }
        return result.ToArray();
    }

    static float PolyArea(Vector2[] p)
    {
        float a = 0;
        for (int i = 0; i < p.Length; i++)
        {
            var q = p[(i + 1) % p.Length];
            a += p[i].X * q.Y - q.X * p[i].Y;
        }
        return a / 2f;
    }

    static Vector2[] Closed(Vector2[] poly)
    {
        var r = new Vector2[poly.Length + 1];
        poly.CopyTo(r, 0);
        r[^1] = poly[0];
        return r;
    }

    static void DrawCentered(CanvasItem canvas, Font font, string text, Vector2 at, int size)
    {
        var w = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        var pos = new Vector2(at.X - w / 2f, at.Y + size * 0.35f);
        canvas.DrawStringOutline(font, pos, text, HorizontalAlignment.Left, -1, size, 4, LabelOutline);
        canvas.DrawString(font, pos, text, HorizontalAlignment.Left, -1, size, LabelColor);
    }

    static void DrawStar(CanvasItem canvas, Vector2 c, float r)
    {
        var pts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = -Mathf.Pi / 2 + i * Mathf.Pi / 5;
            float rr = i % 2 == 0 ? r : r * 0.45f;
            pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
        }
        canvas.DrawColoredPolygon(pts, new Color("ffe08a"));
        canvas.DrawPolyline(Closed(pts), LabelOutline, 1f);
    }
}
