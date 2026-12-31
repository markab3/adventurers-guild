using System;
using System.Linq;
using AdventurersGuild.Core;
using AdventurersGuild.Missions;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Lists;

/// <summary>
/// The Events tab (card "Events screen, intel panes by level, character locations in the UI"; layout chosen, owner may change): the Events log of the
/// running game, newest first, each entry with its game date and text. Tapping an entry that is about a district raises <see cref="DistrictChosen"/>;
/// the main scene then shows the map with that district selected and centred. The log holds the player's rival operation notices, rival failure
/// messages and loss notices (docs/features/intel-levels.md); the player's own mission results are not in it (they have result cards).
/// </summary>
public partial class EventsScreen : ListScreen
{
    public const string RowGroup = "event_row";

    protected override string HeadingText => "Events";

    /// <summary>Raised with the district id when an entry about a district is tapped.</summary>
    public event Action<string>? DistrictChosen;

    public override void _Ready()
    {
        base._Ready();
        MissionPlay.EventAdded += OnEventAdded;
        MissionPlay.SessionBegan += OnSessionBegan;
    }

    public override void _ExitTree()
    {
        MissionPlay.EventAdded -= OnEventAdded;
        MissionPlay.SessionBegan -= OnSessionBegan;
    }

    void OnEventAdded(EventEntry _) { if (Visible) Rebuild(); }

    void OnSessionBegan() { if (Visible) Rebuild(); }

    protected override void Rebuild()
    {
        Clear();
        var entries = MissionPlay.World.Events.Entries;
        Aside.Text = entries.Count == 0 ? "" : $"{entries.Count} entries, newest first";
        if (entries.Count == 0)
        {
            List.AddChild(new Label
            {
                Name = "NoEvents",
                Text = "Nothing to report yet. Notices of rival operations and your losses appear here.",
                ThemeTypeVariation = "HintLabel",
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            });
            return;
        }
        int n = 0;
        foreach (var e in entries.Reverse())   // the log is oldest first
            List.AddChild(MakeRow(e, n++));
        List.AddChild(new Control { Name = "BottomPad", CustomMinimumSize = new Vector2(0, GuildScreen.BottomPad), MouseFilter = MouseFilterEnum.Ignore });
    }

    Control MakeRow(EventEntry e, int index)
    {
        bool tappable = e.DistrictId != null;
        var row = new Button
        {
            Name = "Event_" + index,
            CustomMinimumSize = new Vector2(0, 80),
            ClipContents = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            Disabled = !tappable,
            FocusMode = FocusModeEnum.None,
        };
        row.AddToGroup(RowGroup);
        row.SetMeta("district", e.DistrictId ?? "");
        row.SetMeta("kind", e.Kind.ToString());
        // A disabled button would grey the text; an entry with no district is still a plain readable line.
        if (!tappable)
        {
            var plain = StoneTheme.Raised(StoneTheme.Stone, 8);
            row.AddThemeStyleboxOverride("disabled", plain);
        }
        row.AddThemeColorOverride("font_disabled_color", StoneTheme.Parchment);

        var col = new VBoxContainer { Name = "Content", MouseFilter = MouseFilterEnum.Ignore };
        col.SetAnchorsPreset(LayoutPreset.FullRect);
        col.OffsetLeft = 10; col.OffsetRight = -10; col.OffsetTop = 6; col.OffsetBottom = -6;
        col.AddThemeConstantOverride("separation", 2);
        col.AddChild(new Label { Name = "EventDate", Text = e.Date.ToString(), ThemeTypeVariation = "HintLabel", MouseFilter = MouseFilterEnum.Ignore });
        var text = new Label
        {
            Name = "EventText",
            Text = e.Text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        if (e.Kind is EventKind.HoldingLost or EventKind.CharacterLost or EventKind.RivalFailure)
            text.AddThemeColorOverride("font_color", e.Kind == EventKind.RivalFailure ? StoneTheme.Gold : StoneTheme.Warn);
        col.AddChild(text);
        row.AddChild(col);
        if (tappable)
        {
            string id = e.DistrictId!;
            row.Pressed += () => DistrictChosen?.Invoke(id);
        }
        return row;
    }
}
