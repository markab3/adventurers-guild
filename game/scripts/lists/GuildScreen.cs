using System.Linq;
using AdventurersGuild.Core;
using AdventurersGuild.Mock;
using AdventurersGuild.Missions;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// Guild tab: a plain scrolling list of all characters (owner: "a screen that just lists out all your characters").
/// Each row shows portrait, name, status, monthly wage, level, missions attempted and succeeded, the six ability
/// scores and skills as chips. A character with pending level-ups also gets a stone button with a green upward arrow
/// that opens the <see cref="LevelUpScreen"/> in place of the list (owner statement 2026-12-28). Data is the MOCK
/// roster; the list is rebuilt whenever the tab is shown, so hired and sent characters appear.
/// </summary>
public partial class GuildScreen : ListScreen
{
    /// <summary>Size of the level-up button in pixels (at least the 44 px touch minimum).</summary>
    public const int LevelUpButtonSize = 48;

    /// <summary>Empty space after the last row, about the height of the tab bar (chosen).</summary>
    public const int BottomPad = 64;

    protected override string HeadingText => "Your Guild";

    LevelUpScreen? _levelUp;

    protected override void Rebuild()
    {
        // Showing the tab again leaves an open level-up screen: unsaved choices are dropped (same as Cancel).
        CloseLevelUp();
        Clear();
        var chars = MockData.Characters;
        Aside.Text = $"{chars.Count} agents, {MockData.Guild.TotalMonthlyWages} gold per month";   // the real total (GuildState)
        foreach (var c in chars)
            List.AddChild(MakeRow(c));
        // The tab bar sits below the scroll area, but result cards float over the bottom of the screen on every tab;
        // reserve their height so the last row can always be scrolled clear of them.
        List.AddChild(new Control { Name = "BottomPad", CustomMinimumSize = new Vector2(0, BottomPad), MouseFilter = MouseFilterEnum.Ignore });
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

    /// <summary>"Idle", "Busy: Burglary in Noble Quarter", "Wounded, 30 days left" or "Imprisoned, 50 days left".</summary>
    static string StatusOf(MockData.Character c) => MissionPlay.StatusText(c);

    /// <summary>
    /// The character information shown on a Guild row and again at the top of the level-up screen: portrait, name,
    /// wage and status, level and mission counts, stats, skill chips. Returns the card, its text column (for
    /// extra lines) and the row (for extra controls on the right).
    /// </summary>
    public static (PanelContainer Card, VBoxContainer Column, HBoxContainer Row) BuildCard(MockData.Character c, string cardName)
    {
        var card = ListWidgets.Card(cardName);
        var hbox = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        hbox.AddThemeConstantOverride("separation", 10);
        card.AddChild(ListWidgets.Padded(hbox));

        // Left column: portrait on top; a pending level-up arrow button goes directly under it (MakeRow). The
        // column is the portrait width whether or not the button is there, so the text column never changes width.
        var left = new VBoxContainer { Name = "LeftColumn", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkBegin };
        left.AddThemeConstantOverride("separation", 4);
        left.AddChild(new PortraitView { Name = "Portrait", PortraitId = c.PortraitId });
        hbox.AddChild(left);

        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        col.AddThemeConstantOverride("separation", 3);
        hbox.AddChild(col);

        var top = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        top.AddChild(new Label { Name = "NameLabel", Text = c.Name, ThemeTypeVariation = "HeadingLabel", ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        top.AddChild(new Label { Name = "WageLabel", Text = $"{c.MonthlyWage}g/mo", ThemeTypeVariation = "StatusLabel", MouseFilter = MouseFilterEnum.Ignore });
        col.AddChild(top);

        col.AddChild(new Label { Name = "StatusLabel", Text = StatusOf(c), ThemeTypeVariation = "HintLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore });
        // Where the character is (owner 2026-12-30: "Characters have to be in a district"), and the mission while on one.
        col.AddChild(new Label { Name = "LocationLabel", Text = LocationText(c), ThemeTypeVariation = "StatusLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore });
        var p = c.Progress;
        col.AddChild(new Label
        {
            Name = "ProgressLabel",
            Text = $"Level {p.Level} \u00b7 Missions: {p.MissionsAttempted} attempted, {p.MissionsSucceeded} succeeded",
            ThemeTypeVariation = "StatusLabel",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
        });
        // Experience towards the next level (owner 2027-01-01): "XP 1.25 of 3", a separate line so the level and counts line keeps its text.
        col.AddChild(new Label
        {
            Name = "XpLabel", Text = XpText(p), ThemeTypeVariation = "StatusLabel",
            AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore,
        });
        col.AddChild(ListWidgets.StatGrid(c.Scores));
        col.AddChild(ListWidgets.SkillChips(c.Skills));
        return (card, col, hbox);
    }

    /// <summary>"XP 1.25 of 3": experience since the last level-up against the threshold, up to 2 decimals with trailing zeros trimmed.</summary>
    public static string XpText(CharacterProgression p) =>
        $"XP {ExperienceRules.Format(p.ExperienceSinceLevelUp)} of {LevelThresholds.ExperienceNeeded(p.Level)}";

    /// <summary>"In Noble Quarter", plus " · Burglary" while the character is on a mission (chosen layout, owner may change).</summary>
    public static string LocationText(MockData.Character c)
    {
        string where = MissionPlay.LocationOf(c) is { } d ? $"In {d}" : "Location unknown";
        return MissionPlay.ActiveFor(c) is { } active ? $"{where} \u00b7 {active.Mission.Name}" : where;
    }

    Control MakeRow(MockData.Character c)
    {
        var (card, col, hbox) = BuildCard(c, "Row_" + c.Id);

        if (c.Progress.PendingLevelUps > 0)
        {
            // Under the portrait in the left column, as wide as the portrait (owner 2026-12-29).
            var arrow = new Button
            {
                Name = "LevelUpButton",
                CustomMinimumSize = new Vector2(PortraitView.FrameSize, LevelUpButtonSize),
                TooltipText = $"Level up ({c.Progress.PendingLevelUps} to spend)",
            };
            arrow.AddChild(new GreenUpArrow { Name = "Arrow" });
            arrow.Pressed += () => OpenLevelUp(c);
            hbox.GetNode("LeftColumn").AddChild(arrow);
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
        // Stacked (label, then the two buttons one under the other) so the button text is never cut.
        var box = new VBoxContainer { Name = "DebugControl", MouseFilter = MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 4);
        box.AddChild(new Label { Name = "DebugLabel", Text = "DEBUG", ThemeTypeVariation = "StatusWarnLabel", MouseFilter = MouseFilterEnum.Ignore });
        box.AddChild(DebugButton("DebugAttemptButton", "+1 attempt", () => RecordDebug(c, false)));
        box.AddChild(DebugButton("DebugSuccessButton", "+1 attempt, success (1 XP)", () => RecordDebug(c, true)));   // awards 1 point (chosen, owner 2027-01-01)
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
        c.Progress = c.Progress.RecordMission(success, 1m);   // 1 experience point on a success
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
