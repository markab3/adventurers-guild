using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using AdventurersGuild.Missions;
using AdventurersGuild.Mock;
using Godot;

namespace AdventurersGuild.Map;

/// <summary>
/// Glue for the Map tab: loads the district file, turns MOCK state into display data for the
/// renderer, builds the legend strip and fills the action pane when a district is tapped.
/// </summary>
public partial class MapScreen : Control
{
    MapView _view = null!;
    ActionPaneView _pane = null!;
    string? _shownId;

    public override void _Ready()
    {
        _view = GetNode<MapView>("%MapArea");
        _pane = GetNode<ActionPaneView>("%ActionContent");

        var json = Godot.FileAccess.GetFileAsString(MockData.DistrictFile);
        if (string.IsNullOrEmpty(json))
        {
            GD.PushError($"City map: cannot read {MockData.DistrictFile}");
            return;
        }
        CityMap map;
        try
        {
            map = CityMap.FromJson(json);
        }
        catch (FormatException e)
        {
            GD.PushError(e.Message);
            return;
        }

        var display = BuildDisplay(map);
        _view.Configure(map, display);
        // Start at zoom 1 (MOCK choice) on the headquarters district.
        var hq = map.Districts.FirstOrDefault(d => display[d.Id].IsHeadquarters);
        if (hq != null) _view.FocusMap(new Vector2((float)hq.Label.X, (float)hq.Label.Y), 1.0);
        _view.DistrictSelected += OnDistrictSelected;
        _pane.MissionChosen += OnMissionChosen;
        MissionPlay.Finished += OnMissionFinished;
        MissionPlay.Changed += OnSessionChanged;
        BuildLegend(GetNode<Container>("%LegendRow"));
    }

    public override void _ExitTree()
    {
        if (_view != null) _view.DistrictSelected -= OnDistrictSelected;
        if (_pane != null) _pane.MissionChosen -= OnMissionChosen;
        MissionPlay.Finished -= OnMissionFinished;
        MissionPlay.Changed -= OnSessionChanged;
    }

    /// <summary>Opens the assignment dialog over the safe-area container (or the topmost control).</summary>
    void OnMissionChosen(string mission, string districtName) => OpenMissionDialog(mission, _shownId);

    /// <summary>
    /// Opens the assignment dialog for a mission in a district, as tapping the mission in the district's list does.
    /// Also lets a test open a mission that no district lists in the MOCK data (availability stays MOCK; this adds none).
    /// </summary>
    public void OpenMissionDialog(string mission, string? districtId)
    {
        var def = MissionPlay.Find(mission);
        var district = districtId == null ? null : _view.Map?.Find(districtId);
        if (def == null || district == null)
        {
            GD.PushError($"Mission '{mission}' has no definition in the mission catalogue, or no district is selected.");
            return;
        }
        Control host = Owner?.GetNodeOrNull<Control>("%Safe") ?? TopControl();
        MissionDialog.Open(host, def, district.Id, district.Name, district.DistrictType);
    }

    /// <summary>A mission lost control in a district: redraw the map and, when that district is open, its panel (MOCK control values).</summary>
    void OnMissionFinished(MissionResult result)
    {
        if (_view.Map == null || (result.ControlLost <= 0 && !result.Success)) return;   // control lost, or a success that may have raised intel
        _view.UpdateDisplay(BuildDisplay(_view.Map));
        if (_shownId == result.DistrictId) OnDistrictSelected(result.DistrictId);
    }

    /// <summary>
    /// The session changed (a new game began, a day passed): redraw the map from the world. The scene's children are ready
    /// before <see cref="MissionPlay.Begin"/> runs, so the first draw may be of the previous world.
    /// </summary>
    void OnSessionChanged()
    {
        if (_view.Map != null) _view.UpdateDisplay(BuildDisplay(_view.Map));
    }

    Control TopControl()
    {
        Control top = this;
        while (top.GetParent() is Control p) top = p;
        return top;
    }

    void OnDistrictSelected(string id)
    {
        var d = _view.Map?.Find(id);
        if (d != null) { _shownId = id; _pane.ShowDistrict(d, MissionPlay.ViewOf(d)); }
    }

    static Dictionary<string, DistrictDisplay> BuildDisplay(CityMap map)
    {
        var result = new Dictionary<string, DistrictDisplay>();
        var world = MissionPlay.World;
        foreach (var d in map.Districts)
        {
            var v = MissionPlay.ViewOf(d);
            // The intel rule decides what is drawn: Unknown until you own the district or have intel there.
            if (v.Visibility is not DistrictVisibility.Known k)
            {
                result[d.Id] = new DistrictDisplay(DisplayOwner.Unknown, Colors.Black, 0, MockData.ControlMax, false, null, v.IsHeadquarters);
                continue;
            }
            var guild = world.FindGuild(k.OwnerGuildId);
            var (owner, color) = guild switch
            {
                { IsPlayer: true } => (DisplayOwner.You, new Color(guild.ColorId)),
                not null => (DisplayOwner.Rival, new Color(guild.ColorId)),
                _ => (DisplayOwner.Neutral, Colors.Transparent),
            };
            string? age = k.AgeDays > 0 ? new GameDate(world.Today.DaysSinceStart - k.AgeDays).ToString() : null;
            result[d.Id] = new DistrictDisplay(
                owner, color, k.Control, MockData.ControlMax,
                owner == DisplayOwner.You && k.Control >= MockData.ControlThreshold,
                age, v.IsHeadquarters);
        }
        return result;
    }

    static void BuildLegend(Container row)
    {
        AddEntry(row, "You", new Color(MockData.PlayerColor));
        foreach (var r in MockData.Rivals)
            AddEntry(row, r.Name, new Color(r.ColorId));
        var hint = new Label { Text = "hatched: old report" };
        hint.AddThemeFontSizeOverride("font_size", 11);
        hint.AddThemeColorOverride("font_color", new Color(0.85f, 0.8f, 0.69f, 0.7f));
        row.AddChild(hint);
    }

    static void AddEntry(Container row, string text, Color color)
    {
        var item = new HBoxContainer { Name = "Legend_" + text.Replace(' ', '_') };
        item.AddThemeConstantOverride("separation", 3);
        var swatch = new Panel { CustomMinimumSize = new Vector2(10, 10), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        swatch.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = color,
            BorderColor = Colors.Black,
            BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
        });
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 11);
        item.AddChild(swatch);
        item.AddChild(label);
        row.AddChild(item);
    }
}
