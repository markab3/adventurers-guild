using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Godot;

namespace AdventurersGuild.Map;

/// <summary>
/// Placeholder look from the approved mockups: flat polygons, owner colour overlay (saturation by
/// control for the player), diagonal hatching for stale or unknown information, dark borders, a
/// gold ring on the selection. Colours and opacities are look choices (chosen, owner may change).
/// Geometry is cached in map space and transformed by the camera on every draw. Labels keep a fixed
/// pixel size and are hidden when they do not fit inside their district or would overlap a more
/// important label, so zooming in reveals more of them.
/// </summary>
public sealed class FlatMapRenderer : IMapRenderer
{
    static readonly Color BaseNeutral = new("7a7264");
    static readonly Color BaseUnknown = new("3f3b35");
    static readonly Color TerritoryBorder = new("d9b3ff");
    static readonly Color Edge = new("1a1712");
    static readonly Color Ring = new("ffe08a");
    static readonly Color LabelColor = new("f1e8d0");
    static readonly Color LabelOutline = new("0d0b08");

    /// <summary>Hatch spacing in map units (the hatch grows and shrinks with the zoom).</summary>
    const float HatchSpacing = 8f;
    /// <summary>Below this zoom the hatch lines are left out (the darker fill remains).</summary>
    const double HatchMinScale = 0.45;
    const int LabelSize = 12;
    const int AgeSize = 9;

    sealed record Cache(Vector2[] Poly, Rect2 Bounds, Vector2[][] Hatch, float Area);

    readonly Dictionary<string, Cache> _cache = new();

    public void Prepare(MapScene scene)
    {
        _cache.Clear();
        foreach (var d in scene.Map.Districts)
        {
            var poly = d.Polygon.Select(p => new Vector2((float)p.X, (float)p.Y)).ToArray();
            var rect = new Rect2(poly[0], Vector2.Zero);
            foreach (var p in poly) rect = rect.Expand(p);
            var hatch = scene.Display.TryGetValue(d.Id, out var disp)
                        && (disp.Owner == DisplayOwner.Unknown || (disp.Owner == DisplayOwner.Rival && disp.AgeLabel != null))
                ? BuildHatch(poly, rect)
                : Array.Empty<Vector2[]>();
            _cache[d.Id] = new Cache(poly, rect, hatch, Mathf.Abs(PolyArea(poly)));
        }
    }

    public void Draw(CanvasItem canvas, MapScene scene)
    {
        if (_cache.Count != scene.Map.Districts.Count) Prepare(scene);
        var font = ThemeDB.FallbackFont;
        var fit = scene.Fit;
        float s = (float)fit.Scale;
        var offset = new Vector2((float)fit.OffsetX, (float)fit.OffsetY);
        var viewRect = new Rect2(Vector2.Zero, scene.ViewSize).Grow(8);

        Vector2 ToView(Vector2 p) => p * s + offset;
        Vector2[] ToViewAll(Vector2[] pts)
        {
            var r = new Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++) r[i] = ToView(pts[i]);
            return r;
        }

        var visible = new List<(District D, Cache C, Vector2[] View)>();
        foreach (var d in scene.Map.Districts)
        {
            var c = _cache[d.Id];
            var vb = new Rect2(ToView(c.Bounds.Position), c.Bounds.Size * s);
            if (!viewRect.Intersects(vb)) continue;
            visible.Add((d, c, ToViewAll(c.Poly)));
        }

        foreach (var (d, c, poly) in visible)
        {
            scene.Display.TryGetValue(d.Id, out var disp);
            var owner = disp?.Owner ?? DisplayOwner.Neutral;

            canvas.DrawColoredPolygon(poly, owner == DisplayOwner.Unknown ? BaseUnknown : BaseNeutral);

            switch (owner)
            {
                case DisplayOwner.You:
                    // Saturation grows with control (mock scale, open question in main-ui.md).
                    float t = disp!.ControlMax > 0 ? Mathf.Clamp(disp.Control / (float)disp.ControlMax, 0f, 1f) : 0f;
                    canvas.DrawColoredPolygon(poly, new Color(disp.OwnerColor, 0.1f + t * 0.78f));
                    break;
                case DisplayOwner.Rival:
                    canvas.DrawColoredPolygon(poly, new Color(disp!.OwnerColor, 0.42f));
                    // Hatched only when the information is older than today (the snapshot is dated); fresh intel is drawn plain.
                    if (disp.AgeLabel != null) DrawHatch(canvas, c, poly, 1f, s, offset);
                    break;
                case DisplayOwner.Unknown:
                    DrawHatch(canvas, c, poly, 0.5f, s, offset);
                    break;
            }

            if (owner == DisplayOwner.You)
            {
                if (disp!.IsTerritory)
                    canvas.DrawPolyline(Closed(poly), TerritoryBorder, 2.4f, true);
                else
                    DrawDashed(canvas, poly, TerritoryBorder, 1.2f);
            }
            canvas.DrawPolyline(Closed(poly), Edge, 1.3f, true);
        }

        // Selection ring above all fills and borders.
        if (scene.SelectedId != null && _cache.TryGetValue(scene.SelectedId, out var sel))
            canvas.DrawPolyline(Closed(ToViewAll(sel.Poly)), Ring, 3.2f, true);

        DrawLabels(canvas, scene, font, visible, ToView);
    }

    void DrawLabels(CanvasItem canvas, MapScene scene, Font font,
        List<(District D, Cache C, Vector2[] View)> visible, Func<Vector2, Vector2> toView)
    {
        var infos = new Dictionary<string, (Vector2 At, string? Sub, bool Hq)>();
        var candidates = new List<LabelCandidate>();
        foreach (var (d, c, poly) in visible)
        {
            scene.Display.TryGetValue(d.Id, out var disp);
            var at = toView(new Vector2((float)d.Label.X, (float)d.Label.Y));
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

            bool fits = poly.Length >= 3
                && Corners(rect).All(p => Geometry2D.IsPointInPolygon(p, poly));
            float ownerRank = disp?.Owner switch { DisplayOwner.You => 5e8f, DisplayOwner.Rival => 2e8f, _ => 0f };
            float priority = (disp?.IsHeadquarters == true ? 1e9f : 0f) + (hq ? 1e8f : 0f) + ownerRank
                + c.Area * (float)(scene.Fit.Scale * scene.Fit.Scale);
            candidates.Add(new LabelCandidate(d.Id, rect.Position.X, rect.Position.Y, rect.Size.X, rect.Size.Y, fits, priority));
        }

        foreach (var id in LabelPlacement.Choose(candidates))
        {
            var (at, sub, hq) = infos[id];
            var d = scene.Map.Find(id)!;
            DrawCentered(canvas, font, d.ShortName, at, LabelSize);
            if (sub != null) DrawCentered(canvas, font, sub, at + new Vector2(0, 11), AgeSize);
            if (hq) HoldingMarks.Draw(canvas, scene.Display[id], at + new Vector2(0, -16), LabelOutline);
        }
    }

    static Vector2[] Corners(Rect2 r) => new[]
    {
        r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y),
    };

    static void DrawHatch(CanvasItem canvas, Cache c, Vector2[] viewPoly, float strength, float scale, Vector2 offset)
    {
        canvas.DrawColoredPolygon(viewPoly, new Color(0, 0, 0, 0.18f * strength));
        if (scale < HatchMinScale) return;
        float w = Mathf.Clamp(2f * scale, 1f, 3f);
        foreach (var l in c.Hatch)
        {
            var v = new Vector2[l.Length];
            for (int i = 0; i < l.Length; i++) v[i] = l[i] * scale + offset;
            canvas.DrawPolyline(v, new Color(0, 0, 0, 0.35f * strength), w);
        }
    }

    /// <summary>45 degree lines across the polygon's bounds (map space), clipped to the polygon.</summary>
    static Vector2[][] BuildHatch(Vector2[] poly, Rect2 rect)
    {
        var result = new List<Vector2[]>();
        float step = HatchSpacing * Mathf.Sqrt2;
        // Lines satisfy x - y = c, running down and to the right.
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

    static void DrawDashed(CanvasItem canvas, Vector2[] poly, Color color, float width)
    {
        for (int i = 0; i < poly.Length; i++)
            canvas.DrawDashedLine(poly[i], poly[(i + 1) % poly.Length], color, width, 4f);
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
        canvas.DrawStringOutline(font, pos, text, HorizontalAlignment.Left, -1, size, 3, LabelOutline);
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
