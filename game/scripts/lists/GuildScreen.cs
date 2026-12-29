using System.Linq;
using AdventurersGuild.Mock;
using AdventurersGuild.Missions;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// Guild tab: a plain scrolling list of all characters (owner: "a screen that just lists out all your characters").
/// Each row shows portrait, name, role, status, monthly wage, level, missions attempted and succeeded, the six ability
/// scores and skills as chips. A character with pending level-ups also gets a stone button with a green upward arrow
/// that opens the <see cref="LevelUpScreen"/> in place of the list (owner statement 2026-12-28). Data is the MOCK
/// roster; the list is rebuilt whenever the tab is shown, so hired and sent characters appear.
/// </summary>
public partial class GuildScreen : ListScreen
{
    /// <summary>Size of the level-up button in pixels (at least the 44 px touch minimum).</summary>
    public const int LevelUpButtonSize = 48;

    protected override string HeadingText => "Your Guild";

    LevelUpScreen? _levelUp;

    protected override void Rebuild()
    {
        // Showing the tab again leaves an open level-up screen: unsaved choices are dropped (same as Cancel).
        CloseLevelUp();
        Clear();
        var chars = MockData.Characters;
        Aside.Text = $"{chars.Count} agents, {chars.Sum(c => c.MonthlyWage)} gold per month";
        foreach (var c in chars)
            List.AddChild(MakeRow(c));
    }

    public override void _Ready()
    {
        base._Ready();
        MissionPlay.Changed += OnMissionChanged;
    }

    public override void _ExitTree() => MissionPlay.Changed -= OnMissionChanged;

    // A game day passed or a mission started or finished: statuses, days left and pending level-ups may have changed.
    // The list is only rebuilt while it is shown and no level-up screen is open (an open level-up keeps its choices).
    void OnMissionChanged()
    {
        if (!Visible || _levelUp != null) return;
        int scroll = Scroll.ScrollVertical;
        Rebuild();
        Callable.From(() => Scroll.ScrollVertical = scroll).CallDeferred();   // keep the reading position
    }

    /// <summary>"Idle", "Busy: Burglary in Noble Quarter", "Wounded, 6 days left" or "Imprisoned, 10 days left".</summary>
    static string StatusOf(MockData.Character c) => MissionPlay.StatusText(c);

    /// <summary>
    /// The character information shown on a Guild row and again at the top of the level-up screen: portrait, name,
    /// wage, role and status, level and mission counts, stats, skill chips. Returns the card, its text column (for
    /// extra lines) and the row (for extra controls on the right).
    /// </summary>
    public static (PanelContainer Card, VBoxContainer Column, HBoxContainer Row) BuildCard(MockData.Character c, string cardName)
    {
        var card = ListWidgets.Card(cardName);
        var hbox = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        hbox.AddThemeConstantOverride("separation", 10);
        card.AddChild(ListWidgets.Padded(hbox));

        hbox.AddChild(new PortraitView { Name = "Portrait", PortraitId = c.PortraitId, SizeFlagsVertical = SizeFlags.ShrinkBegin });

        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        col.AddThemeConstantOverride("separation", 3);
        hbox.AddChild(col);

        var top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        top.AddChild(new Label { Name = "NameLabel", Text = c.Name, ThemeTypeVariation = "HeadingLabel", ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        top.AddChild(new Label { Name = "WageLabel", Text = $"{c.MonthlyWage}g/mo", ThemeTypeVariation = "StatusLabel", MouseFilter = MouseFilterEnum.Ignore });
        col.AddChild(top);

        col.AddChild(new Label { Name = "RoleStatusLabel", Text = $"{c.Role} \u00b7 {StatusOf(c)}", ThemeTypeVariation = "HintLabel", ClipText = true, MouseFilter = MouseFilterEnum.Ignore });
        var p = c.Progress;
        col.AddChild(new Label
        {
            Name = "ProgressLabel",
            Text = $"Level {p.Level} \u00b7 Missions: {p.MissionsAttempted} attempted, {p.MissionsSucceeded} succeeded",
            ThemeTypeVariation = "StatusLabel",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
        });
        col.AddChild(ListWidgets.StatGrid(c.Scores));
        col.AddChild(ListWidgets.SkillChips(c.Skills));
        return (card, col, hbox);
    }

    Control MakeRow(MockData.Character c)
    {
        var (card, col, hbox) = BuildCard(c, "Row_" + c.Id);

        if (c.Progress.PendingLevelUps > 0)
        {
            var arrow = new Button
            {
                Name = "LevelUpButton",
                CustomMinimumSize = new Vector2(LevelUpButtonSize, LevelUpButtonSize),
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                TooltipText = $"Level up ({c.Progress.PendingLevelUps} to spend)",
            };
            arrow.AddChild(new GreenUpArrow { Name = "Arrow" });
            arrow.Pressed += () => OpenLevelUp(c);
            hbox.AddChild(arrow);
        }

        // ---- DEBUG-ONLY (REMOVE once mission resolution exists; see docs/features/character-progression.md) ----
        // Records one mission attempt, optionally with a success, so the level-up flow can be used before missions
        // are resolved. Debug builds only (OS.IsDebugBuild); never shown in a release export. No success calculation.
        if (OS.IsDebugBuild())
            col.AddChild(MakeDebugControl(c));
        // ---- END DEBUG-ONLY ----

        return card;
    }

    // ---- DEBUG-ONLY (REMOVE with the control above) ----
    Control MakeDebugControl(MockData.Character c)
    {
        var box = new HBoxContainer { Name = "DebugControl", MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 4);
        box.AddChild(new Label { Name = "DebugLabel", Text = "DEBUG", ThemeTypeVariation = "StatusWarnLabel", SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        box.AddChild(DebugButton("DebugAttemptButton", "+1 attempt", () => RecordDebug(c, false)));
        box.AddChild(DebugButton("DebugSuccessButton", "+1 attempt, success", () => RecordDebug(c, true)));
        return box;
    }

    static Button DebugButton(string name, string text, System.Action onPressed)
    {
        var b = new Button { Name = name, Text = text, CustomMinimumSize = new Vector2(0, 32), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        b.AddThemeFontSizeOverride("font_size", 12);
        b.Pressed += onPressed;
        return b;
    }

    void RecordDebug(MockData.Character c, bool success)
    {
        c.Progress = c.Progress.RecordMission(success);
        Rebuild();
    }
    // ---- END DEBUG-ONLY ----

    void OpenLevelUp(MockData.Character c)
    {
        if (_levelUp != null) return;   // a double tap opens one screen only
        _levelUp = LevelUpScreen.Create(c);
        _levelUp.Closed += () =>
        {
            CloseLevelUp();
            Rebuild();
        };
        Frame.GetParent<Control>().Visible = false;
        AddChild(_levelUp);
    }

    void CloseLevelUp()
    {
        Frame.GetParent<Control>().Visible = true;
        if (_levelUp == null) return;
        var screen = _levelUp;
        _levelUp = null;
        RemoveChild(screen);   // leave the tree at once so lookups do not see a stale screen
        screen.QueueFree();
    }
}
