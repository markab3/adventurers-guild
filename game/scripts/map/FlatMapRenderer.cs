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

    const float HatchSpacing = 6f;
    const int LabelSize = 12;
    const int AgeSize = 9;

    readonly Dictionary<string, Vector2[]> _view = new();
    readonly Dictionary<string, Vector2[][]> _hatch = new();

    public void Prepare(MapScene scene)
    {
        _view.Clear();
        _hatch.Clear();
        foreach (var d in scene.Map.Districts)
        {
            var poly = d.Polygon.Select(p =>
            {
                var v = scene.Fit.ToView(p.X, p.Y);
                return new Vector2((float)v.X, (float)v.Y);
            }).ToArray();
            _view[d.Id] = poly;
            if (scene.Display.TryGetValue(d.Id, out var disp)
                && disp.Owner is DisplayOwner.Rival or DisplayOwner.Unknown)
                _hatch[d.Id] = BuildHatch(poly);
        }
    }

    public void Draw(CanvasItem canvas, MapScene scene)
    {
        if (_view.Count != scene.Map.Districts.Count) Prepare(scene);
        var font = ThemeDB.FallbackFont;

        foreach (var d in scene.Map.Districts)
        {
            var poly = _view[d.Id];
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
                    DrawHatch(canvas, d.Id, 1f);
                    break;
                case DisplayOwner.Unknown:
                    DrawHatch(canvas, d.Id, 0.5f);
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
        if (scene.SelectedId != null && _view.TryGetValue(scene.SelectedId, out var sel))
            canvas.DrawPolyline(Closed(sel), Ring, 3.2f, true);

        foreach (var d in scene.Map.Districts)
        {
            scene.Display.TryGetValue(d.Id, out var disp);
            var c = scene.Fit.ToView(d.Label.X, d.Label.Y);
            var at = new Vector2((float)c.X, (float)c.Y);
            DrawCentered(canvas, font, d.ShortName, at, LabelSize);
            string? sub = disp?.Owner switch
            {
                DisplayOwner.Unknown => "no information",
                DisplayOwner.Rival when disp.AgeLabel != null => $"last known: {disp.AgeLabel}",
                _ => null,
            };
            if (sub != null) DrawCentered(canvas, font, sub, at + new Vector2(0, 11), AgeSize);
            if (disp?.IsHeadquarters == true) DrawStar(canvas, at + new Vector2(0, -16), 6f);
        }
    }

    void DrawHatch(CanvasItem canvas, string id, float strength)
    {
        if (!_hatch.TryGetValue(id, out var lines)) return;
        canvas.DrawColoredPolygon(_view[id], new Color(0, 0, 0, 0.18f * strength));
        foreach (var l in lines)
            canvas.DrawPolyline(l, new Color(0, 0, 0, 0.35f * strength), 2f);
    }

    /// <summary>45 degree lines across the polygon's bounds, clipped to the polygon.</summary>
    static Vector2[][] BuildHatch(Vector2[] poly)
    {
        var rect = new Rect2(poly[0], Vector2.Zero);
        foreach (var p in poly) rect = rect.Expand(p);
        var result = new List<Vector2[]>();
        float step = HatchSpacing * Mathf.Sqrt2;
        var polyArr = poly;
        // Lines satisfy x - y = c, running down and to the right.
        float cMin = rect.Position.X - rect.End.Y;
        float cMax = rect.End.X - rect.Position.Y;
        for (float c = cMin; c <= cMax; c += step)
        {
            var a = new Vector2(c + rect.Position.Y, rect.Position.Y);
            var b = new Vector2(c + rect.End.Y, rect.End.Y);
            var clipped = Geometry2D.IntersectPolylineWithPolygon(new[] { a, b }, polyArr);
            foreach (var seg in clipped) result.Add(seg);
        }
        return result.ToArray();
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
