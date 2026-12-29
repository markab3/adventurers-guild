using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// The green upward arrow on the Guild row's level-up button. Drawn in code (no image file). Ignores input so the
/// button underneath receives the tap. Look is chosen, owner may change.
/// </summary>
public partial class GreenUpArrow : Control
{
    public static readonly Color Green = new("3fcf5e");
    static readonly Color Outline = new("0d3a17");

    public GreenUpArrow()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    public override void _Draw()
    {
        float w = Size.X, h = Size.Y;
        // Arrow occupies the middle 60% of the button.
        float x0 = w * 0.2f, x1 = w * 0.8f, y0 = h * 0.18f, y1 = h * 0.82f;
        float cx = (x0 + x1) / 2f, headBottom = y0 + (y1 - y0) * 0.5f;
        float shaft = (x1 - x0) * 0.17f;
        var outline = new[]
        {
            new Vector2(cx, y0), new Vector2(x1, headBottom), new Vector2(cx + shaft, headBottom),
            new Vector2(cx + shaft, y1), new Vector2(cx - shaft, y1), new Vector2(cx - shaft, headBottom),
            new Vector2(x0, headBottom), new Vector2(cx, y0),
        };
        // Filled as a head triangle and a shaft rectangle (a concave polygon is not triangulated reliably).
        DrawColoredPolygon(new[] { new Vector2(cx, y0), new Vector2(x1, headBottom), new Vector2(x0, headBottom) }, Green);
        DrawRect(new Rect2(cx - shaft, headBottom - 1, shaft * 2, y1 - headBottom + 1), Green);
        DrawPolyline(outline, Outline, 2f, true);
    }
}

/// <summary>
/// One of the three circles next to a skill on the level-up screen: empty ring (level not held), filled dark blue
/// (held and saved) or filled dark blue with a gold ring (taken on this screen, not saved yet).
/// </summary>
public partial class SkillCircle : Control
{
    public enum CircleState { Empty, Held, Draft }

    public static readonly Color DarkBlue = new("1b2d7d");

    CircleState _state;

    /// <summary>Also mirrored to the node meta "state" ("empty", "held", "draft") for tests.</summary>
    public CircleState State
    {
        get => _state;
        set
        {
            _state = value;
            SetMeta("state", value.ToString().ToLowerInvariant());
            QueueRedraw();
        }
    }

    public SkillCircle()
    {
        CustomMinimumSize = new Vector2(28, 28);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        SetMeta("state", "empty");
    }

    public override void _Draw()
    {
        var centre = Size / 2f;
        float r = Mathf.Min(Size.X, Size.Y) / 2f - 4f;
        var edge = new Color("0d0b08");
        if (_state == CircleState.Empty)
        {
            DrawArc(centre, r, 0, Mathf.Tau, 32, new Color(0.85f, 0.8f, 0.69f, 0.85f), 2f, true);
            return;
        }
        DrawCircle(centre, r, DarkBlue);
        DrawArc(centre, r, 0, Mathf.Tau, 32, edge, 2f, true);
        if (_state == CircleState.Draft)
            DrawArc(centre, r + 3f, 0, Mathf.Tau, 32, new Color("d2ad55"), 2.5f, true);
    }
}
