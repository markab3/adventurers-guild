using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using Godot;

namespace AdventurersGuild.Map;

/// <summary>
/// The map area: pan and zoom (camera maths in <see cref="MapCamera"/>), turns a tap into a district
/// selection using <see cref="CityMap.HitTest"/>, and delegates drawing to an <see cref="IMapRenderer"/>.
/// Gestures: one finger drag pans, two finger pinch zooms about the pinch centre, a tap (a press that
/// moves less than <see cref="TapDetector.DefaultThreshold"/> pixels) selects. A drag or pinch never
/// selects. Desktop testing aid: left mouse drag pans, the wheel zooms about the cursor.
/// Not tested on a device (no device on the dev host).
/// </summary>
public partial class MapView : Control
{
    const double WheelStep = 1.15;

    CityMap? _map;
    IReadOnlyDictionary<string, DistrictDisplay> _display = new Dictionary<string, DistrictDisplay>();
    IMapRenderer _renderer = new CoastalMapRenderer();
    MapCamera? _camera;
    string? _selectedId;

    // Pending first focus, applied when the control has a size.
    (Vector2 Point, double Scale)? _pendingFocus;
    bool _viewReady;

    // One pointer: a real mouse, or the mouse Godot emulates from the first finger.
    readonly TapDetector _tap = new();
    bool _pointerDown;
    Vector2 _panAnchor;
    // Every finger (screen touch events), for the pinch.
    readonly Dictionary<int, Vector2> _touches = new();
    bool _pinching;
    bool _ignoreUntilRelease;
    Vector2 _pinchCentre;
    double _pinchDist;

    /// <summary>Raised when the selected district changes; the argument is the district id.</summary>
    public event Action<string>? DistrictSelected;

    public CityMap? Map => _map;
    /// <summary>Id of the city shown ("" before one is set); for tests.</summary>
    public string MapId => _map?.Id ?? "";
    /// <summary>Number of districts of the city shown; for tests.</summary>
    public int DistrictCount => _map?.Districts.Count ?? 0;
    public string? SelectedId => _selectedId;
    /// <summary>The render model: what is drawn for each district (for tests).</summary>
    public IReadOnlyDictionary<string, DistrictDisplay> Display => _display;
    /// <summary>How a district is drawn: "Unknown", "You", "Rival", "Neutral" (or "" for an unknown id). Callable from GDScript tests.</summary>
    public string DisplayOwnerOf(string id) => _display.TryGetValue(id, out var d) ? d.Owner.ToString() : "";
    /// <summary>The "last known" date drawn on a district, or "" when none.</summary>
    public string DisplayAgeOf(string id) => _display.TryGetValue(id, out var d) ? d.AgeLabel ?? "" : "";
    /// <summary>True when the district is marked with the headquarters star.</summary>
    public bool DisplayIsHeadquarters(string id) => _display.TryGetValue(id, out var d) && d.IsHeadquarters;
    /// <summary>True when the district is marked with the small Storehouse crate.</summary>
    public bool DisplayHasStorehouse(string id) => _display.TryGetValue(id, out var d) && d.HasStorehouse;
    /// <summary>True when the district is marked with the small Safehouse house.</summary>
    public bool DisplayHasSafehouse(string id) => _display.TryGetValue(id, out var d) && d.HasSafehouse;
    public MapFit Fit => _camera?.Fit ?? new MapFit(1, 0, 0);
    /// <summary>Current zoom in view pixels per map unit (for tests).</summary>
    public double ZoomScale => _camera?.Scale ?? 1;
    public double MinZoomScale => _camera?.MinScale ?? 1;
    public double MaxZoomScale => _camera?.MaxScale ?? MapCamera.DefaultMaxScale;

    /// <summary>Swap the look of the map. The view keeps its map, display data, camera and selection.</summary>
    public IMapRenderer Renderer
    {
        get => _renderer;
        set
        {
            if (ReferenceEquals(_renderer, value)) return;
            _renderer.Detach();
            _renderer = value;
            Refresh();
        }
    }

    /// <summary>Name of the renderer class in use ("CoastalMapRenderer" or "FlatMapRenderer"); for tests and the debug toggle.</summary>
    public string RendererName => _renderer.GetType().Name;

    /// <summary>Switches between the coastal city look and the flat placeholder look (DEBUG toggle).</summary>
    public void UseFlatRenderer(bool flat) => Renderer = flat ? new FlatMapRenderer() : new CoastalMapRenderer();

    /// <summary>A work counter of the renderer (layer redraws and microseconds, see <see cref="CoastalMapRenderer"/>); 0 when it has none. For tests and measurement.</summary>
    public long RendererCounter(string name) => _renderer.Counter(name);

    /// <summary>How long the last <see cref="IMapRenderer.Draw"/> call took, in microseconds (the call only positions the cached layers; for measurement, not a device figure).</summary>
    public long LastDrawMicroseconds { get; private set; }

    public override void _Ready()
    {
        ClipContents = true;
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
        _camera = new MapCamera(map.Width, map.Height);
        _viewReady = false;
        Refresh();
    }

    /// <summary>Replaces the display data (for example a changed control value) and redraws. Camera and selection stay as they are.</summary>
    public void UpdateDisplay(IReadOnlyDictionary<string, DistrictDisplay> display)
    {
        _display = display;
        QueueRedraw();
    }

    /// <summary>
    /// Sets the zoom and puts a map point at the centre of the view. Applied when the view has a size
    /// if it has none yet. Zoom is clamped to the camera limits.
    /// </summary>
    public void FocusMap(Vector2 mapPoint, double scale)
    {
        _pendingFocus = (mapPoint, scale);
        ApplyPendingFocus();
        QueueRedraw();
    }

    /// <summary>Zooms out to show the whole map.</summary>
    public void ShowAll()
    {
        _pendingFocus = null;
        _camera?.ShowAll();
        QueueRedraw();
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
        if (_map == null || _camera == null) return null;
        var m = _camera.ToMap(local.X, local.Y);
        return _map.HitTest(m.X, m.Y);
    }

    /// <summary>Id of the district under a local point, or "" for none. Callable from GDScript tests.</summary>
    public string HitTestId(Vector2 local) => HitTestLocal(local)?.Id ?? "";

    /// <summary>Converts a map-space point to this control's local coordinates, using the current pan and zoom (for tests).</summary>
    public Vector2 MapToLocal(Vector2 mapPoint)
    {
        var v = Fit.ToView(mapPoint.X, mapPoint.Y);
        return new Vector2((float)v.X, (float)v.Y);
    }

    /// <summary>Where the label point of a district is in this control's local coordinates at the current pan and zoom (for tests); (-1, -1) for an unknown id.</summary>
    public Vector2 DistrictLabelLocal(string id) =>
        _map?.Find(id) is { } d ? MapToLocal(new Vector2((float)d.Label.X, (float)d.Label.Y)) : new Vector2(-1, -1);

    public override void _GuiInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown, Pressed: true } wheel:
                // Desktop testing aid.
                if (_camera != null)
                {
                    double f = wheel.ButtonIndex == MouseButton.WheelUp ? WheelStep : 1 / WheelStep;
                    _camera.ZoomAbout(f, wheel.Position.X, wheel.Position.Y);
                    QueueRedraw();
                    AcceptEvent();
                }
                break;

            case InputEventMouseButton { ButtonIndex: MouseButton.Left } mb:
                if (mb.Pressed)
                {
                    if (_pinching || _touches.Count >= 2) _ignoreUntilRelease = true;
                    _pointerDown = true;
                    _panAnchor = mb.Position;
                    _tap.Begin(mb.Position.X, mb.Position.Y);
                    AcceptEvent();
                }
                else if (_pointerDown)
                {
                    bool tap = _tap.End();
                    bool ignored = _ignoreUntilRelease;
                    _pointerDown = false;
                    _ignoreUntilRelease = false;
                    if (tap && !ignored)
                    {
                        var hit = HitTestLocal(mb.Position);
                        if (hit != null) Select(hit.Id);
                    }
                    AcceptEvent();
                }
                break;

            case InputEventMouseMotion mm when _pointerDown && !_ignoreUntilRelease && _camera != null:
                if (_tap.Move(mm.Position.X, mm.Position.Y))
                {
                    // On the move that crosses the threshold this also catches up with the distance since the press.
                    var d = mm.Position - _panAnchor;
                    _panAnchor = mm.Position;
                    _camera.PanBy(d.X, d.Y);
                    QueueRedraw();
                }
                AcceptEvent();
                break;
        }
    }

    // Touch events are read in _Input so a second finger is seen wherever the first one went.
    public override void _Input(InputEvent @event)
    {
        if (_camera == null || !IsVisibleInTree()) return;
        switch (@event)
        {
            case InputEventScreenTouch st:
                {
                    var local = ToLocalPoint(st.Position);
                    if (st.Pressed)
                    {
                        if (!new Rect2(Vector2.Zero, Size).HasPoint(local)) return;
                        if (OverChildControl(local)) return;   // e.g. the time controls: never part of a pinch
                        _touches[st.Index] = local;
                        if (_touches.Count == 2) StartPinch();
                    }
                    else if (_touches.Remove(st.Index) && _touches.Count < 2)
                    {
                        _pinching = false;
                    }
                    break;
                }
            case InputEventScreenDrag sd when _touches.ContainsKey(sd.Index):
                {
                    _touches[sd.Index] = ToLocalPoint(sd.Position);
                    if (_pinching && _touches.Count >= 2) UpdatePinch();
                    break;
                }
        }
    }

    /// <summary>True if a visible child that stops the mouse (the floating time controls) covers the point.</summary>
    bool OverChildControl(Vector2 local)
    {
        foreach (var child in GetChildren())
            if (child is Control { Visible: true, MouseFilter: MouseFilterEnum.Stop } c
                && new Rect2(c.Position, c.Size).HasPoint(local))
                return true;
        return false;
    }

    Vector2 ToLocalPoint(Vector2 viewportPos) => GetGlobalTransformWithCanvas().AffineInverse() * viewportPos;

    (Vector2 Centre, double Dist) PinchState()
    {
        var two = _touches.OrderBy(kv => kv.Key).Take(2).Select(kv => kv.Value).ToArray();
        return ((two[0] + two[1]) / 2f, two[0].DistanceTo(two[1]));
    }

    void StartPinch()
    {
        _pinching = true;
        _tap.Cancel();            // two fingers never select
        _ignoreUntilRelease = true;
        (_pinchCentre, _pinchDist) = PinchState();
    }

    void UpdatePinch()
    {
        var (centre, dist) = PinchState();
        if (_pinchDist > 1 && dist > 1)
        {
            _camera!.Pinch(dist / _pinchDist, _pinchCentre.X, _pinchCentre.Y, centre.X, centre.Y);
            QueueRedraw();
        }
        _pinchCentre = centre;
        _pinchDist = dist;
    }

    void Refresh()
    {
        if (_map != null && _camera != null)
        {
            if (Size.X > 0 && Size.Y > 0)
            {
                _camera.SetView(Size.X, Size.Y);
                _viewReady = true;
                ApplyPendingFocus();
            }
            _renderer.Prepare(CurrentScene(_map));
        }
        QueueRedraw();
    }

    void ApplyPendingFocus()
    {
        if (_pendingFocus is not { } f || _camera == null || !_viewReady) return;
        _camera.SetScaleAndCenter(f.Scale, f.Point.X, f.Point.Y);
        _pendingFocus = null;
    }

    MapScene CurrentScene(CityMap map) => new(map, Fit, Size, _display, _selectedId);

    public override void _Draw()
    {
        if (_map == null || _camera == null) return;
        long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
        _renderer.Draw(this, CurrentScene(_map));
        KeepTimeControlsOnTop();
        LastDrawMicroseconds = (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1_000_000 / System.Diagnostics.Stopwatch.Frequency;
    }

    /// <summary>
    /// The renderer adds its drawing layers as children of this view when it first draws, after the scene's own children, and a layer
    /// paints over every sibling before it. The time controls would sit under the map (bug report 2027-01-01: glyphs cut off), so
    /// they are moved back to the last child, the top-most, after every draw (a no-op when already last).
    /// </summary>
    void KeepTimeControlsOnTop()
    {
        var tc = GetNodeOrNull<TimeControls>("TimeControls");
        int last = GetChildCount() - 1;
        if (tc != null && tc.GetIndex() != last) MoveChild(tc, last);
    }
}
