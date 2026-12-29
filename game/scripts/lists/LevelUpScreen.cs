using System;
using System.Collections.Generic;
using AdventurersGuild.Core;
using AdventurersGuild.Mock;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// Level-up screen (owner statement 2026-12-28, docs/features/character-progression.md). Replaces the Guild list:
/// the character's Guild row information at the top, the number of level-ups still to spend, then all skills in a
/// scrolling list (name, stat, three circles), with Cancel and Save pinned below the list so they never scroll away.
/// Tapping a skill takes its next level in a <see cref="LevelUpDraft"/> (Core) when <c>CanTake</c> allows; rows that
/// cannot be taken are greyed with the reason laid over them, as in the mission dialog. Save commits the draft to the
/// MOCK character; Cancel discards it. Layout and look are chosen, owner may change.
/// </summary>
public partial class LevelUpScreen : Control
{
    public const string SkillRowGroup = "skill_row";

    sealed record Row(string Skill, Button Button, Control NameColumn, Label Hint, PanelContainer Band, Label Reason, SkillCircle[] Circles, Stat Stat);

    MockData.Character _character = null!;
    LevelUpDraft _draft = null!;
    readonly SkillCatalogue _catalogue = SkillCatalogue.Default;
    readonly List<Row> _rows = new();
    Label _pending = null!;

    /// <summary>Raised after Save or Cancel, once the draft is closed. The owner of the screen removes it.</summary>
    public event Action? Closed;

    public static LevelUpScreen Create(MockData.Character character) =>
        new() { Name = "LevelUpScreen", _character = character };

    public override void _Ready()
    {
        _draft = new LevelUpDraft(_character.Scores, _character.Progress, _catalogue);
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var margin = new MarginContainer { Name = "Margin", MouseFilter = MouseFilterEnum.Ignore };
        margin.SetAnchorsPreset(LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "top", "right", "bottom" })
            margin.AddThemeConstantOverride("margin_" + side, 8);
        AddChild(margin);

        var frame = new VBoxContainer { Name = "Frame" };
        frame.AddThemeConstantOverride("separation", 6);
        margin.AddChild(frame);

        var head = new HBoxContainer { Name = "Header", MouseFilter = MouseFilterEnum.Ignore };
        head.AddChild(new Label { Name = "Title", Text = "Level up", ThemeTypeVariation = "HeadingLabel" });
        head.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        _pending = new Label { Name = "PendingLabel", ThemeTypeVariation = "StatusLabel" };
        head.AddChild(_pending);
        frame.AddChild(head);

        // Same information as the Guild row (portrait, name, role, level, counts, stats), without the row's buttons.
        var (card, _, _) = GuildScreen.BuildCard(_character, "InfoCard");
        frame.AddChild(card);

        frame.AddChild(new Label
        {
            Name = "HelpLabel",
            Text = "Tap a skill to take its next level. Gold-ringed circles are not saved until you press Save.",
            ThemeTypeVariation = "HintLabel",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
        });

        var scroll = new ScrollContainer
        {
            Name = "Scroll",
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        var list = new VBoxContainer { Name = "SkillList", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 4);
        scroll.AddChild(list);
        frame.AddChild(scroll);
        foreach (var def in _catalogue.Skills)
            list.AddChild(MakeRow(def));

        // Footer lives outside the ScrollContainer, so it stays at the bottom edge of the screen.
        var foot = new HBoxContainer { Name = "Footer" };
        foot.AddThemeConstantOverride("separation", 8);
        var cancel = new Button
        {
            Name = "CancelButton", Text = "Cancel",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight),
        };
        cancel.Pressed += OnCancel;
        var save = new Button
        {
            Name = "SaveButton", Text = "Save",
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 2,
            CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight),
        };
        ListWidgets.StyleGold(save);
        save.Pressed += OnSave;
        foot.AddChild(cancel);
        foot.AddChild(save);
        frame.AddChild(foot);

        Refresh();
    }

    Control MakeRow(SkillDef def)
    {
        var button = new Button
        {
            Name = "Skill_" + def.Name.Replace(":", ""),   // Godot node names cannot hold ':'
            CustomMinimumSize = new Vector2(0, 60),
            ClipContents = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        button.AddToGroup(SkillRowGroup);
        button.SetMeta("skill", def.Name);
        var normal = StoneTheme.Raised(StoneTheme.Stone, 8);
        button.AddThemeStyleboxOverride("normal", normal);
        button.AddThemeStyleboxOverride("hover", StoneTheme.Raised(StoneTheme.StoneLight, 8));
        button.AddThemeStyleboxOverride("pressed", StoneTheme.Pressed(StoneTheme.StoneDark));
        button.AddThemeStyleboxOverride("disabled", StoneTheme.Raised(StoneTheme.StoneDark, 8));

        var content = new HBoxContainer { Name = "Content", MouseFilter = MouseFilterEnum.Ignore };
        content.SetAnchorsPreset(LayoutPreset.FullRect);
        content.OffsetLeft = 10;
        content.OffsetRight = -10;
        content.OffsetTop = 4;
        content.OffsetBottom = -4;
        content.AddThemeConstantOverride("separation", 10);

        var names = new VBoxContainer
        {
            Name = "NameColumn", MouseFilter = MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        names.AddThemeConstantOverride("separation", 0);
        names.AddChild(new Label { Name = "NameLabel", Text = def.Name, ClipText = true, MouseFilter = MouseFilterEnum.Ignore });
        var hint = new Label { Name = "StatLabel", ThemeTypeVariation = "HintLabel", MouseFilter = MouseFilterEnum.Ignore };
        names.AddChild(hint);
        content.AddChild(names);

        var circleBox = new HBoxContainer { Name = "Circles", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        circleBox.AddThemeConstantOverride("separation", 6);
        var circles = new SkillCircle[SkillRules.MaxSkillLevel];
        for (int i = 0; i < circles.Length; i++)
        {
            circles[i] = new SkillCircle { Name = "Circle" + (i + 1) };
            circleBox.AddChild(circles[i]);
        }
        content.AddChild(circleBox);
        button.AddChild(content);

        // Reason laid over the left part of a greyed row (same dark band as the mission dialog). The circles to the
        // right stay readable so a greyed skill still shows the levels the character holds.
        var band = new PanelContainer { Name = "ReasonBand", MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        band.AnchorLeft = 0;
        band.AnchorRight = 0.64f;
        band.AnchorTop = 0.5f;
        band.AnchorBottom = 0.5f;
        band.OffsetTop = -15;
        band.OffsetBottom = 15;
        band.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(0.07f, 0.06f, 0.05f, 0.9f) });
        var reason = new Label
        {
            Name = "ReasonLabel",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
            ClipText = true,
        };
        reason.AddThemeColorOverride("font_color", StoneTheme.Warn);
        band.AddChild(reason);
        button.AddChild(band);

        string skill = def.Name;
        button.Pressed += () => OnSkillPressed(skill);
        _rows.Add(new Row(skill, button, names, hint, band, reason, circles, def.Stat));
        return button;
    }

    void OnSkillPressed(string skill)
    {
        _draft.Take(skill);
        Refresh();
    }

    /// <summary>Re-reads the draft: circles, greyed rows with reasons, remaining level-ups.</summary>
    void Refresh()
    {
        _pending.Text = $"Level-ups to spend: {_draft.PendingRemaining}";
        foreach (var row in _rows)
        {
            int held = _character.Progress.SkillLevel(row.Skill);
            int drafted = _draft.Current.SkillLevel(row.Skill);
            for (int i = 0; i < row.Circles.Length; i++)
                row.Circles[i].State = i < held ? SkillCircle.CircleState.Held
                    : i < drafted ? SkillCircle.CircleState.Draft
                    : SkillCircle.CircleState.Empty;

            var check = _draft.CanTake(row.Skill);
            row.Button.Disabled = !check.Allowed;
            row.Button.SetMeta("allowed", check.Allowed);
            row.Button.SetMeta("reason", check.Reason ?? "");
            row.Band.Visible = !check.Allowed;
            row.Reason.Text = check.Reason ?? "";
            row.NameColumn.Modulate = check.Allowed ? Colors.White : new Color(1, 1, 1, 0.35f);
            int unsaved = drafted - held;
            row.Hint.Text = unsaved > 0 ? $"{row.Stat} \u00b7 unsaved" : row.Stat.ToString();
        }
    }

    void OnSave()
    {
        _character.Progress = _draft.Commit();
        Closed?.Invoke();
    }

    void OnCancel()
    {
        _draft.Cancel();
        Closed?.Invoke();
    }
}
