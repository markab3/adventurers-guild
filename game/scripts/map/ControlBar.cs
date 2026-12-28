using AdventurersGuild.Mock;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Map;

/// <summary>A dark trough with a filled part and a gold tick at <see cref="Threshold"/>.</summary>
public partial class ControlBar : Control
{
    public int Value { get; set; }
    public int Max { get; set; } = 100;
    public int Threshold { get; set; }

    public override void _Draw()
    {
        var r = new Rect2(Vector2.Zero, Size);
        DrawRect(r, new Color("171410"));
        if (Max > 0)
        {
            float w = r.Size.X * Mathf.Clamp(Value / (float)Max, 0f, 1f);
            DrawRect(new Rect2(0, 0, w, r.Size.Y), new Color(MockData.PlayerColor));
            float tx = r.Size.X * Mathf.Clamp(Threshold / (float)Max, 0f, 1f);
            DrawRect(new Rect2(tx - 1, -2, 2, r.Size.Y + 4), StoneTheme.Gold);
        }
        DrawRect(r, new Color("0d0b08"), false, 1f);
    }
}
