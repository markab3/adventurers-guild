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
        var panel = new PanelContainer { Name = "OverviewPanel", MouseFilter = MouseFilterEnum.Pass };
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

        // What the NEXT intel level reveals, small under the pips (chosen wording, owner may change), so the player learns what intel gives.
        box.AddChild(new Label
        {
            Name = "NextLevelLabel",
            Text = NextLevelText(view.Intel),
            ThemeTypeVariation = "HintLabel",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        });

        // Levels 2 to 5: how much a notice of a rival operation here tells (owner levels 2 to 4: "not what or who", "what", "what and who").
        if (NoticesText(view.Intel) is { } notices)
        {
            var nl = new Label { Name = "NoticesLabel", Text = notices, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            nl.AddThemeFontSizeOverride("font_size", 13);
            box.AddChild(nl);
        }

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

        // Intel 5: the rival holdings, characters and missions in the district (owner: "all rival missions plus rival holdings and characters").
        if (view.Know.SeesContents) box.AddChild(BuildRivalsHere(view.Know, world));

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

    /// <summary>The line under the intel pips: what the next level reveals (chosen wording, owner may change; the levels are the owner's).</summary>
    public static string NextLevelText(int level) => level switch
    {
        <= 0 => "Level 1: shows who controls the district",
        1 => "Level 2: you get notices that a rival operation took place here",
        2 => "Level 3: notices tell you what operation",
        3 => "Level 4: notices tell you who ran it",
        4 => "Level 5: you see rival holdings, characters and missions here",
        _ => "Level 5 is the highest: everything here is known",
    };

    /// <summary>The "Operation notices" line of levels 2 to 5 (level 5 tells what and who, as level 4, and adds the section below); null below 2.</summary>
    public static string? NoticesText(int level) => level switch
    {
        2 => "Operation notices: level 2 (no details)",
        3 => "Operation notices: level 3 (what)",
        4 => "Operation notices: level 4 (what and who)",
        >= 5 => "Operation notices: level 5 (what and who, and all rivals here)",
        _ => null,
    };

    /// <summary>
    /// The "Rivals here" section of intel 5: the rival holdings (kind, owner colour and name), the rival characters present (portrait, name, guild)
    /// and the rival missions running in the district. Layout chosen, owner may change. Shows no goal and no gold: only what the owner's level 5 names.
    /// </summary>
    static Control BuildRivalsHere(IntelView know, WorldState world)
    {
        var section = new VBoxContainer { Name = "RivalsHere" };
        section.AddThemeConstantOverride("separation", 3);
        section.AddChild(new HSeparator());
        section.AddChild(new Label { Name = "RivalsHeading", Text = "Rivals here", ThemeTypeVariation = "HeadingLabel" });

        section.AddChild(new Label { Name = "RivalHoldingsHeading", Text = "Holdings", ThemeTypeVariation = "HintLabel" });
        if (know.Holdings.Count == 0) section.AddChild(new Label { Name = "NoRivalHoldings", Text = "No rival holdings here" });
        foreach (var h in know.Holdings)
        {
            var guild = world.FindGuild(h.GuildId);
            var row = new HBoxContainer { Name = "RivalHolding_" + h.Holding.Id };
            row.AddThemeConstantOverride("separation", 6);
            row.AddChild(Swatch(guild?.ColorId));
            row.AddChild(new Label { Name = "HoldingKind", Text = h.Holding.Kind, CustomMinimumSize = new Vector2(110, 0) });
            row.AddChild(new Label { Name = "HoldingOwner", Text = guild?.Name ?? h.GuildId, ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill });
            section.AddChild(row);
        }

        section.AddChild(new Label { Name = "RivalCharactersHeading", Text = "Characters", ThemeTypeVariation = "HintLabel" });
        if (know.Characters.Count == 0) section.AddChild(new Label { Name = "NoRivalCharacters", Text = "No rival characters here" });
        foreach (var c in know.Characters)
        {
            var guild = world.FindGuild(c.GuildId);
            var row = new HBoxContainer { Name = "RivalCharacter_" + c.CharacterId };
            row.AddThemeConstantOverride("separation", 8);
            row.AddChild(new PortraitView { Name = "Portrait", PortraitId = c.PortraitId });
            var col = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            col.AddChild(new Label { Name = "CharacterName", Text = c.Name, ThemeTypeVariation = "HeadingLabel", ClipText = true });
            var line = new HBoxContainer();
            line.AddThemeConstantOverride("separation", 4);
            line.AddChild(Swatch(guild?.ColorId));
            line.AddChild(new Label { Name = "CharacterGuild", Text = guild?.Name ?? c.GuildId, ThemeTypeVariation = "HintLabel", ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill });
            col.AddChild(line);
            row.AddChild(col);
            section.AddChild(row);
        }

        section.AddChild(new Label { Name = "RivalMissionsHeading", Text = "Missions running", ThemeTypeVariation = "HintLabel" });
        if (know.Missions.Count == 0) section.AddChild(new Label { Name = "NoRivalMissions", Text = "No rival missions running here" });
        foreach (var m in know.Missions)
        {
            var guild = world.FindGuild(m.GuildId);
            var row = new HBoxContainer { Name = "RivalMission_" + m.GuildId + "_" + m.MissionId };
            row.AddThemeConstantOverride("separation", 6);
            row.AddChild(Swatch(guild?.ColorId));
            row.AddChild(new Label
            {
                Name = "RivalMissionText",
                Text = $"{m.MissionName} \u00b7 {guild?.Name ?? m.GuildId} \u00b7 until {m.FinishDate}",
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
            });
            section.AddChild(row);
        }
        return section;
    }

    static Control Swatch(string? colorId) => new ColorRect
    {
        Name = "GuildColour",
        Color = new Color(colorId ?? "888888"),
        CustomMinimumSize = new Vector2(14, 14),
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
        MouseFilter = MouseFilterEnum.Ignore,
    };

    /// <summary>
    /// A text that changes when anything the pane shows of a district changes: what the player may see of the owner, the intel level and, at level 5, the
    /// rival holdings, characters and missions. The map screen shows the pane again only when it changes (no scroll jump otherwise).
    /// </summary>
    public static string Signature(MissionPlay.DistrictView v) =>
        $"{v.Visibility}|{v.Intel}|" + string.Join(",", v.Know.Holdings.Select(h => h.Holding.Id)) + "|"
        + string.Join(",", v.Know.Characters.Select(c => c.CharacterId)) + "|" + string.Join(",", v.Know.Missions.Select(m => m.GuildId + m.MissionId + m.FinishDate));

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
    public static string RowReason(MissionOffer m, int? price = null)
    {
        if (m.Mission.Cost <= 0 || m.Requirement == MissionAvailability.AlreadyEstablished) return m.Requirement;
        // The price shown is the one charged: the data cost after the held districts' cost perks (card "Perk engine B"), passed by the caller.
        string cost = $"{price ?? m.Mission.Cost} gold";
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
            Text = RowReason(m, MissionPlay.Runner.CostOf(m.Mission)),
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
