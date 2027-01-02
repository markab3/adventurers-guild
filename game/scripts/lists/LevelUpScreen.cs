using System;
using System.Linq;
using System.Collections.Generic;
using AdventurersGuild.Core;
using AdventurersGuild.Mock;
using AdventurersGuild.Missions;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// Level-up screen (owner statement 2026-12-28, docs/features/character-progression.md). Replaces the Guild list:
/// the character's Guild row information at the top, the number of level-ups still to spend, then all skills in a
/// scrolling list (name, stat, three circles), with Cancel and Save pinned below the list so they never scroll away.
/// Tapping a skill takes its next level in a <see cref="LevelUpDraft"/> (Core) when <c>CanTake</c> allows; rows that
/// cannot be taken are greyed and show the reason on a second line under the skill name (owner report 2027-01-01: the
/// name must stay readable; the mission dialog still lays its reason over the row). Save commits the draft to the
/// MOCK character; Cancel discards it. Layout and look are chosen, owner may change.
/// </summary>
public partial class LevelUpScreen : Control
{
    public const string SkillRowGroup = "skill_row";

    sealed record Row(string Skill, Button Button, Label Name, Label Hint, Label Reason, SkillCircle[] Circles, Stat Stat);

    MockData.Character _character = null!;
    LevelUpDraft _draft = null!;
    readonly SkillCatalogue _catalogue = SkillCatalogue.Default;
    readonly List<Row> _rows = new();
    Label _pending = null!;
    Label _draftCost = null!;
    Label _feeLabel = null!;

    /// <summary>The level-up fee per skill level the player's guild pays now (Core <see cref="LevelUps.FeeFor"/>: the Academy halves it).</summary>
    public static int CurrentFee() => LevelUps.FeeFor(MissionPlay.World, MissionPlay.World.Player.Id);

    /// <summary>"Cost: 10 gold per level" and, while a held district discounts it, the perk line and the normal price.</summary>
    public static string FeeText()
    {
        var perks = MissionPlay.World.Perks.CostEffects(MissionPlay.World, MissionPlay.World.Player.Id, CostKinds.LevelUpFee);
        string text = $"Cost: {CurrentFee()} gold per level";
        return perks.Count == 0 ? text : $"{text} \u00b7 {string.Join(", ", perks.Select(p => p.Text))} (normally {ProgressionSettings.Default.LevelUpGold})";
    }
    Label _saveReason = null!;
    Button _save = null!;

    /// <summary>Raised after Save or Cancel, once the draft is closed. The owner of the screen removes it.</summary>
    public event Action? Closed;

    public static LevelUpScreen Create(MockData.Character character) =>
        new() { Name = "LevelUpScreen", _character = character };

    public override void _Ready()
    {
        // The fee is the guild's fee NOW: 20 gold, or 10 while the guild holds the Academy (card "Perk engine B"); read again on every refresh and at Save.
        _draft = new LevelUpDraft(_character.Scores, _character.Progress, _catalogue, MockData.Guild.Gold, CurrentFee());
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

        // Same information as the Guild row (portrait, name, level, counts, stats), without the row's buttons.
        var (card, _, _) = GuildScreen.BuildCard(_character, "InfoCard");
        frame.AddChild(card);

        // The fee (owner 2027-01-01: "Add a gold charge for leveling up - 20 gold"): per skill level taken, charged on Save only.
        var fee = new HBoxContainer { Name = "FeeRow", MouseFilter = MouseFilterEnum.Ignore };
        _feeLabel = new Label { Name = "CostLabel", Text = FeeText(), ThemeTypeVariation = "StatusLabel", SizeFlagsHorizontal = SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore };
        fee.AddChild(_feeLabel);
        _draftCost = new Label { Name = "DraftCostLabel", ThemeTypeVariation = "StatusLabel", MouseFilter = MouseFilterEnum.Ignore };
        fee.AddChild(_draftCost);
        frame.AddChild(fee);

        frame.AddChild(new Label
        {
            Name = "HelpLabel",
            Text = "Tap a skill to take its next level. Gold-ringed circles are not saved until you press Save.",
            ThemeTypeVariation = "HintLabel",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
        });

        var scroll = new StoneScroll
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
        _save = save;
        foot.AddChild(cancel);
        foot.AddChild(save);
        _saveReason = new Label { Name = "SaveReasonLabel", Visible = false, ThemeTypeVariation = "HintLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore };
        _saveReason.AddThemeColorOverride("font_color", StoneTheme.Warn);
        frame.AddChild(_saveReason);
        frame.AddChild(foot);

        Refresh();
    }

    Control MakeRow(SkillDef def)
    {
        var button = new Button
        {
            Name = "Skill_" + def.Name.Replace(":", ""),   // Godot node names cannot hold ':'
            CustomMinimumSize = new Vector2(0, 68),   // name line + reason line; never below the 44 px touch height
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

        // First line: skill name and governing stat ("Disguise (Cha)"), always shown, dimmed when the row cannot be
        // taken. Second line: the reason, only on rows that cannot be taken. Nothing is laid over the name.
        var names = new VBoxContainer
        {
            Name = "NameColumn", MouseFilter = MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        names.AddThemeConstantOverride("separation", 0);
        var nameLine = new HBoxContainer { Name = "NameLine", MouseFilter = MouseFilterEnum.Ignore };
        nameLine.AddThemeConstantOverride("separation", 6);
        var nameLabel = new Label { Name = "NameLabel", Text = def.Name, MouseFilter = MouseFilterEnum.Ignore };
        nameLine.AddChild(nameLabel);
        var hint = new Label
        {
            Name = "StatLabel", ThemeTypeVariation = "HintLabel", ClipText = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkEnd,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        nameLine.AddChild(hint);
        names.AddChild(nameLine);
        var reason = new Label
        {
            Name = "ReasonLabel", ThemeTypeVariation = "HintLabel", Visible = false,
            ClipText = true, MouseFilter = MouseFilterEnum.Ignore,
        };
        reason.AddThemeColorOverride("font_color", StoneTheme.Warn);
        reason.AddThemeFontSizeOverride("font_size", 12);
        names.AddChild(reason);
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

        string skill = def.Name;
        button.Pressed += () => OnSkillPressed(skill);
        _rows.Add(new Row(skill, button, nameLabel, hint, reason, circles, def.Stat));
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
        _draft.AvailableGold = MockData.Guild.Gold;   // gold can change while the screen is open (month end)
        _draft.FeePerLevel = CurrentFee();            // and so can the Academy's discount (control changes)
        _feeLabel.Text = FeeText();
        _draftCost.Text = $"Draft cost: {_draft.Cost} gold";
        var saveCheck = _draft.CanSave();
        _save.Disabled = !saveCheck.Allowed;
        _saveReason.Visible = !saveCheck.Allowed;
        _saveReason.Text = saveCheck.Reason ?? "";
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
            row.Reason.Visible = !check.Allowed;
            row.Reason.Text = check.Reason ?? "";
            // Dimmed, not faded: the name and stat stay legible (DimText is at least 4.5:1 on the greyed row).
            if (check.Allowed)
            {
                row.Name.RemoveThemeColorOverride("font_color");
                row.Hint.RemoveThemeColorOverride("font_color");
            }
            else
            {
                row.Name.AddThemeColorOverride("font_color", StoneTheme.DimText);
                row.Hint.AddThemeColorOverride("font_color", StoneTheme.DimText);
            }
            int unsaved = drafted - held;
            row.Hint.Text = unsaved > 0 ? $"({row.Stat}) \u00b7 unsaved" : $"({row.Stat})";
        }
    }

    void OnSave()
    {
        // The fee is charged here, once per skill level taken (not per tap; Cancel charges nothing). Refused when the gold does not cover it.
        var saved = LevelUps.Save(MockData.Guild, _character.Member, _draft, CurrentFee());   // the fee at this moment
        if (!saved.Allowed) { Refresh(); return; }
        Closed?.Invoke();
    }

    void OnCancel()
    {
        _draft.Cancel();
        Closed?.Invoke();
    }
}
