using AdventurersGuild.Core;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Map;

/// <summary>
/// Pause, Play and 2x glyphs floating at the top right of the map, with no visible box, border or button
/// background (owner 2026-12-29: "Time controls have boxy buttons behind the symbols. Can those not show?").
/// Each glyph sits on an invisible 48 x 48 hit area (a toggle Button with empty styleboxes in every state), the
/// three side by side on one line. Mutually exclusive (one ButtonGroup); the selected one is drawn gold with a gold
/// underline bar, the others pale stone, all with a dark shadow. They set <see cref="TimeState.Speed"/>, which the
/// game clock (<see cref="GameClock"/>, ticked by Main) reads at once; the selected look follows the speed however
/// it was set (button or code). The root and the buttons stop mouse input, so a touch never reaches the map.
/// Glyphs are drawn in code (no font dependency). Chosen, owner may change; not tested on a device.
/// </summary>
public partial class TimeControls : Control
{
    /// <summary>Hit area width and height in viewport pixels (at least 44).</summary>
    public const int ButtonSize = 48;

    public TimeState State { get; } = new();

    Button _pause = null!, _play = null!, _fast = null!;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;

        var row = new HBoxContainer { Name = "Row", MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 0);
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(row);

        var group = new ButtonGroup();
        _pause = MakeButton(row, group, "PauseButton", "Pause", TimeSpeed.Paused);
        _play = MakeButton(row, group, "PlayButton", "Play", TimeSpeed.Play);
        _fast = MakeButton(row, group, "FastButton", "Double speed", TimeSpeed.Double);
        Sync();
        State.SpeedChanged += _ => Sync();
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
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Stop,
            FocusMode = FocusModeEnum.None,
        };
        // No box in any state: the glyph is the only thing drawn.
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
            b.AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        var glyph = new TimeGlyph { Name = "Glyph", Speed = speed };
        b.AddChild(glyph);
        b.ButtonDown += () => glyph.SetDown(true);
        b.ButtonUp += () => glyph.SetDown(false);
        b.Pressed += () => { State.Set(speed); Sync(); };   // Sync: a locked state (game over) ignores the press, the toggle snaps back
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

/// <summary>
/// Draws the pause bars, one triangle or two triangles centred in its parent hit area, with a dark shadow.
/// Selected: gold with a gold underline bar. Unselected: pale stone. While a finger is down: slightly larger and brighter.
/// </summary>
public partial class TimeGlyph : Control
{
    static readonly Color Pale = new("cfc7b4");
    static readonly Color Shadow = new(0f, 0f, 0f, 0.6f);

    public TimeSpeed Speed;
    bool _down;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        // Anchors AND offsets: SetAnchorsPreset alone keeps the current offsets, and the glyph is created while its button
        // is still 0 x 0, so it stayed 0 x 0 and was drawn centred on the button's top left corner (bug report 2027-01-01).
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    public void SetDown(bool down)
    {
        _down = down;
        QueueRedraw();
    }

    public override void _Draw()
    {
        bool selected = GetParent() is Button { ButtonPressed: true };
        var col = selected ? StoneTheme.Gold : Pale;
        if (_down) col = col.Lightened(0.35f);
        float k = _down ? 1.18f : 1f;
        var c = Size / 2 - new Vector2(0, 2);
        Shape(c + new Vector2(1, 1.5f), k, Shadow, 1.5f);
        Shape(c, k, col, 0f);
        if (selected)
        {
            var bar = new Rect2(c.X - 11 * k, c.Y + 13 * k, 22 * k, 3);
            DrawRect(new Rect2(bar.Position + new Vector2(1, 1.5f), bar.Size), Shadow);
            DrawRect(bar, StoneTheme.Gold);
        }
    }

    // grow expands the shape (used for the shadow) so it reads as a soft outline.
    void Shape(Vector2 c, float k, Color col, float grow)
    {
        switch (Speed)
        {
            case TimeSpeed.Paused:
                DrawRect(new Rect2(c.X - 8 * k - grow, c.Y - 9 * k - grow, 5 * k + 2 * grow, 18 * k + 2 * grow), col);
                DrawRect(new Rect2(c.X + 3 * k - grow, c.Y - 9 * k - grow, 5 * k + 2 * grow, 18 * k + 2 * grow), col);
                break;
            case TimeSpeed.Play:
                Tri(c.X - 6 * k, c.Y, k, col, grow);
                break;
            default:
                Tri(c.X - 11 * k, c.Y, k, col, grow);
                Tri(c.X - 1 * k, c.Y, k, col, grow);
                break;
        }
    }

    void Tri(float x, float cy, float k, Color col, float grow) =>
        DrawColoredPolygon(new[]
        {
            new Vector2(x - grow, cy - 9 * k - grow), new Vector2(x + 12 * k + grow * 1.5f, cy), new Vector2(x - grow, cy + 9 * k + grow),
        }, col);
}
