using Godot;

namespace AdventurersGuild.Missions;

/// <summary>
/// Placeholder hooded-figure portrait drawn in code (no image files), after the mockups. The colour
/// pairs are look-and-feel placeholders; a real character portrait system is not designed.
/// </summary>
public partial class PortraitView : Control
{
    static readonly (string Bg, string Skin)[] Palettes =
    {
        ("3a5a7a", "c9a98a"), ("6a3a3a", "d2b08f"), ("3a6a4a", "b98e6a"),
        ("5a4a7a", "d8b99a"), ("7a6a3a", "a8805e"), ("4a4a4a", "c4a483"),
    };

    public int Index { get; set; }

    public PortraitView()
    {
        CustomMinimumSize = new Vector2(48, 56);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var (bg, skin) = Palettes[((Index % Palettes.Length) + Palettes.Length) % Palettes.Length];
        float sx = Size.X / 48f, sy = Size.Y / 56f;
        Vector2 P(float x, float y) => new(x * sx, y * sy);
        var dark = new Color("1b1712");

        DrawRect(new Rect2(Vector2.Zero, Size), new Color(bg));
        DrawRect(new Rect2(P(0, 30), new Vector2(48 * sx, 26 * sy)), new Color(0, 0, 0, 0.25f));
        // Shoulders.
        DrawColoredPolygon(new[] { P(4, 56), P(6, 44), P(14, 38), P(24, 36), P(34, 38), P(42, 44), P(44, 56) }, new Color("241f19"));
        // Hood.
        DrawColoredPolygon(new[] { P(10, 30), P(10, 16), P(16, 8), P(24, 6), P(32, 8), P(38, 16), P(38, 30), P(30, 20), P(24, 20), P(18, 20) }, dark);
        // Face.
        var face = new Vector2[16];
        for (int i = 0; i < face.Length; i++)
        {
            float a = Mathf.Tau * i / face.Length;
            face[i] = P(24 + 9 * Mathf.Cos(a), 28 + 11 * Mathf.Sin(a));
        }
        DrawColoredPolygon(face, new Color(skin));
        // Mask band over the eyes.
        DrawRect(new Rect2(P(16, 26), new Vector2(16 * sx, 3 * sy)), new Color(0, 0, 0, 0.55f));
        // Frame.
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("0d0b08"), false, 2);
    }
}
