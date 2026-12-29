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
        BuildLegend(GetNode<Container>("%LegendRow"));
    }

    public override void _ExitTree()
    {
        if (_view != null) _view.DistrictSelected -= OnDistrictSelected;
        if (_pane != null) _pane.MissionChosen -= OnMissionChosen;
        MissionPlay.Finished -= OnMissionFinished;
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
        if (result.ControlLost <= 0 || _view.Map == null) return;
        _view.UpdateDisplay(BuildDisplay(_view.Map));
        if (_shownId == result.DistrictId) OnDistrictSelected(result.DistrictId);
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
        if (d != null) { _shownId = id; _pane.ShowDistrict(d, MissionPlay.StateFor(id)); }
    }

    static Dictionary<string, DistrictDisplay> BuildDisplay(CityMap map)
    {
        var result = new Dictionary<string, DistrictDisplay>();
        foreach (var d in map.Districts)
        {
            var s = MissionPlay.StateFor(d.Id);
            var rival = MockData.FindRival(s.RivalId);
            var (owner, color) = s.Owner switch
            {
                MockData.Owner.You => (DisplayOwner.You, new Color(MockData.PlayerColor)),
                MockData.Owner.Rival when rival != null => (DisplayOwner.Rival, new Color(rival.Color)),
                MockData.Owner.Unknown => (DisplayOwner.Unknown, Colors.Black),
                _ => (DisplayOwner.Neutral, Colors.Transparent),
            };
            result[d.Id] = new DistrictDisplay(
                owner, color, s.Control, MockData.ControlMax,
                s.Owner == MockData.Owner.You && s.Control >= MockData.ControlThreshold,
                s.AgeMonth is int m ? $"M{m}" : null,
                s.IsHeadquarters);
        }
        return result;
    }

    static void BuildLegend(Container row)
    {
        AddEntry(row, "You", new Color(MockData.PlayerColor));
        foreach (var r in MockData.Rivals)
            AddEntry(row, r.Name, new Color(r.Color));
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
