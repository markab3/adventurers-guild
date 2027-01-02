using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using AdventurersGuild.Mock;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Missions;

/// <summary>
/// Modal dialog for assigning characters to a mission. Top to bottom: title and district, the team-size and
/// duration line, a requirement checklist (one line per skill requirement: carved check box, "Lockpicking 2", and
/// the name of whoever covers it), the scrollable character list, Cancel and Start.
/// <para>Busy, Wounded and Imprisoned characters are greyed with the reason laid over the row; available ones are
/// selectable and show the skills that contribute to this mission. Selecting updates the checklist at once. Start is
/// enabled only when <see cref="MissionCoverage"/> says the mission can start (every requirement covered, team size
/// allowed); otherwise it shows what is missing. Start calls <see cref="MissionPlay.Start"/> (the Core runner).</para>
/// All mission values (requirements, team sizes, durations) are MOCK data from the Core catalogue.
/// </summary>
public partial class MissionDialog : Control
{
    public const string RowGroup = "character_row";

    MissionDef _mission = null!;

    /// <summary>The gold the mission costs the player now, after the held districts' cost perks (Core <see cref="MissionRunner.CostOf"/>).</summary>
    int Cost => MissionPlay.Runner.CostOf(_mission);
    string _districtId = "";
    string _district = "";
    string _districtType = "";
    IReadOnlyDictionary<string, IReadOnlyList<SkillRequirement>> _contributions =
        new Dictionary<string, IReadOnlyList<SkillRequirement>>();
    readonly List<(MockData.Character Character, Button Row, TickBox Tick)> _rows = new();
    readonly List<(TickBox Tick, Label Covered)> _checklist = new();
    Button _start = null!;
    Label _startLabel = null!;
    Label _startNote = null!;
    readonly List<(string Skill, TickBox Tick, Label Covered)> _optional = new();
    Label _extrasLabel = null!;
    Label _chanceLabel = null!;

    /// <summary>Raised on Start with the ids of the characters sent, just before the dialog closes.</summary>
    public event Action<IReadOnlyList<string>>? Started;

    /// <summary>Opens the dialog over <paramref name="host"/> (a full-size Control) and returns it.</summary>
    public static MissionDialog Open(Control host, MissionDef mission, string districtId, string districtName, string districtType)
    {
        var dialog = new MissionDialog
        {
            Name = "MissionDialog",
            _mission = mission,
            _districtId = districtId,
            _district = districtName,
            _districtType = districtType,
        };
        host.AddChild(dialog);
        return dialog;
    }

    /// <summary>Ids of the selected characters, in the order the rows are listed.</summary>
    public IReadOnlyList<string> SelectedIds =>
        _rows.Where(r => r.Row.ButtonPressed).Select(r => r.Character.Id).ToList();

    IReadOnlyList<MockData.Character> Selected =>
        _rows.Where(r => r.Row.ButtonPressed).Select(r => r.Character).ToList();

    static string Skill(SkillRequirement r) => $"{r.Skill} {r.MinLevel}";

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        // Scrim: dims the screen and swallows taps, so the dialog is modal.
        var scrim = new ColorRect { Name = "Scrim", Color = new Color(0, 0, 0, 0.62f), MouseFilter = MouseFilterEnum.Stop };
        scrim.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(scrim);

        var margin = new MarginContainer { Name = "Margin", MouseFilter = MouseFilterEnum.Ignore };
        margin.SetAnchorsPreset(LayoutPreset.FullRect);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride("margin_" + side, side is "left" or "right" ? 10 : 12);
        AddChild(margin);

        var frame = new PanelContainer { Name = "Frame" };
        margin.AddChild(frame);
        var vbox = new VBoxContainer { Name = "Layout" };
        vbox.AddThemeConstantOverride("separation", 8);
        frame.AddChild(vbox);

        // Header: mission name and district.
        var head = new PanelContainer { Name = "Header" };
        var headBox = new VBoxContainer();
        headBox.AddChild(new Label { Name = "MissionTitle", Text = _mission.Name, ThemeTypeVariation = "HeadingLabel" });
        headBox.AddChild(new Label { Name = "DistrictLabel", Text = $"{_district} \u00b7 takes {MissionProgress.Days(_mission.DurationDays)} (MOCK)" + (_mission.Cost > 0 ? $" \u00b7 costs {Cost} gold" : ""), ThemeTypeVariation = "HintLabel" });
        // The price after the held districts' cost perks (card "Perk engine B"): "Perk: Warehouse x0.5". The discounted value is the one charged.
        foreach (var perk in MissionPlay.Runner.CostPerks(_mission))
            headBox.AddChild(new Label { Name = "CostPerkLabel", Text = $"{perk.Text} (normally {_mission.Cost})", ThemeTypeVariation = "HintLabel" });
        head.AddChild(headBox);
        vbox.AddChild(head);

        vbox.AddChild(new Label
        {
            Name = "TeamLabel",
            Text = TeamText(_mission),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        vbox.AddChild(BuildChecklist());

        // Scrollable character list.
        var scroll = new StoneScroll
        {
            Name = "CharacterScroll",
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        // The optional checklist scrolls with the list (the pinned part above stays short enough to leave room for the rows on a phone);
        // the live chance line, which also names the optional skills covered, stays pinned above the footer.
        var scrollBody = new VBoxContainer { Name = "ScrollBody", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scrollBody.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(scrollBody);
        // Root Out Enemy Holding and Call in Hit choose a target first: the one known through intel (preselected when only one).
        if (_mission.NeedsTarget != null) scrollBody.AddChild(BuildTargetPicker());
        if (MissionEffectRules.NeedsChosenDistrict(_mission)) scrollBody.AddChild(BuildDistrictPicker());
        if (_mission.OptionalSkills.Count > 0) scrollBody.AddChild(BuildOptionalChecklist());
        var list = new VBoxContainer { Name = "CharacterList", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 6);
        scrollBody.AddChild(list);
        vbox.AddChild(scroll);

        // Extra characters counter and the live success chance with its breakdown, pinned above the footer (owner 2026-12-30; format chosen).
        _extrasLabel = new Label { Name = "ExtrasLabel", ThemeTypeVariation = "HintLabel" };
        vbox.AddChild(_extrasLabel);
        _chanceLabel = new Label { Name = "ChanceLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _chanceLabel.AddThemeColorOverride("font_color", StoneTheme.Gold);
        vbox.AddChild(_chanceLabel);
        // Experience (owner 2027-01-01): the mission's points from its REQUIRED items only, split among everyone sent, extras included.
        vbox.AddChild(new Label { Name = "XpValueLabel", Text = XpValueText(_mission), ThemeTypeVariation = "HintLabel" });
        // What a success does (card "Unique district missions and Bribe Officials"): "On success: infamy -1". Only the district missions have such a line.
        if (MissionEffectRules.DialogLine(_mission) is { } effectLine)
            vbox.AddChild(new Label { Name = "EffectLabel", Text = effectLine, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        _contributions = MissionCoverage.Contributions(_mission, MockData.Characters.Select(c => c.Agent));
        foreach (var c in MockData.Characters)
            list.AddChild(MakeRow(c));

        // Footer: Cancel, Start (and a line for a refusal from the runner).
        _startNote = new Label { Name = "StartNote", Visible = false, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _startNote.AddThemeColorOverride("font_color", StoneTheme.Warn);
        vbox.AddChild(_startNote);
        var foot = new HBoxContainer { Name = "Footer" };
        foot.AddThemeConstantOverride("separation", 8);
        var cancel = new Button
        {
            Name = "CancelButton",
            Text = "Cancel",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight),
        };
        cancel.Pressed += Close;
        _start = new Button
        {
            Name = "StartButton",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsStretchRatio = 2,
            CustomMinimumSize = new Vector2(0, 60),
        };
        StyleGold(_start);
        // The button's own text stays empty: a label inside it wraps the "what is missing" text onto two lines.
        _startLabel = new Label
        {
            Name = "StartLabel",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _startLabel.SetAnchorsPreset(LayoutPreset.FullRect);
        _startLabel.OffsetLeft = 6;
        _startLabel.OffsetRight = -6;
        _startLabel.AddThemeFontSizeOverride("font_size", 14);
        _start.AddChild(_startLabel);
        _start.Pressed += OnStart;
        foot.AddChild(cancel);
        foot.AddChild(_start);
        vbox.AddChild(foot);

        UpdateSelection();
    }

    /// <summary>"2 to 4 agents. Extra agents may improve success or yield." (the last sentence only when the team size can vary).</summary>
    public static string TeamText(MissionDef m)
    {
        string head = m.TeamMin == m.TeamMax
            ? (m.TeamMin == 1 ? "1 agent required." : $"{m.TeamMin} agents required.")
            : $"{m.TeamMin} to {m.TeamMax} agents.";
        return m.TeamMax > m.TeamMin ? head + " Extra agents may improve success or yield." : head;
    }

    Control BuildChecklist()
    {
        var panel = new PanelContainer { Name = "Checklist" };
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 4);
        panel.AddChild(box);
        box.AddChild(new Label { Name = "ChecklistHeading", Text = "Requirements", ThemeTypeVariation = "HintLabel" });
        if (_mission.Requirements.Count == 0)
        {
            box.AddChild(new Label { Name = "NoRequirements", Text = "No skill requirements", ThemeTypeVariation = "HintLabel" });
            return panel;
        }
        for (int i = 0; i < _mission.Requirements.Count; i++)
        {
            var req = _mission.Requirements[i];
            var line = new HBoxContainer { Name = $"Req_{i}", MouseFilter = MouseFilterEnum.Ignore };
            line.AddThemeConstantOverride("separation", 8);
            var tick = new TickBox { Name = "Tick", SizeFlagsVertical = SizeFlags.ShrinkCenter };
            line.AddChild(tick);
            line.AddChild(new Label { Name = "ReqLabel", Text = Skill(req), SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(150, 0) });
            var covered = new Label
            {
                Name = "CoveredByLabel",
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                HorizontalAlignment = HorizontalAlignment.Right,
                ClipText = true,
            };
            line.AddChild(covered);
            box.AddChild(line);
            _checklist.Add((tick, covered));
        }
        box.AddChild(new Label
        {
            Name = "ChecklistHint",
            Text = "One character per skill at that level or better. Levels do not add up.",
            ThemeTypeVariation = "HintLabel",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        return panel;
    }

    // ---- the chosen district (Steal Archive Records: "+2 intel in a district you choose") ----
    OptionButton? _districtPick;
    IReadOnlyList<District> _pickable = Array.Empty<District>();
    string? _chosenDistrict;

    /// <summary>The district id chosen in the picker, or null (also null for a mission with no chosen district).</summary>
    public string? SelectedDistrict => _chosenDistrict;

    /// <summary>The district id chosen, or "" (callable from the GDScript tests).</summary>
    public string SelectedDistrictId() => _chosenDistrict ?? "";

    /// <summary>Chooses the district with this id in the picker (for tests; the same as picking it from the list). False when it is not listed.</summary>
    public bool SelectDistrict(string districtId)
    {
        if (_districtPick == null) return false;
        for (int i = 0; i < _pickable.Count; i++)
            if (_pickable[i].Id == districtId) { _districtPick.Select(i + 1); OnDistrictPicked(i + 1); return true; }
        return false;
    }

    /// <summary>
    /// The district picker for a mission that gives intel in a district the player chooses. One drop-down: a first line "Choose a district", then every district
    /// of the map with the player's intel there ("Market (intel 2)"). Start stays disabled, saying "Choose a district", until one is picked (layout chosen, owner may change).
    /// </summary>
    Control BuildDistrictPicker()
    {
        var world = MissionPlay.World;
        _pickable = world.Districts.ToList();
        var panel = new PanelContainer { Name = "DistrictPicker" };
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 4);
        panel.AddChild(box);
        box.AddChild(new Label { Name = "DistrictPickerHeading", Text = "District to learn about", ThemeTypeVariation = "HintLabel" });
        _districtPick = new OptionButton { Name = "DistrictOptions", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _districtPick.AddItem("Choose a district");
        foreach (var d in _pickable) _districtPick.AddItem($"{d.Name} (intel {world.IntelOf(world.Player.Id, d.Id)})");
        _districtPick.Select(0);
        _districtPick.ItemSelected += idx => OnDistrictPicked((int)idx);
        box.AddChild(_districtPick);
        return panel;
    }

    void OnDistrictPicked(int index)
    {
        _chosenDistrict = index >= 1 && index <= _pickable.Count ? _pickable[index - 1].Id : null;
        UpdateSelection();
    }

    public const string TargetGroup = "target_row";
    IReadOnlyList<MissionTarget> _targets = Array.Empty<MissionTarget>();
    readonly List<Button> _targetRows = new();
    MissionTarget? _target;

    /// <summary>The target chosen in the picker, or null (also null for a mission with no target).</summary>
    public MissionTarget? SelectedTarget => _target;

    /// <summary>The guild id of the chosen target, or "" (callable from the GDScript tests, which cannot read the record).</summary>
    public string SelectedTargetGuild() => _target?.GuildId ?? "";

    /// <summary>Chooses the target at this index of the list (for tests; the same as tapping its row).</summary>
    public void SelectTarget(int index)
    {
        if (index >= 0 && index < _targetRows.Count) _targetRows[index].ButtonPressed = true;
    }

    /// <summary>
    /// The target picker (cards "Mission dialog target picker"; layout chosen, owner may change). Lists ONLY what the player's intel in this
    /// district shows (Core <see cref="MissionTargets.Valid"/>): for Root Out Enemy Holding one row per enemy holding (guild colour and name, holding kind),
    /// for Call in Hit one row per enemy character located here (portrait, name, guild colour and name). One row is preselected when it is the only one.
    /// </summary>
    Control BuildTargetPicker()
    {
        var world = MissionPlay.World;
        _targets = MissionTargets.Valid(world, world.Player.Id, _mission, _districtId);
        var panel = new PanelContainer { Name = "TargetPicker" };
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 4);
        panel.AddChild(box);
        bool holding = _mission.NeedsTarget == MissionDef.TargetHolding;
        box.AddChild(new Label { Name = "TargetHeading", Text = holding ? "Target holding" : "Target agent", ThemeTypeVariation = "HintLabel" });
        if (_targets.Count == 0)
            box.AddChild(new Label { Name = "NoTarget", Text = MissionTargets.NoTargetReason(world, world.Player.Id, _districtId), ThemeTypeVariation = "HintLabel" });
        var group = new ButtonGroup();
        for (int i = 0; i < _targets.Count; i++)
        {
            var t = _targets[i];
            var guild = world.FindGuild(t.GuildId);
            var row = new Button
            {
                Name = $"Target_{i}", ToggleMode = true, ButtonGroup = group, CustomMinimumSize = new Vector2(0, 56),
                SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipContents = true,
            };
            row.AddToGroup(TargetGroup);
            row.SetMeta("guild", t.GuildId);
            row.SetMeta("holding", t.HoldingId ?? "");
            row.SetMeta("character", t.CharacterId ?? "");
            StyleRow(row);
            var content = new HBoxContainer { Name = "Content", MouseFilter = MouseFilterEnum.Ignore };
            content.SetAnchorsPreset(LayoutPreset.FullRect);
            content.OffsetLeft = 8; content.OffsetRight = -8; content.OffsetTop = 5; content.OffsetBottom = -5;
            content.AddThemeConstantOverride("separation", 8);
            string line1, line2;
            if (holding)
            {
                var h = guild?.Holdings.FirstOrDefault(x => x.Id == t.HoldingId);
                line1 = guild?.Name ?? t.GuildId;
                line2 = h?.Kind ?? "Holding";
            }
            else
            {
                var c = guild?.Characters.FirstOrDefault(x => x.Id == t.CharacterId);
                content.AddChild(new PortraitView { Name = "Portrait", PortraitId = c?.PortraitId ?? 1 });
                line1 = c?.Name ?? "Agent";
                line2 = guild?.Name ?? t.GuildId;
            }
            var swatch = new ColorRect { Name = "GuildColour", Color = new Color(guild?.ColorId ?? "888888"), CustomMinimumSize = new Vector2(14, 14), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
            content.AddChild(swatch);
            var info = new VBoxContainer { Name = "Info", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            info.AddChild(new Label { Name = "TargetName", Text = line1, ThemeTypeVariation = "HeadingLabel", ClipText = true, MouseFilter = MouseFilterEnum.Ignore });
            info.AddChild(new Label { Name = "TargetDetail", Text = line2, ThemeTypeVariation = "HintLabel", ClipText = true, MouseFilter = MouseFilterEnum.Ignore });
            content.AddChild(info);
            row.AddChild(content);
            int index = i;
            row.Toggled += on => { if (on) { _target = _targets[index]; UpdateSelection(); } };
            box.AddChild(row);
            _targetRows.Add(row);
        }
        if (_targets.Count == 1) _targetRows[0].SetPressedNoSignal(true);   // the only target is preselected
        if (_targets.Count == 1) _target = _targets[0];
        return panel;
    }

    /// <summary>
    /// The optional skills as a second checklist (owner 2026-12-30: "Missions can have optional skills specified too"). Each line shows
    /// whether it is covered and by whom; none is required to start. Layout chosen, owner may change.
    /// </summary>
    Control BuildOptionalChecklist()
    {
        var panel = new PanelContainer { Name = "OptionalChecklist", MouseFilter = MouseFilterEnum.Pass };
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 4);
        panel.AddChild(box);
        box.AddChild(new Label { Name = "OptionalHeading", Text = "Optional", ThemeTypeVariation = "HintLabel" });
        for (int i = 0; i < _mission.OptionalSkills.Count; i++)
        {
            var line = new HBoxContainer { Name = $"Opt_{i}", MouseFilter = MouseFilterEnum.Ignore };
            line.AddThemeConstantOverride("separation", 8);
            var tick = new TickBox { Name = "Tick", SizeFlagsVertical = SizeFlags.ShrinkCenter };
            line.AddChild(tick);
            line.AddChild(new Label { Name = "OptLabel", Text = _mission.OptionalSkills[i], SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(150, 0) });
            var covered = new Label
            {
                Name = "CoveredByLabel",
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                HorizontalAlignment = HorizontalAlignment.Right,
                ClipText = true,
            };
            line.AddChild(covered);
            box.AddChild(line);
            _optional.Add((_mission.OptionalSkills[i], tick, covered));
        }
        box.AddChild(new Label
        {
            Name = "OptionalHint",
            Text = "Not needed to start. Each one covered by anyone at level 1 or more adds 20.",
            ThemeTypeVariation = "HintLabel",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        return panel;
    }

    /// <summary>
    /// The plain chance line: "Success chance 85%: base 50, Lockpicking level +20, optional Disguise +20, extras +5". Only terms that
    /// add something are listed; when the sum passes 100 or the clamp changes it, " -> capped at 100" follows. Format chosen, owner may change.
    /// </summary>
    public static string ChanceText(ChanceBreakdown b)
    {
        var parts = new List<string> { $"base {b.Base}" };
        foreach (var r in b.Requirements.Where(r => r.Bonus > 0)) parts.Add($"{r.Requirement.Skill} level +{r.Bonus}");
        foreach (var o in b.Optional.Where(o => o.Bonus > 0)) parts.Add($"optional {o.Skill} +{o.Bonus}");
        if (b.ExtrasBonus > 0) parts.Add($"extras +{b.ExtrasBonus}");
        if (b.Stealthy is { } st)   // stealthy missions only, and a term only while it is not 0 (like the other terms): "Infamy -6 (infamy 3)", "Intel +8 (level 2)"
        {
            if (st.InfamyEffect != 0) parts.Add(st.InfamyText);
            if (st.IntelEffect != 0) parts.Add(st.IntelText);
        }
        foreach (var p in b.Perks) parts.Add(p.Text);   // "Perk: Artisans District +10"
        string text = $"Success chance {b.Total}%: {string.Join(", ", parts)}";
        if (b.Raw != b.Total) text += $" -> capped at {b.Total}";
        return text;
    }

    /// <summary>"XP value: 4 (shared among the team)": the mission's experience points (<see cref="ExperienceRules.MissionPoints"/>).</summary>
    public static string XpValueText(MissionDef m) => $"XP value: {ExperienceRules.MissionPoints(m)} (shared among the team)";

    /// <summary>"Extra characters 1 of 3": the characters assigned beyond the team size the mission needs.</summary>
    public static string ExtrasText(int assigned, MissionDef m) =>
        $"Extra characters {Math.Clamp(assigned - m.TeamMin, 0, MissionDef.MaxExtras)} of {MissionDef.MaxExtras}";

    /// <summary>The reason a character cannot be picked, or null when available.</summary>
    static string? Unavailable(MockData.Character c) =>
        c.Agent.Status.IsAvailable ? null : MissionPlay.StatusText(c);

    Button MakeRow(MockData.Character c)
    {
        string? reason = Unavailable(c);
        bool available = reason == null;
        var row = new Button
        {
            Name = "Row_" + c.Id,
            ToggleMode = true,
            Disabled = !available,
            CustomMinimumSize = new Vector2(0, 84),
            ClipContents = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        row.AddToGroup(RowGroup);
        row.SetMeta("character", c.Id);
        row.SetMeta("eligible", available);
        row.SetMeta("reason", reason ?? "");
        StyleRow(row);

        var content = new HBoxContainer { Name = "Content", MouseFilter = MouseFilterEnum.Ignore };
        content.SetAnchorsPreset(LayoutPreset.FullRect);
        content.OffsetLeft = 8;
        content.OffsetRight = -10;
        content.OffsetTop = 7;
        content.OffsetBottom = -7;
        content.AddThemeConstantOverride("separation", 10);
        var portrait = new PortraitView { Name = "Portrait", PortraitId = c.PortraitId };
        // The portrait is faded on an ineligible row; the name stays fully legible (owner report 2027-01-01).
        if (!available) portrait.Modulate = new Color(1, 1, 1, 0.35f);
        content.AddChild(portrait);

        var info = new VBoxContainer
        {
            Name = "Info",
            MouseFilter = MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        var nameLabel = new Label { Name = "NameLabel", Text = c.Name, ThemeTypeVariation = "HeadingLabel", ClipText = true, MouseFilter = MouseFilterEnum.Ignore };
        if (!available) nameLabel.AddThemeColorOverride("font_color", StoneTheme.DimText);
        info.AddChild(nameLabel);
        // The skills of this character that count for the mission, at the character's own level.
        var counts = _contributions.TryGetValue(c.Id, out var reqs) ? reqs : Array.Empty<SkillRequirement>();
        string detail = "";
        if (counts.Count > 0)
            detail = string.Join(", ", counts.Select(r => $"{r.Skill} {c.Agent.SkillLevel(r.Skill)}"));
        info.AddChild(new Label { Name = "DetailLabel", Text = detail, Visible = detail.Length > 0, ThemeTypeVariation = "HintLabel", ClipText = true, MouseFilter = MouseFilterEnum.Ignore });
        // Where the character is now (owner 2026-12-30: characters are always in a district).
        info.AddChild(new Label { Name = "LocationLabel", Text = MissionPlay.LocationOf(c) is { } where ? $"In {where}" : "Location unknown", ThemeTypeVariation = "HintLabel", ClipText = true, MouseFilter = MouseFilterEnum.Ignore });
        content.AddChild(info);

        var tick = new TickBox { Name = "Tick", SizeFlagsVertical = SizeFlags.ShrinkCenter, Visible = available };
        content.AddChild(tick);
        row.AddChild(content);

        if (!available)
        {
            // Reason shown as a dark band across the row (owner 2026-12-26), directly under the name in the same column:
            // it takes the place of the detail and location lines and can never cover the name, whatever the font metrics.
            var band = new PanelContainer { Name = "ReasonBand", MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(0, 30) };
            band.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(0.07f, 0.06f, 0.05f, 0.9f) });
            var label = new Label
            {
                Name = "ReasonLabel",
                Text = reason,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = MouseFilterEnum.Ignore,
                ClipText = true,
            };
            label.AddThemeColorOverride("font_color", StoneTheme.Warn);
            band.AddChild(label);
            info.AddChild(band);
            info.GetNode<Label>("DetailLabel").Visible = false;
            info.GetNode<Label>("LocationLabel").Visible = false;
        }

        row.Toggled += on => OnRowToggled(row, tick, on);
        _rows.Add((c, row, tick));
        return row;
    }

    void OnRowToggled(Button row, TickBox tick, bool on)
    {
        if (on)
        {
            if (_mission.TeamMax == 1)
            {
                // Single-agent mission: choosing another character moves the selection.
                foreach (var r in _rows.Where(r => r.Row != row && r.Row.ButtonPressed))
                {
                    r.Row.SetPressedNoSignal(false);
                    r.Tick.Checked = false;
                }
            }
            else if (_rows.Count(r => r.Row.ButtonPressed) > _mission.TeamMax)
            {
                // The team is full.
                row.SetPressedNoSignal(false);
                return;
            }
        }
        tick.Checked = row.ButtonPressed;
        UpdateSelection();
    }

    /// <summary>Refreshes the checklist and the Start button from the current selection.</summary>
    void UpdateSelection()
    {
        var picked = Selected.Select(c => c.Agent).ToList();
        var report = MissionCoverage.Evaluate(_mission, picked);
        for (int i = 0; i < _checklist.Count; i++)
        {
            var cov = report.Requirements[i];
            _checklist[i].Tick.Checked = cov.IsCovered;
            _checklist[i].Covered.Text = cov.IsCovered ? string.Join(", ", cov.CoveredBy.Select(a => a.Name)) : "not covered";
            _checklist[i].Covered.AddThemeColorOverride("font_color", cov.IsCovered ? StoneTheme.Gold : StoneTheme.Warn);
        }

        for (int i = 0; i < _optional.Count; i++)
        {
            var who = picked.Where(a => a.SkillLevel(_optional[i].Skill) >= 1).Select(a => a.Name).ToList();
            _optional[i].Tick.Checked = who.Count > 0;
            _optional[i].Covered.Text = who.Count > 0 ? string.Join(", ", who) : "not covered";
            _optional[i].Covered.AddThemeColorOverride("font_color", who.Count > 0 ? StoneTheme.Gold : StoneTheme.Warn);
        }
        _extrasLabel.Text = ExtrasText(picked.Count, _mission);
        // The chance never throws here: the row toggle keeps the team within the team size plus 3 extras.
        // The held-district perks of the player's guild join the chance as lines of the breakdown (card "Perk engine A"): "Perk: Artisans District +10".
        var district = new MissionDistrict(_districtId, _districtType);
        _chanceLabel.Text = ChanceText(MissionChance.SuccessChance(_mission, picked, district, MissionPlay.Runner.ChancePerks(_mission, district),
            MissionPlay.Runner.StealthyTerms(_mission, district)));

        var missing = new List<string>();
        if (!_mission.AllowsDistrict(_districtId, _districtType)) missing.Add($"Not possible in a {_districtType} district");
        if (!report.TeamSizeOk)
            missing.Add(picked.Count < _mission.TeamMin
                ? (_mission.TeamMin == 1 ? "Needs at least 1 agent" : $"Needs at least {_mission.TeamMin} agents")
                : $"Takes at most {_mission.TeamMax} agents");
        if (Cost > MissionPlay.Gold) missing.Add($"Not enough gold (need {Cost})");
        if (_mission.NeedsTarget != null && _target == null) missing.Add("Choose a target");
        if (MissionEffectRules.NeedsChosenDistrict(_mission) && _chosenDistrict == null) missing.Add(MissionEffectRules.ChooseADistrict);
        var uncovered = report.Requirements.Where(r => !r.IsCovered).Select(r => Skill(r.Requirement)).ToList();
        if (uncovered.Count > 0) missing.Add("Missing " + string.Join(", ", uncovered));

        bool can = report.CanStart && missing.Count == 0;
        _start.Disabled = !can;
        _startLabel.Text = can ? (picked.Count > 1 ? "Start with Agents" : "Start with Agent") : string.Join(" \u00b7 ", missing);
        _startLabel.AddThemeColorOverride("font_color", can ? new Color("1b1308") : StoneTheme.Warn);
        _startNote.Visible = false;
    }

    void OnStart()
    {
        var team = Selected;
        var result = MissionPlay.Start(_mission, team, _districtId, _district, _districtType, _target, _chosenDistrict);
        if (!result.Started)
        {
            // The runner refused (it re-checks everything); keep the dialog open and say why.
            _startNote.Text = result.Reason ?? "Could not start";
            _startNote.Visible = true;
            return;
        }
        Started?.Invoke(team.Select(c => c.Id).ToList());
        Close();
    }

    public void Close()
    {
        // Leave the tree immediately so lookups after Close do not see a stale dialog.
        GetParent()?.RemoveChild(this);
        QueueFree();
    }

    static void StyleRow(Button row)
    {
        var normal = StoneTheme.Raised(StoneTheme.Stone, 8);
        var selected = StoneTheme.Raised(StoneTheme.StoneLight, 8);
        selected.BorderColor = StoneTheme.Gold;
        selected.SetBorderWidthAll(3);
        row.AddThemeStyleboxOverride("normal", normal);
        row.AddThemeStyleboxOverride("hover", normal);
        row.AddThemeStyleboxOverride("pressed", selected);
        row.AddThemeStyleboxOverride("hover_pressed", selected);
        var greyed = StoneTheme.Raised(StoneTheme.StoneDark, 8);
        row.AddThemeStyleboxOverride("disabled", greyed);
    }

    static void StyleGold(Button b)
    {
        var face = new Color("b8974a");
        b.AddThemeStyleboxOverride("normal", StoneTheme.Raised(face, 8));
        b.AddThemeStyleboxOverride("hover", StoneTheme.Raised(new Color("c9a85a"), 8));
        b.AddThemeStyleboxOverride("pressed", StoneTheme.Pressed(StoneTheme.GoldDark));
        b.AddThemeStyleboxOverride("hover_pressed", StoneTheme.Pressed(StoneTheme.GoldDark));
        // A disabled Start shows what is missing: dark stone with readable text.
        b.AddThemeStyleboxOverride("disabled", StoneTheme.Raised(StoneTheme.StoneDark, 8));
        b.AddThemeColorOverride("font_disabled_color", StoneTheme.Warn);
        b.AddThemeColorOverride("font_color", new Color("1b1308"));
        b.AddThemeColorOverride("font_hover_color", new Color("1b1308"));
        b.AddThemeColorOverride("font_pressed_color", new Color("1b1308"));
        b.AddThemeColorOverride("font_hover_pressed_color", new Color("1b1308"));
        b.AddThemeColorOverride("font_outline_color", new Color(1, 1, 1, 0.0f));
    }
}
