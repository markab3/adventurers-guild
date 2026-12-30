using System.Linq;
using AdventurersGuild.Core;
using AdventurersGuild.Mock;
using AdventurersGuild.Missions;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Map;

/// <summary>
/// The bottom action pane of the map screen. Shows an overview hint until a district is selected,
/// then: name, type tag, the district's flavor text (italic, only when it has one), control bar with threshold tick, intel pips, controlled-bonus line and the
/// mission list (locked entries greyed, with the reason text). All values come from the
/// <see cref="MissionPlay.DistrictView"/> passed in (built from the world and the intel visibility rule); this class holds no rules.
/// Tapping an unlocked mission row raises <see cref="MissionChosen"/>.
/// </summary>
public partial class ActionPaneView : VBoxContainer
{
    public const string MissionRowGroup = "mission_row";

    /// <summary>Node name of the flavor text label (absent for a district with no flavor text).</summary>
    public const string FlavorNodeName = "FlavorLabel";

    /// <summary>Shown for a district the player has no intel in (docs/features/city-map.md). The owner, control and rival name stay hidden.</summary>
    public const string UnknownText = "Unknown: you need intel here to see who controls it";

    /// <summary>Raised when an unlocked mission row is tapped: mission name, district name.</summary>
    public event System.Action<string, string>? MissionChosen;

    public override void _Ready()
    {
        ShowOverview();
    }

    public void ShowOverview()
    {
        Clear();
        var panel = new PanelContainer { Name = "OverviewPanel" };
        var box = new VBoxContainer();
        panel.AddChild(box);
        box.AddChild(new Label { Text = "Overview", ThemeTypeVariation = "HeadingLabel" });
        box.AddChild(new Label
        {
            Text = "Tap a district on the map to see what it grants and which missions are open there.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        AddChild(panel);
    }

    public void ShowDistrict(District district, MissionPlay.DistrictView view)
    {
        Clear();
        var panel = new PanelContainer { Name = "DistrictPanel" };
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 4);
        panel.AddChild(box);

        // Name and type tag.
        var head = new HBoxContainer { Name = "Head" };
        head.AddChild(new Label
        {
            Name = "NameLabel",
            Text = district.Name,
            ThemeTypeVariation = "HeadingLabel",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });
        head.AddChild(MakeTag(district.DistrictType));
        box.AddChild(head);

        // The owner's description of the district (flavor text), under the name and type tag. Shown whatever the
        // intel level: it is lore, not hidden information (chosen, owner may change). Nothing when the district has none.
        if (!string.IsNullOrWhiteSpace(district.Flavor))
        {
            box.AddChild(new Label
            {
                Name = FlavorNodeName,
                Text = district.Flavor,
                ThemeTypeVariation = "FlavorLabel",
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
            });
        }

        // The player's headquarters (owner: "that should be called your headquarters"); the map marks it with a star.
        if (view.IsHeadquarters)
        {
            var hq = new Label { Name = "HeadquartersLabel", Text = "\u2605 Headquarters" };
            hq.AddThemeColorOverride("font_color", new Color("ffe08a"));
            box.AddChild(hq);
        }
        AddHoldings(box, view);

        // Control level with threshold marker.
        var world = MissionPlay.World;
        var known = view.Visibility as DistrictVisibility.Known;
        var guild = world.FindGuild(known?.OwnerGuildId);
        int shownControl = known?.Control ?? 0;
        string controlText;
        if (known == null)
            controlText = "Unknown: need intel";   // the owner and the control are hidden without intel (docs/features/city-map.md)
        else if (guild is { IsPlayer: true })
            controlText = $"Control {shownControl}  ({(shownControl >= MockData.ControlThreshold ? "territory" : "below threshold")})";
        else if (known.AgeDays > 0)
            controlText = $"Control {shownControl}  (last known)";
        else
            controlText = $"Control {shownControl}";
        box.AddChild(new Label { Name = "ControlLabel", Text = controlText, ThemeTypeVariation = "HintLabel" });
        box.AddChild(new ControlBar
        {
            Name = "ControlBar",
            Value = shownControl,
            Max = MockData.ControlMax,
            Threshold = MockData.ControlThreshold,
            CustomMinimumSize = new Vector2(0, 14),
            Visible = known != null,   // the control is hidden without intel
        });
        if (known == null)
        {
            var unknown = new Label
            {
                Name = "UnknownNote",
                Text = UnknownText,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            unknown.AddThemeColorOverride("font_color", new Color("e2b36f"));
            unknown.AddThemeFontSizeOverride("font_size", 13);
            box.AddChild(unknown);
        }

        // Intel pips.
        var intel = new HBoxContainer { Name = "IntelRow" };
        intel.AddChild(new Label { Text = "Intel", ThemeTypeVariation = "HintLabel" });
        var pips = new HBoxContainer { Name = "IntelPips", SizeFlagsVertical = SizeFlags.ShrinkCenter };
        pips.AddThemeConstantOverride("separation", 2);
        for (int i = 0; i < MockData.IntelPipCount; i++)
            pips.AddChild(MakePip(i < view.Intel));
        intel.AddChild(pips);
        box.AddChild(intel);

        // Rival note: information is the last obtained, not live.
        if (guild is { IsPlayer: false })
        {
            string when = known!.AgeDays > 0
                ? $"last known {new GameDate(world.Today.DaysSinceStart - known.AgeDays)}"
                : "known today";
            var note = new Label
            {
                Name = "RivalNote",
                Text = $"Held by {guild.Name}, {when}. Information may be out of date.",
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            note.AddThemeColorOverride("font_color", new Color("e2b36f"));
            note.AddThemeFontSizeOverride("font_size", 13);
            box.AddChild(note);
        }

        // Bonus for controlling the district.
        box.AddChild(new HSeparator());
        box.AddChild(new Label { Text = "If controlled:", ThemeTypeVariation = "HintLabel" });
        var bonus = new Label
        {
            Name = "BonusLabel",
            Text = view.Bonus,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        bonus.AddThemeColorOverride("font_color", StoneTheme.Gold);
        box.AddChild(bonus);
        AddChild(panel);

        // Missions.
        AddChild(new Label { Name = "MissionsHeading", Text = "Missions", ThemeTypeVariation = "HeadingLabel" });
        foreach (var m in view.Missions)
        {
            var row = MakeMissionRow(m);
            string mission = m.Mission.Name;
            row.Pressed += () => MissionChosen?.Invoke(mission, district.Name);
            AddChild(row);
        }
    }

    void Clear()
    {
        foreach (var c in GetChildren())
        {
            RemoveChild(c);
            c.QueueFree();
        }
    }

    static Control MakeTag(string text)
    {
        var tag = new PanelContainer { Name = "TypeTag", SizeFlagsVertical = SizeFlags.ShrinkCenter };
        tag.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("2b251c"),
            BorderColor = Colors.Black,
            BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
            ContentMarginLeft = 6, ContentMarginRight = 6, ContentMarginTop = 2, ContentMarginBottom = 2,
        });
        var label = new Label { Name = "TagText", Text = text.ToUpperInvariant() };
        label.AddThemeColorOverride("font_color", StoneTheme.Gold);
        label.AddThemeFontSizeOverride("font_size", 11);
        tag.AddChild(label);
        return tag;
    }

    static Control MakePip(bool on)
    {
        var pip = new Panel { CustomMinimumSize = new Vector2(12, 12), MouseFilter = MouseFilterEnum.Ignore };
        pip.SetMeta("on", on);
        pip.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = on ? new Color("d9772f") : StoneTheme.StoneDark,
            BorderColor = new Color("0d0b08"),
            BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
        });
        return pip;
    }

    /// <summary>The right-hand text of a mission row: the lock reason, then the cost in gold when the mission has one ("Already established" stands alone).</summary>
    public static string RowReason(MissionOffer m)
    {
        if (m.Mission.Cost <= 0 || m.Requirement == MissionAvailability.AlreadyEstablished) return m.Requirement;
        string cost = $"{m.Mission.Cost} gold";
        // "No minimum" says nothing a cost does not; a real lock reason keeps the cost after it.
        return string.IsNullOrEmpty(m.Requirement) || (!m.Locked && m.Requirement == "No minimum") ? cost : $"{m.Requirement} \u00b7 {cost}";
    }

    /// <summary>One line per holding of the player in the district (owner 2026-12-30: Storehouse and Safehouse), under the name; the headquarters has its own star line.</summary>
    static void AddHoldings(VBoxContainer box, MissionPlay.DistrictView view)
    {
        var shown = view.Holdings.Where(h => h.Kind != Holding.HeadquartersKind).ToList();
        if (shown.Count == 0) return;
        var row = new VBoxContainer { Name = "HoldingsList" };
        row.AddChild(new Label { Name = "HoldingsHeading", Text = "Your holdings here", ThemeTypeVariation = "HintLabel" });
        foreach (var h in shown)
        {
            var l = new Label { Name = "Holding_" + h.Kind, Text = h.Name == h.Kind ? h.Name : $"{h.Name} ({h.Kind})" };
            l.AddThemeColorOverride("font_color", new Color("ffe08a"));
            row.AddChild(l);
        }
        box.AddChild(row);
    }

    static Button MakeMissionRow(MissionOffer m)
    {
        var row = new Button
        {
            Name = "Mission_" + m.Mission.Name.Replace(' ', '_'),
            CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight),
            Disabled = m.Locked,
            ClipContents = true,
        };
        row.SetMeta("mission", m.Mission.Name);
        row.SetMeta("locked", m.Locked);
        row.AddToGroup(MissionRowGroup);
        if (m.Locked) row.Modulate = new Color(1, 1, 1, 0.6f);

        var h = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        h.SetAnchorsPreset(LayoutPreset.FullRect);
        h.OffsetLeft = 10;
        h.OffsetRight = -10;
        h.AddThemeConstantOverride("separation", 8);
        var name = new Label
        {
            Name = "MissionName",
            Text = m.Mission.Name,
            MouseFilter = MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            VerticalAlignment = VerticalAlignment.Center,
            ClipText = true,
        };
        name.AddThemeColorOverride("font_color", m.Locked ? new Color(StoneTheme.Parchment, 0.5f) : StoneTheme.Parchment);
        var req = new Label
        {
            Name = "MissionReason",
            Text = RowReason(m),
            MouseFilter = MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Right,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            ClipText = true,
            CustomMinimumSize = new Vector2(120, 0),
        };
        req.AddThemeFontSizeOverride("font_size", 12);
        req.AddThemeColorOverride("font_color", m.Locked ? StoneTheme.Warn : new Color("d9c9a0"));
        h.AddChild(name);
        h.AddChild(req);
        row.AddChild(h);
        return row;
    }
}
