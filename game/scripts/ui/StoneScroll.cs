using System;
using System.Collections.Generic;
using Godot;

namespace AdventurersGuild.Ui;

/// <summary>
/// The one scrolling container of the game: a <see cref="ScrollContainer"/> that scrolls by dragging anywhere on its content,
/// like a phone app, with momentum and a thin scroll bar that only shows while it moves (docs/design/mobile.md "Touch scrolling").
///
/// Why it exists: Godot 4.3's stock container only scrolls from the mouse (real or emulated from the finger) events that reach its
/// own <c>_gui_input</c>, and only when the OS reports a touch screen. Any child with MouseFilter Stop (a Button, a PanelContainer,
/// a LineEdit) takes the press and every later motion of that finger, so the container never sees the drag; only the scroll bar
/// scrolled. This class reads the raw touch (and real mouse) events in <c>_Input</c>, decides which scroller owns the point, and
/// scrolls itself, so it does not matter what the children filter.
///
/// Rules (chosen, owner may change): a press that moves 12 px or less is a tap and reaches the button as before; a press that moves
/// more is a drag, scrolls from that point and cancels the press of any button under the finger (the button is sent
/// <c>NotificationScrollBegin</c>, which BaseButton answers by dropping its press). On release the speed over the last 100 ms
/// carries on with exponential friction until it is small; touching again stops it at once and that touch does not press a button.
/// The content never goes past its ends (no rubber band). Horizontal scrolling is whatever the container was given (off everywhere today).
/// Only the top-most control under the finger decides: if it is inside another (nested) StoneScroll, or outside this one (a dialog
/// or a pinned footer above it), this scroller ignores the touch. Second fingers are ignored and events are never consumed, so the
/// map's own pan and pinch (which live outside every StoneScroll) are untouched.
/// </summary>
public partial class StoneScroll : ScrollContainer
{
    /// <summary>Movement in pixels that turns a press into a drag (a tap moves this much or less).</summary>
    public const float TapThreshold = 12f;
    /// <summary>Width of the scroll bar in pixels.</summary>
    public const int BarWidth = 6;
    /// <summary>Seconds of movement the release speed is averaged over.</summary>
    public const double VelocityWindow = 0.1;
    /// <summary>Exponential decay rate of the coasting speed per second (speed halves in about 0.2 s).</summary>
    public const double Friction = 3.5;
    /// <summary>Coasting stops below this speed in pixels per second (also the least release speed that starts it).</summary>
    public const double StopSpeed = 30;
    public const double MaxSpeed = 8000;
    /// <summary>Highest opacity of the scroll bar.</summary>
    public const float BarOpacity = 0.55f;
    /// <summary>Seconds the bar stays after the last movement before it fades out.</summary>
    public const double BarHold = 0.8;

    /// <summary>Test hook: when 0 or more, the seconds used as "now" for release speed samples instead of the real clock.</summary>
    public double ClockOverride = -1;

    /// <summary>True while a finger (or the mouse) is dragging the content.</summary>
    public bool Dragging => _dragging;
    /// <summary>True while the content is still gliding after a release.</summary>
    public bool Coasting => Math.Abs(_velocity) >= StopSpeed;
    /// <summary>Current gliding speed in pixels per second (content direction, positive is down the list).</summary>
    public double Speed => _velocity;
    /// <summary>Opacity of the scroll bar now, 0 to BarOpacity.</summary>
    public float BarAlpha => _barAlpha * BarOpacity;

    enum Source { None, Touch, Mouse }

    Source _source = Source.None;
    int _touchIndex;
    Vector2 _start, _last;
    bool _dragging;
    double _pos;          // exact scroll position while dragging or coasting
    double _velocity;
    bool _swallow;        // the press that stopped a glide: it must not press a button
    readonly List<(double t, float y)> _samples = new();
    double _barIdle;
    float _barAlpha;

    public override void _EnterTree()
    {
        // The stock finger scrolling (deadzone 0) would move the same content a second time on a phone; this class replaces it.
        ScrollDeadzone = int.MaxValue / 2;
        StyleBars();
        foreach (var bar in new ScrollBar[] { GetVScrollBar(), GetHScrollBar() })
        {
            bar.ValueChanged += OnBarValue;
            bar.Modulate = new Color(1, 1, 1, 0);
            bar.MouseFilter = MouseFilterEnum.Ignore;
        }
        SetProcess(true);
    }

    void OnBarValue(double _) => Reveal();

    public override void _ExitTree()
    {
        // Release what the managed side holds on engine objects so the C# language can shut down cleanly.
        foreach (var bar in new ScrollBar[] { GetVScrollBar(), GetHScrollBar() })
        {
            bar.ValueChanged -= OnBarValue;
            foreach (var n in new[] { "scroll", "scroll_focus", "grabber", "grabber_highlight", "grabber_pressed" })
                bar.RemoveThemeStyleboxOverride(n);
        }
    }

    void StyleBars()
    {
        var empty = new StyleBoxFlat { BgColor = Colors.Transparent, ContentMarginLeft = BarWidth / 2f, ContentMarginRight = BarWidth / 2f, ContentMarginTop = BarWidth / 2f, ContentMarginBottom = BarWidth / 2f };
        StyleBoxFlat Grabber(Color c) => new() { BgColor = c, CornerRadiusTopLeft = 3, CornerRadiusTopRight = 3, CornerRadiusBottomLeft = 3, CornerRadiusBottomRight = 3, ContentMarginLeft = BarWidth / 2f, ContentMarginRight = BarWidth / 2f, ContentMarginTop = BarWidth / 2f, ContentMarginBottom = BarWidth / 2f };
        foreach (var bar in new ScrollBar[] { GetVScrollBar(), GetHScrollBar() })
        {
            bar.AddThemeStyleboxOverride("scroll", empty);
            bar.AddThemeStyleboxOverride("scroll_focus", empty);
            bar.AddThemeStyleboxOverride("grabber", Grabber(new Color("d9cdb0")));
            bar.AddThemeStyleboxOverride("grabber_highlight", Grabber(new Color("e8dfc8")));
            bar.AddThemeStyleboxOverride("grabber_pressed", Grabber(new Color("d2ad55")));
        }
    }

    // ---- Input ----

    public override void _Input(InputEvent e)
    {
        if (!IsVisibleInTree()) { if (_source != Source.None) Cancel(); return; }
        switch (e)
        {
            case InputEventScreenTouch st:
                if (st.Pressed) { if (_source == Source.None) Press(st.Position, Source.Touch, st.Index); }
                else if (_source == Source.Touch && st.Index == _touchIndex) Release(st.Position);
                break;
            case InputEventScreenDrag sd:
                if (_source == Source.Touch && sd.Index == _touchIndex) Move(sd.Position);
                break;
            case InputEventMouseButton mb when mb.ButtonIndex == MouseButton.Left:
                if (mb.Device == -1)   // the mouse Godot makes from a finger: the touch events above carry the gesture, only guard the tap
                {
                    if (_swallow && InsideMine(mb.Position)) GetViewport().SetInputAsHandled();
                    break;
                }
                if (mb.Pressed) { if (_source == Source.None) Press(mb.Position, Source.Mouse, 0); if (_swallow) GetViewport().SetInputAsHandled(); }
                else if (_source == Source.Mouse) Release(mb.Position);
                break;
            case InputEventMouseMotion mm when mm.Device != -1:
                if (_source == Source.Mouse) Move(mm.Position);
                break;
        }
    }

    bool InsideMine(Vector2 p) => GetGlobalRect().HasPoint(p) && IsMine(p);

    void Press(Vector2 p, Source source, int index)
    {
        if (!GetGlobalRect().HasPoint(p) || !IsMine(p)) return;
        _swallow = false;
        if (Coasting)
        {
            // Touching a gliding list stops it, and that touch is not a press on whatever slid under the finger.
            _velocity = 0;
            _swallow = true;
        }
        _velocity = 0;
        _source = source;
        _touchIndex = index;
        _start = _last = p;
        _dragging = false;
        _samples.Clear();
        _pos = ScrollVertical;
        if (_swallow) GetViewport().SetInputAsHandled();
    }

    void Move(Vector2 p)
    {
        if (!_dragging)
        {
            if ((p - _start).Length() <= TapThreshold) return;
            _dragging = true;
            _last = p;
            _pos = ScrollVertical;
            _samples.Clear();
            Sample(p.Y);
            PropagateNotification((int)NotificationScrollBegin);   // buttons under the finger drop their press
            EmitSignal(SignalName.ScrollStarted);
            return;
        }
        ScrollBy(-(p.Y - _last.Y));
        _last = p;
        Sample(p.Y);
    }

    void Release(Vector2 p)
    {
        if (_dragging)
        {
            Sample(p.Y);
            _velocity = ReleaseSpeed();
            if (Math.Abs(_velocity) < StopSpeed) { _velocity = 0; EmitSignal(SignalName.ScrollEnded); }
        }
        else if (_swallow)
        {
            PropagateNotification((int)NotificationScrollBegin);   // the tap that stopped a glide presses nothing
        }
        _source = Source.None;
        _dragging = false;
        _swallow = false;
    }

    void Cancel()
    {
        _source = Source.None;
        _dragging = false;
        _swallow = false;
        _velocity = 0;
    }

    double Clock => ClockOverride >= 0 ? ClockOverride : Time.GetTicksUsec() / 1e6;

    void Sample(float y)
    {
        double t = Clock;
        _samples.Add((t, y));
        while (_samples.Count > 2 && _samples[0].t < t - 1.0) _samples.RemoveAt(0);
    }

    // Scroll speed (pixels per second, positive = down the list) from the finger movement over the last VelocityWindow seconds.
    double ReleaseSpeed()
    {
        if (_samples.Count < 2) return 0;
        double end = _samples[^1].t;
        if (Clock - end > VelocityWindow) return 0;   // the finger rested before lifting
        int first = _samples.Count - 1;
        while (first > 0 && _samples[first - 1].t >= end - VelocityWindow) first--;
        double span = end - _samples[first].t;
        if (span < 0.004) return 0;
        double v = -(_samples[^1].y - _samples[first].y) / span;
        return Math.Clamp(v, -MaxSpeed, MaxSpeed);
    }

    /// <summary>Moves the content by <paramref name="delta"/> pixels (positive is down the list), clamped to the ends; returns false when an end stopped it.</summary>
    bool ScrollBy(double delta)
    {
        var bar = GetVScrollBar();
        double max = Math.Max(0, bar.MaxValue - bar.Page);
        if (Math.Abs(_pos - ScrollVertical) > 1.5) _pos = ScrollVertical;   // something else moved it (wheel, bar, code)
        _pos = Math.Clamp(_pos + delta, 0, max);
        ScrollVertical = (int)Math.Round(_pos);
        return _pos > 0 && _pos < max;
    }

    /// <summary>Advances coasting and the bar fade by <paramref name="seconds"/>; <c>_Process</c> calls it, tests call it to skip time.</summary>
    public void Advance(double seconds)
    {
        if (_velocity != 0 && _source == Source.None)
        {
            bool free = ScrollBy(_velocity * seconds);
            _velocity *= Math.Exp(-Friction * seconds);
            if (!free || Math.Abs(_velocity) < StopSpeed)
            {
                _velocity = 0;
                EmitSignal(SignalName.ScrollEnded);
            }
            Reveal();
        }
        if (_barAlpha > 0 || _source != Source.None)
        {
            bool active = _dragging || _velocity != 0;
            if (active) { _barIdle = 0; _barAlpha = Math.Min(1f, _barAlpha + (float)(seconds * 8)); }
            else
            {
                _barIdle += seconds;
                if (_barIdle > BarHold) _barAlpha = Math.Max(0f, _barAlpha - (float)(seconds * 3));
            }
            ApplyBar();
        }
    }

    public override void _Process(double delta) => Advance(delta);

    void Reveal()
    {
        _barIdle = 0;
        if (_barAlpha < 0.1f) _barAlpha = 0.1f;
        ApplyBar();
    }

    // While faded out the bar ignores the mouse, so a finger at the right edge scrolls the content like anywhere else;
    // while it shows it takes the mouse and can be dragged.
    void ApplyBar()
    {
        foreach (var bar in new ScrollBar[] { GetVScrollBar(), GetHScrollBar() })
        {
            bar.Modulate = new Color(1, 1, 1, _barAlpha * BarOpacity);
            bar.MouseFilter = _barAlpha > 0.05f ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
        }
    }

    // ---- Who owns a point ----

    /// <summary>True when this scroller is the one that owns the point: the top-most control there is inside it, not inside a nested StoneScroll and not a scroll bar.</summary>
    bool IsMine(Vector2 p)
    {
        var top = TopControlAt(GetViewport(), p);
        if (top == null || top is ScrollBar) return false;
        for (Node n = top; n != null; n = n.GetParent())
            if (n is StoneScroll s) return s == this;
        return false;
    }

    /// <summary>The control a press at <paramref name="p"/> would go to (also for the GDScript tests, which cannot call the static).</summary>
    public Control? HitTest(Vector2 p) => TopControlAt(GetViewport(), p);

    /// <summary>The control that Godot would give a click at <paramref name="p"/> to: last child first, visible, not Ignore, inside the clip of its parents.</summary>
    public static Control? TopControlAt(Node node, Vector2 p)
    {
        if (node is CanvasItem { Visible: false }) return null;
        if (node is Control { ClipContents: true } clip && !clip.GetGlobalRect().HasPoint(p)) return null;
        var kids = node.GetChildren(true);
        for (int i = kids.Count - 1; i >= 0; i--)
        {
            var found = TopControlAt(kids[i], p);
            if (found != null) return found;
        }
        if (node is Control c && c.MouseFilter != MouseFilterEnum.Ignore && c.GetGlobalRect().HasPoint(p)) return c;
        return null;
    }
}
