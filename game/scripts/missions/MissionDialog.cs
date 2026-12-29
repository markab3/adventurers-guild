using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using AdventurersGuild.Mock;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Missions;

/// <summary>
/// Modal dialog for choosing which characters go on a mission (mockups/mission.png): title, district,
/// team-size line, scrollable character rows (portrait, name, role, relevant skill, selection tick),
/// Cancel and Send. Ineligible rows are greyed out with the reason laid over them. Eligibility comes
/// from <see cref="MissionEligibility"/> (Core); team size, roster and skill labels come from
/// <see cref="MockData"/> (MOCK). Send marks the characters Away in mock state and closes; nothing is
/// resolved (what happens after a mission is sent is undecided by the owner).
/// </summary>
public partial class MissionDialog : Control
{
    public const string RowGroup = "character_row";

    string _mission = "";
    string _district = "";
    TeamSize _team = new(1, true);
    readonly List<(MockData.Character Character, Button Row, TickBox Tick)> _rows = new();
    Button _send = null!;

    /// <summary>Raised on Send with the ids of the selected characters, just before the dialog closes.</summary>
    public event Action<IReadOnlyList<string>>? Sent;

    /// <summary>Opens the dialog over <paramref name="host"/> (a full-size Control) and returns it.</summary>
    public static MissionDialog Open(Control host, string mission, string districtName)
    {
        var dialog = new MissionDialog { Name = "MissionDialog", _mission = mission, _district = districtName };
        dialog._team = MockData.TeamFor(mission);
        host.AddChild(dialog);
        return dialog;
    }

    public IReadOnlyList<string> SelectedIds =>
        _rows.Where(r => r.Row.ButtonPressed).Select(r => r.Character.Id).ToList();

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
            margin.AddThemeConstantOverride("margin_" + side, side is "left" or "right" ? 10 : 24);
        AddChild(margin);

        var frame = new PanelContainer { Name = "Frame" };
        margin.AddChild(frame);
        var vbox = new VBoxContainer { Name = "Layout" };
        vbox.AddThemeConstantOverride("separation", 8);
        frame.AddChild(vbox);

        // Header: mission name and district.
        var head = new PanelContainer { Name = "Header" };
        var headBox = new VBoxContainer();
        headBox.AddChild(new Label { Name = "MissionTitle", Text = _mission, ThemeTypeVariation = "HeadingLabel" });
        headBox.AddChild(new Label { Name = "DistrictLabel", Text = $"{_district} \u00b7 choose agents", ThemeTypeVariation = "HintLabel" });
        head.AddChild(headBox);
        vbox.AddChild(head);

        vbox.AddChild(new Label
        {
            Name = "TeamLabel",
            Text = _team.Describe(),
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });

        // Scrollable character list.
        var scroll = new ScrollContainer
        {
            Name = "CharacterScroll",
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        var list = new VBoxContainer { Name = "CharacterList", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(list);
        vbox.AddChild(scroll);
        foreach (var c in MockData.Characters)
            list.AddChild(MakeRow(c));

        // Footer: Cancel, Send.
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
        _send = new Button
        {
            Name = "SendButton",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsStretchRatio = 2,
            CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight),
        };
        StyleGold(_send);
        _send.Pressed += OnSend;
        foot.AddChild(cancel);
        foot.AddChild(_send);
        vbox.AddChild(foot);

        UpdateSend();
    }

    Button MakeRow(MockData.Character c)
    {
        var result = MissionEligibility.Check(c.ToAgentState(), _mission);
        var row = new Button
        {
            Name = "Row_" + c.Id,
            ToggleMode = true,
            Disabled = !result.IsEligible,
            CustomMinimumSize = new Vector2(0, 72),
            ClipContents = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        row.AddToGroup(RowGroup);
        row.SetMeta("character", c.Id);
        row.SetMeta("eligible", result.IsEligible);
        row.SetMeta("reason", result.Reason ?? "");
        StyleRow(row);

        var content = new HBoxContainer { Name = "Content", MouseFilter = MouseFilterEnum.Ignore };
        content.SetAnchorsPreset(LayoutPreset.FullRect);
        content.OffsetLeft = 8;
        content.OffsetRight = -10;
        content.OffsetTop = 7;
        content.OffsetBottom = -7;
        content.AddThemeConstantOverride("separation", 10);
        if (!result.IsEligible) content.Modulate = new Color(1, 1, 1, 0.35f);

        content.AddChild(new PortraitView { Name = "Portrait", PortraitId = c.PortraitId });

        var info = new VBoxContainer
        {
            Name = "Info",
            MouseFilter = MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        info.AddChild(new Label { Name = "NameLabel", Text = c.Name, ThemeTypeVariation = "HeadingLabel", ClipText = true, MouseFilter = MouseFilterEnum.Ignore });
        string detail = c.Role;
        if (MockData.SkillToShow(_mission) is { } skill)
            detail += $" \u00b7 {skill} {(c.Skills.TryGetValue(skill, out var lvl) ? lvl : 0)}";
        info.AddChild(new Label { Name = "DetailLabel", Text = detail, ThemeTypeVariation = "HintLabel", ClipText = true, MouseFilter = MouseFilterEnum.Ignore });
        content.AddChild(info);

        var tick = new TickBox { Name = "Tick", SizeFlagsVertical = SizeFlags.ShrinkCenter, Visible = result.IsEligible };
        content.AddChild(tick);
        row.AddChild(content);

        if (!result.IsEligible)
        {
            // Reason laid over the row, as a dark band across its middle.
            var band = new PanelContainer { Name = "ReasonBand", MouseFilter = MouseFilterEnum.Ignore };
            band.AnchorLeft = 0;
            band.AnchorRight = 1;
            band.OffsetLeft = 0;
            band.OffsetRight = 0;
            band.AnchorTop = 0.5f;
            band.AnchorBottom = 0.5f;
            band.OffsetTop = -18;
            band.OffsetBottom = 18;
            band.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(0.07f, 0.06f, 0.05f, 0.9f) });
            var reason = new Label
            {
                Name = "ReasonLabel",
                Text = result.Reason,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = MouseFilterEnum.Ignore,
                ClipText = true,
            };
            reason.AddThemeColorOverride("font_color", StoneTheme.Warn);
            band.AddChild(reason);
            row.AddChild(band);
        }

        row.Toggled += on => OnRowToggled(row, tick, on);
        _rows.Add((c, row, tick));
        return row;
    }

    void OnRowToggled(Button row, TickBox tick, bool on)
    {
        if (on)
        {
            if (_team.Max == 1)
            {
                // Single-agent mission: choosing another character moves the selection.
                foreach (var r in _rows.Where(r => r.Row != row && r.Row.ButtonPressed))
                {
                    r.Row.SetPressedNoSignal(false);
                    r.Tick.Checked = false;
                }
            }
            else if (_rows.Count(r => r.Row.ButtonPressed) > _team.Max)
            {
                // Team is full and extras are not allowed.
                row.SetPressedNoSignal(false);
                return;
            }
        }
        tick.Checked = row.ButtonPressed;
        UpdateSend();
    }

    void UpdateSend()
    {
        int n = SelectedIds.Count;
        _send.Text = n > 1 ? "Send Agents" : "Send Agent";
        _send.Disabled = !_team.IsSatisfiedBy(n);
    }

    void OnSend()
    {
        var ids = SelectedIds;
        if (!_team.IsSatisfiedBy(ids.Count)) return;
        foreach (var id in ids)
            MockData.SendAway(id, _mission, _district);
        Sent?.Invoke(ids);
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
        b.AddThemeColorOverride("font_color", new Color("1b1308"));
        b.AddThemeColorOverride("font_hover_color", new Color("1b1308"));
        b.AddThemeColorOverride("font_pressed_color", new Color("1b1308"));
        b.AddThemeColorOverride("font_hover_pressed_color", new Color("1b1308"));
        b.AddThemeColorOverride("font_outline_color", new Color(1, 1, 1, 0.0f));
    }
}
