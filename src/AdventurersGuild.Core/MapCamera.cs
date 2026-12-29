namespace AdventurersGuild.Core;

/// <summary>
/// Pan and zoom of the city map inside a view rectangle. Pure maths, no Godot types.
/// View space = pixels of the map control; map space = coordinates of the district file.
/// view = map * <see cref="Scale"/> + offset. Chosen rules (owner may change, see docs/design/frontend.md):
/// zoom is clamped between <see cref="MinScale"/> (the whole map just fits) and <see cref="MaxScale"/>;
/// pan is clamped so the map always covers the view along an axis where it is larger than the view
/// (it can never be dragged off screen) and is centred along an axis where it is smaller.
/// </summary>
public sealed class MapCamera
{
    /// <summary>MOCK-independent default: highest zoom, in view pixels per map unit (chosen, owner may change).</summary>
    public const double DefaultMaxScale = 2.5;

    bool _hasView;

    public MapCamera(double mapWidth, double mapHeight, double maxScale = DefaultMaxScale)
    {
        if (mapWidth <= 0 || mapHeight <= 0) throw new ArgumentException("Map size must be positive.");
        MapWidth = mapWidth;
        MapHeight = mapHeight;
        MaxScale = maxScale;
        Scale = 1;
    }

    public double MapWidth { get; }
    public double MapHeight { get; }
    public double ViewWidth { get; private set; }
    public double ViewHeight { get; private set; }
    public double MaxScale { get; }
    public double Scale { get; private set; }
    public double OffsetX { get; private set; }
    public double OffsetY { get; private set; }

    /// <summary>Lowest zoom: the whole map fits the view. 1 until the view has a size.</summary>
    public double MinScale => _hasView ? Math.Min(ViewWidth / MapWidth, ViewHeight / MapHeight) : 1;

    /// <summary>The current transform, usable wherever a <see cref="MapFit"/> is.</summary>
    public MapFit Fit => new(Scale, OffsetX, OffsetY);

    public MapPoint ToMap(double viewX, double viewY) => new((viewX - OffsetX) / Scale, (viewY - OffsetY) / Scale);
    public MapPoint ToView(double mapX, double mapY) => new(mapX * Scale + OffsetX, mapY * Scale + OffsetY);

    /// <summary>
    /// Sets the view size. The first valid size shows the whole map; later changes keep the map point
    /// at the centre of the view where it is (rotation, window resize).
    /// </summary>
    public void SetView(double width, double height)
    {
        if (width <= 0 || height <= 0) return;
        if (!_hasView)
        {
            ViewWidth = width;
            ViewHeight = height;
            _hasView = true;
            ShowAll();
            return;
        }
        var centre = ToMap(ViewWidth / 2, ViewHeight / 2);
        ViewWidth = width;
        ViewHeight = height;
        Scale = ClampScale(Scale);
        CenterOn(centre.X, centre.Y);
    }

    /// <summary>Zooms out to the lowest zoom, which shows the whole map (centred).</summary>
    public void ShowAll()
    {
        Scale = MinScale;
        CenterOn(MapWidth / 2, MapHeight / 2);
    }

    /// <summary>Sets the zoom (clamped) and puts the given map point at the view centre (pan clamped).</summary>
    public void SetScaleAndCenter(double scale, double mapX, double mapY)
    {
        Scale = ClampScale(scale);
        CenterOn(mapX, mapY);
    }

    /// <summary>Puts a map point at the view centre, as far as the pan clamp allows.</summary>
    public void CenterOn(double mapX, double mapY)
    {
        OffsetX = ViewWidth / 2 - mapX * Scale;
        OffsetY = ViewHeight / 2 - mapY * Scale;
        ClampOffset();
    }

    /// <summary>Moves the map by a view-space delta (a drag of the finger by dx, dy moves the map by dx, dy).</summary>
    public void PanBy(double dx, double dy)
    {
        OffsetX += dx;
        OffsetY += dy;
        ClampOffset();
    }

    /// <summary>Multiplies the zoom by a factor, keeping the map point under (viewX, viewY) where it is.</summary>
    public void ZoomAbout(double factor, double viewX, double viewY) => SetScaleAbout(Scale * factor, viewX, viewY);

    /// <summary>Sets the zoom (clamped), keeping the map point under (viewX, viewY) where it is, then clamps the pan.</summary>
    public void SetScaleAbout(double scale, double viewX, double viewY)
    {
        double s = ClampScale(scale);
        var m = ToMap(viewX, viewY);
        Scale = s;
        OffsetX = viewX - m.X * s;
        OffsetY = viewY - m.Y * s;
        ClampOffset();
    }

    /// <summary>
    /// One two-finger step: the finger centre moved from (fromX, fromY) to (toX, toY) and the finger distance
    /// changed by <paramref name="factor"/>. Zooms about the new centre while the map point that was under the
    /// old centre follows the fingers.
    /// </summary>
    public void Pinch(double factor, double fromX, double fromY, double toX, double toY)
    {
        double s = ClampScale(Scale * factor);
        var m = ToMap(fromX, fromY);
        Scale = s;
        OffsetX = toX - m.X * s;
        OffsetY = toY - m.Y * s;
        ClampOffset();
    }

    double ClampScale(double s)
    {
        double min = MinScale;
        return Math.Clamp(s, min, Math.Max(min, MaxScale));
    }

    void ClampOffset()
    {
        if (!_hasView) return;
        OffsetX = ClampAxis(OffsetX, MapWidth * Scale, ViewWidth);
        OffsetY = ClampAxis(OffsetY, MapHeight * Scale, ViewHeight);
    }

    static double ClampAxis(double offset, double mapPx, double viewPx) =>
        mapPx <= viewPx ? (viewPx - mapPx) / 2 : Math.Clamp(offset, viewPx - mapPx, 0);
}

/// <summary>
/// Tells a tap from a drag: a press that moves further than the threshold (view pixels) is a drag and
/// can never become a tap, however far it moves back.
/// </summary>
public sealed class TapDetector
{
    /// <summary>Chosen, owner may change.</summary>
    public const double DefaultThreshold = 10;

    readonly double _threshold;
    double _startX, _startY;

    public TapDetector(double threshold = DefaultThreshold) => _threshold = threshold;

    public bool Active { get; private set; }
    public bool Dragging { get; private set; }

    public void Begin(double x, double y)
    {
        Active = true;
        Dragging = false;
        _startX = x;
        _startY = y;
    }

    /// <summary>Feeds a move. Returns true when the press is (now) a drag.</summary>
    public bool Move(double x, double y)
    {
        if (!Active) return false;
        if (!Dragging && Math.Sqrt((x - _startX) * (x - _startX) + (y - _startY) * (y - _startY)) > _threshold)
            Dragging = true;
        return Dragging;
    }

    /// <summary>Ends the press. True when it was a tap (not a drag, not cancelled).</summary>
    public bool End()
    {
        bool tap = Active && !Dragging;
        Active = false;
        Dragging = false;
        return tap;
    }

    /// <summary>Forgets the press (for example when a second finger lands): it can no longer become a tap.</summary>
    public void Cancel()
    {
        Active = false;
        Dragging = false;
    }
}

/// <summary>A label that wants to be drawn: its screen rectangle, whether it fits inside its district and its priority.</summary>
public readonly record struct LabelCandidate(string Id, double X, double Y, double Width, double Height,
    bool FitsDistrict, double Priority);

/// <summary>Chooses which labels to draw at the current zoom so they stay readable and do not overlap.</summary>
public static class LabelPlacement
{
    /// <summary>
    /// Keeps candidates that fit inside their district, highest priority first, skipping any whose rectangle
    /// overlaps one already kept (<paramref name="gap"/> view pixels of air around each). Returns the kept ids.
    /// </summary>
    public static IReadOnlyList<string> Choose(IEnumerable<LabelCandidate> candidates, double gap = 2)
    {
        var kept = new List<LabelCandidate>();
        foreach (var c in candidates.Where(c => c.FitsDistrict).OrderByDescending(c => c.Priority).ThenBy(c => c.Id, StringComparer.Ordinal))
        {
            bool clash = kept.Any(k =>
                c.X < k.X + k.Width + gap && k.X < c.X + c.Width + gap &&
                c.Y < k.Y + k.Height + gap && k.Y < c.Y + c.Height + gap);
            if (!clash) kept.Add(c);
        }
        return kept.Select(k => k.Id).ToList();
    }
}
