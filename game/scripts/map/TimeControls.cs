using AdventurersGuild.Core;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Map;

/// <summary>
/// Pause, Play and 2x buttons floating at the top right of the map. Mutually exclusive (one
/// ButtonGroup, the selected one looks pressed in). They set <see cref="TimeState.Speed"/>, which the
/// game clock (<see cref="GameClock"/>, ticked by Main) reads at once; the pressed look follows the speed
/// however it was set (button or code). Buttons stop mouse input, so a touch on them never reaches the map.
/// Glyphs are drawn in code (no font dependency). Chosen, owner may change; not tested on a device.
/// </summary>
public partial class TimeControls : PanelContainer
{
    /// <summary>Button side in viewport pixels (touch target, at least 44).</summary>
    public const int ButtonSize = 44;

    public TimeState State { get; } = new();

    Button _pause = null!, _play = null!, _fast = null!;

    public override void _Ready()
    {
        // Semi-opaque stone backing so the buttons stay readable over any district colour.
        AddThemeStyleboxOverride("panel", Backing());

        var row = new HBoxContainer { Name = "Row" };
        row.AddThemeConstantOverride("separation", 4);
        AddChild(row);

        var group = new ButtonGroup();
        _pause = MakeButton(row, group, "PauseButton", "Pause", TimeSpeed.Paused);
        _play = MakeButton(row, group, "PlayButton", "Play", TimeSpeed.Play);
        _fast = MakeButton(row, group, "FastButton", "Double speed", TimeSpeed.Double);
        Sync();
        State.SpeedChanged += _ => Sync();
    }

    static StyleBoxFlat Backing()
    {
        var s = StoneTheme.Raised(StoneTheme.StoneDark, 4);
        s.BgColor = new Color(StoneTheme.StoneDark, 0.78f);
        return s;
    }

    Button MakeButton(Container row, ButtonGroup group, string name, string tip, TimeSpeed speed)
    {
        var b = new Button
        {
            Name = name,
            TooltipText = tip,
            ToggleMode = true,
            ButtonGroup = group,
            CustomMinimumSize = new Vector2(ButtonSize, ButtonSize),
            MouseFilter = MouseFilterEnum.Stop,
            FocusMode = FocusModeEnum.None,
        };
        b.AddChild(new TimeGlyph { Name = "Glyph", Speed = speed });
        b.Pressed += () => State.Set(speed);
        row.AddChild(b);
        return b;
    }

    void Sync()
    {
        _pause.SetPressedNoSignal(State.Speed == TimeSpeed.Paused);
        _play.SetPressedNoSignal(State.Speed == TimeSpeed.Play);
        _fast.SetPressedNoSignal(State.Speed == TimeSpeed.Double);
        foreach (var b in new[] { _pause, _play, _fast }) b.GetNode<Control>("Glyph").QueueRedraw();
    }

    /// <summary>The selected speed as an int (Paused 0, Play 1, Double 2); GDScript tests cannot read the C# State object.</summary>
    public int SpeedValue => (int)State.Speed;

    /// <summary>How many buttons are pressed in; always 1 (for tests).</summary>
    public int PressedCount =>
        (_pause.ButtonPressed ? 1 : 0) + (_play.ButtonPressed ? 1 : 0) + (_fast.ButtonPressed ? 1 : 0);
}

/// <summary>Draws the pause bars, one triangle or two triangles, centred in its parent button.</summary>
public partial class TimeGlyph : Control
{
    public TimeSpeed Speed;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    public override void _Draw()
    {
        var c = Size / 2 + (GetParent() is Button { ButtonPressed: true } ? new Vector2(0, 1) : Vector2.Zero);
        var col = GetParent() is Button { ButtonPressed: true } ? Ui.StoneTheme.Gold : Ui.StoneTheme.Parchment;
        switch (Speed)
        {
            case TimeSpeed.Paused:
                DrawRect(new Rect2(c.X - 8, c.Y - 9, 5, 18), col);
                DrawRect(new Rect2(c.X + 3, c.Y - 9, 5, 18), col);
                break;
            case TimeSpeed.Play:
                Tri(c.X - 6, c.Y, col);
                break;
            default:
                Tri(c.X - 11, c.Y, col);
                Tri(c.X - 1, c.Y, col);
                break;
        }
    }

    void Tri(float x, float cy, Color col) =>
        DrawColoredPolygon(new[] { new Vector2(x, cy - 9), new Vector2(x + 12, cy), new Vector2(x, cy + 9) }, col);

}
