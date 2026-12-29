using System.Linq;
using AdventurersGuild.Core;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Missions;

/// <summary>
/// The "missions in progress" row at the bottom of the map action pane (chosen, owner may change). Collapsed it is one
/// stone button: "Missions in progress (N)". Tapped, it opens a list: for each running mission its name and district,
/// who is on it, a progress bar and the game days left. Progress and days come from the Core clock
/// (<see cref="MissionProgress"/>), so nothing moves while the clock is Paused.
/// </summary>
public partial class RunningMissionsView : VBoxContainer
{
    public const int MaxListHeight = 150;

    Button _toggle = null!;
    ScrollContainer _scroll = null!;
    VBoxContainer _rows = null!;
    bool _expanded;

    /// <summary>True when the list is open.</summary>
    public bool Expanded => _expanded;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 4);
        _toggle = new Button
        {
            Name = "RunningToggle",
            CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            ToggleMode = false,
        };
        _toggle.Pressed += () => SetExpanded(!_expanded);
        AddChild(_toggle);

        _scroll = new ScrollContainer
        {
            Name = "RunningScroll",
            Visible = false,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            CustomMinimumSize = new Vector2(0, MaxListHeight),
        };
        _rows = new VBoxContainer { Name = "RunningRows", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _rows.AddThemeConstantOverride("separation", 4);
        _scroll.AddChild(_rows);
        AddChild(_scroll);

        MissionPlay.Changed += Refresh;
        Refresh();
    }

    public override void _ExitTree() => MissionPlay.Changed -= Refresh;

    // The bar also fills between whole days (the clock keeps the part of the day already elapsed); while Paused the values simply stay.
    public override void _Process(double delta)
    {
        if (!_expanded) return;
        UpdateBars();
    }

    public void SetExpanded(bool on)
    {
        _expanded = on;
        Refresh();
    }

    void Refresh()
    {
        if (_toggle == null) return;
        var active = MissionPlay.Runner.Active;
        _toggle.Text = $"Missions in progress ({active.Count}) \u00b7 {(_expanded ? "tap to hide" : "tap to show")}";
        _scroll.Visible = _expanded;
        foreach (var c in _rows.GetChildren())
        {
            _rows.RemoveChild(c);
            c.QueueFree();
        }
        if (!_expanded) return;
        if (active.Count == 0)
        {
            _rows.AddChild(new Label { Name = "NoneLabel", Text = "No missions in progress", ThemeTypeVariation = "HintLabel" });
            return;
        }
        for (int i = 0; i < active.Count; i++)
            _rows.AddChild(MakeRow(active[i], i));
        UpdateBars();
    }

    Control MakeRow(ActiveMission m, int index)
    {
        var card = new PanelContainer { Name = $"Active_{index}", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        card.SetMeta("mission", m.Mission.Id);
        var box = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 2);
        card.AddChild(ListWidgetsPad(box));

        var top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        top.AddChild(new Label
        {
            Name = "ActiveName",
            Text = $"{m.Mission.Name} \u00b7 {MissionPlay.DistrictName(m.District.Id)}",
            ThemeTypeVariation = "HeadingLabel",
            ClipText = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore,
        });
        top.AddChild(new Label { Name = "ActiveLeft", ThemeTypeVariation = "StatusLabel", MouseFilter = MouseFilterEnum.Ignore });
        box.AddChild(top);
        box.AddChild(new Label
        {
            Name = "ActiveTeam",
            Text = string.Join(", ", m.Team.Select(a => a.Name)),
            ThemeTypeVariation = "HintLabel",
            ClipText = true,
            MouseFilter = MouseFilterEnum.Ignore,
        });
        var bar = new ProgressBar
        {
            Name = "ActiveBar",
            MinValue = 0,
            MaxValue = 1,
            Step = 0.001,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(0, 12),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color("14110d"), BorderColor = new Color("0d0b08"), BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1 });
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = StoneTheme.Gold });
        box.AddChild(bar);
        return card;
    }

    static Control ListWidgetsPad(Control child)
    {
        var m = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        foreach (var side in new[] { "left", "top", "right", "bottom" })
            m.AddThemeConstantOverride("margin_" + side, 6);
        m.AddChild(child);
        return m;
    }

    void UpdateBars()
    {
        var active = MissionPlay.Runner.Active;
        var clock = MissionPlay.Clock;
        for (int i = 0; i < active.Count && i < _rows.GetChildCount(); i++)
        {
            var card = _rows.GetChild(i);
            var m = active[i];
            var bar = card.FindChild("ActiveBar", true, false) as ProgressBar;
            var left = card.FindChild("ActiveLeft", true, false) as Label;
            if (bar != null) bar.Value = MissionProgress.Fraction(m, clock.Date, clock.DayFraction);
            if (left != null) left.Text = $"{MissionProgress.Days(MissionProgress.DaysLeft(m, clock.Date))} left";
        }
    }
}
