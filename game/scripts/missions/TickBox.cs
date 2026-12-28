using Godot;

namespace AdventurersGuild.Missions;

/// <summary>Small carved box that shows a gold tick when <see cref="Checked"/>. Drawn in code, ignores input.</summary>
public partial class TickBox : Control
{
    bool _checked;

    public bool Checked
    {
        get => _checked;
        set { _checked = value; QueueRedraw(); }
    }

    public TickBox()
    {
        CustomMinimumSize = new Vector2(28, 28);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("14110d"));
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("0d0b08"), false, 2);
        if (!_checked) return;
        var gold = new Color("ffd76a");
        float w = Size.X, h = Size.Y;
        DrawPolyline(new[] { new Vector2(w * 0.2f, h * 0.55f), new Vector2(w * 0.42f, h * 0.76f), new Vector2(w * 0.8f, h * 0.24f) }, gold, 3, true);
    }
}
