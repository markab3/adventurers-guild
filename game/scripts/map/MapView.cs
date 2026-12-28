using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Godot;

namespace AdventurersGuild.Map;

/// <summary>
/// The map area: fits the city map into its rectangle (no pan or zoom), turns a tap into a district
/// selection using <see cref="CityMap.HitTest"/>, and delegates drawing to an <see cref="IMapRenderer"/>.
/// </summary>
public partial class MapView : Control
{
    CityMap? _map;
    IReadOnlyDictionary<string, DistrictDisplay> _display = new Dictionary<string, DistrictDisplay>();
    IMapRenderer _renderer = new FlatMapRenderer();
    MapFit _fit = new(1, 0, 0);
    string? _selectedId;

    /// <summary>Raised when the selected district changes; the argument is the district id.</summary>
    public event Action<string>? DistrictSelected;

    public CityMap? Map => _map;
    public string? SelectedId => _selectedId;
    public MapFit Fit => _fit;

    /// <summary>Swap the look of the map. The view keeps its map, display data and selection.</summary>
    public IMapRenderer Renderer
    {
        get => _renderer;
        set
        {
            _renderer = value;
            Refresh();
        }
    }

    public override void _Ready()
    {
        Resized += Refresh;
    }

    public override void _ExitTree()
    {
        Resized -= Refresh;
    }

    public void Configure(CityMap map, IReadOnlyDictionary<string, DistrictDisplay> display)
    {
        _map = map;
        _display = display;
        _selectedId = null;
        Refresh();
    }

    /// <summary>Selects a district by id. Returns false (and changes nothing) for an unknown id.</summary>
    public bool Select(string id)
    {
        if (_map?.Find(id) == null) return false;
        if (_selectedId != id)
        {
            _selectedId = id;
            QueueRedraw();
        }
        DistrictSelected?.Invoke(id);
        return true;
    }

    /// <summary>The district under a point given in this control's local coordinates, or null.</summary>
    public District? HitTestLocal(Vector2 local)
    {
        if (_map == null) return null;
        var m = _fit.ToMap(local.X, local.Y);
        return _map.HitTest(m.X, m.Y);
    }

    /// <summary>Id of the district under a local point, or "" for none. Callable from GDScript tests.</summary>
    public string HitTestId(Vector2 local) => HitTestLocal(local)?.Id ?? "";

    /// <summary>Converts a map-space point to this control's local coordinates (for tests).</summary>
    public Vector2 MapToLocal(Vector2 mapPoint)
    {
        var v = _fit.ToView(mapPoint.X, mapPoint.Y);
        return new Vector2((float)v.X, (float)v.Y);
    }

    public override void _GuiInput(InputEvent @event)
    {
        // On a phone a tap arrives as a left mouse press (emulate_mouse_from_touch is on by default).
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mb)
        {
            var hit = HitTestLocal(mb.Position);
            if (hit != null)
            {
                Select(hit.Id);
                AcceptEvent();
            }
        }
    }

    void Refresh()
    {
        if (_map != null)
        {
            _fit = MapFit.Compute(_map.Width, _map.Height, Size.X, Size.Y);
            _renderer.Prepare(CurrentScene(_map));
        }
        QueueRedraw();
    }

    MapScene CurrentScene(CityMap map) => new(map, _fit, _display, _selectedId);

    public override void _Draw()
    {
        if (_map == null) return;
        _renderer.Draw(this, CurrentScene(_map));
    }
}
