using Godot;

namespace AdventurersGuild.Map;

/// <summary>
/// The small marks above a district label: the Headquarters star (owner 2026-12-29) and, chosen 2026-12-30, a small crate for a
/// player Storehouse and a small house for a player Safehouse. Drawn in a row centred on the label, 14 px apart, in the order star,
/// crate, house. Shared by both renderers; a district with none of them draws nothing and reserves no space.
/// </summary>
public static class HoldingMarks
{
    public const float Spacing = 14f;

    /// <summary>How many marks the district carries (0 to 3).</summary>
    public static int Count(DistrictDisplay? d) =>
        d == null ? 0 : (d.IsHeadquarters ? 1 : 0) + (d.HasStorehouse ? 1 : 0) + (d.HasSafehouse ? 1 : 0);

    /// <summary>Draws the marks of <paramref name="d"/> centred on <paramref name="at"/> (the point above the label).</summary>
    public static void Draw(CanvasItem canvas, DistrictDisplay d, Vector2 at, Color outline)
    {
        int n = Count(d);
        float x = at.X - (n - 1) * Spacing / 2f;
        if (d.IsHeadquarters) { Star(canvas, new Vector2(x, at.Y), 6f, outline); x += Spacing; }
        if (d.HasStorehouse) { Crate(canvas, new Vector2(x, at.Y), outline); x += Spacing; }
        if (d.HasSafehouse) House(canvas, new Vector2(x, at.Y), outline);
    }

    static void Star(CanvasItem canvas, Vector2 c, float r, Color outline)
    {
        var pts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float a = -Mathf.Pi / 2 + i * Mathf.Pi / 5;
            float rr = i % 2 == 0 ? r : r * 0.45f;
            pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
        }
        canvas.DrawColoredPolygon(pts, new Color("ffe08a"));
        var closed = new Vector2[pts.Length + 1];
        pts.CopyTo(closed, 0);
        closed[^1] = pts[0];
        canvas.DrawPolyline(closed, outline, 1f);
    }

    /// <summary>A Storehouse: a small tan crate with a cross.</summary>
    static void Crate(CanvasItem canvas, Vector2 c, Color outline)
    {
        var r = new Rect2(c - new Vector2(5, 5), new Vector2(10, 10));
        canvas.DrawRect(r, new Color("c49a5a"));
        canvas.DrawRect(r, outline, false, 1f);
        canvas.DrawLine(r.Position, r.End, outline, 1f);
        canvas.DrawLine(new Vector2(r.End.X, r.Position.Y), new Vector2(r.Position.X, r.End.Y), outline, 1f);
    }

    /// <summary>A Safehouse: a small house, pale walls with a dark roof.</summary>
    static void House(CanvasItem canvas, Vector2 c, Color outline)
    {
        var wall = new Rect2(c + new Vector2(-4, -1), new Vector2(8, 6));
        canvas.DrawRect(wall, new Color("9fb59a"));
        canvas.DrawRect(wall, outline, false, 1f);
        var roof = new[] { c + new Vector2(-6, -1), c + new Vector2(0, -7), c + new Vector2(6, -1) };
        canvas.DrawColoredPolygon(roof, new Color("5a4f44"));
        canvas.DrawPolyline(new[] { roof[0], roof[1], roof[2], roof[0] }, outline, 1f);
    }
}
