using System.Collections.Generic;
using AdventurersGuild.Core;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Missions;

/// <summary>
/// The short toast for each Events log entry (card "Events screen, intel panes by level, character locations in the UI"; chosen, owner may change):
/// a small stone panel at the top of the content area that shows one entry's text for <see cref="Seconds"/> real seconds, then the next queued entry.
/// Entries wait in a queue (oldest first), so a burst of notices is shown one after the other. A tap on the toast raises <see cref="Tapped"/> with the
/// entry's district (owner 2027-01-01: tapping a notice pauses and selects the district; Main decides and dismisses it). Only the panel's own rectangle takes
/// the tap (Stop); this node and the panel's children ignore the mouse, so the map's gestures work everywhere else.
/// </summary>
public partial class EventToasts : Control
{
    /// <summary>How long one toast stays, in real seconds (card: 3 seconds).</summary>
    public const double Seconds = 3.0;

    public const string ToastGroup = "event_toast";

    /// <summary>Raised when the toast is tapped, with its district id ("" when it has none). The listener decides what happens and calls <see cref="DismissCurrent"/>.</summary>
    public event System.Action<string>? Tapped;

    readonly Queue<EventEntry> _queue = new();
    PanelContainer? _toast;
    Label? _text;
    double _left;

    /// <summary>The text of the toast showing now, or "" when none shows.</summary>
    public string CurrentText => _toast != null ? _text!.Text : "";

    /// <summary>True while a toast shows.</summary>
    public bool Showing => _toast != null;

    /// <summary>Entries waiting behind the toast that shows.</summary>
    public int Queued => _queue.Count;

    /// <summary>Total toasts shown so far in this game (for tests).</summary>
    public int ShownCount { get; private set; }

    public override void _Ready()
    {
        Name = "EventToasts";
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        MissionPlay.EventAdded += OnAdded;
        MissionPlay.SessionBegan += OnSessionBegan;
    }

    public override void _ExitTree()
    {
        MissionPlay.EventAdded -= OnAdded;
        MissionPlay.SessionBegan -= OnSessionBegan;
    }

    void OnSessionBegan()
    {
        _queue.Clear();
        Hide_();
        ShownCount = 0;
    }

    void OnAdded(EventEntry e)
    {
        _queue.Enqueue(e);
        if (_toast == null) ShowNext();
    }

    public override void _Process(double delta) => Advance(delta);

    /// <summary>Lets <paramref name="seconds"/> of real time pass (the frame loop calls this; tests call it to skip the wait).</summary>
    public void Advance(double seconds)
    {
        while (_toast != null && seconds > 0)
        {
            if (seconds < _left) { _left -= seconds; return; }
            seconds -= _left;
            Hide_();
            ShowNext();
        }
    }

    void ShowNext()
    {
        if (_queue.Count == 0) return;
        var e = _queue.Dequeue();
        _toast = new PanelContainer { Name = "EventToast", MouseFilter = MouseFilterEnum.Stop };
        _toast.GuiInput += OnToastInput;
        _toast.AddToGroup(ToastGroup);
        _toast.SetMeta("kind", e.Kind.ToString());
        _toast.SetMeta("district", e.DistrictId ?? "");
        _toast.SetAnchorsPreset(LayoutPreset.TopWide);
        _toast.OffsetLeft = 8;
        _toast.OffsetRight = -8;
        _toast.OffsetTop = 8;
        var pad = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach (var side in new[] { "left", "top", "right", "bottom" })
            pad.AddThemeConstantOverride("margin_" + side, 8);
        _text = new Label { Name = "ToastText", Text = e.Text, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore };
        if (e.Kind is EventKind.HoldingLost or EventKind.CharacterLost) _text.AddThemeColorOverride("font_color", StoneTheme.Warn);
        pad.AddChild(_text);
        _toast.AddChild(pad);
        AddChild(_toast);
        _left = Seconds;
        ShownCount++;
    }

    /// <summary>Dismisses the toast that shows now at once; the next queued entry (if any) shows.</summary>
    public void DismissCurrent()
    {
        if (_toast == null) return;
        Hide_();
        ShowNext();
    }

    void OnToastInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } && _toast != null)
        {
            _toast.AcceptEvent();
            Tapped?.Invoke((string)_toast.GetMeta("district"));
        }
    }

    void Hide_()
    {
        if (_toast == null) return;
        RemoveChild(_toast);
        _toast.QueueFree();
        _toast = null;
        _text = null;
    }
}
