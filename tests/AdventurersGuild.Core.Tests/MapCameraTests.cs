using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

public class MapCameraTests
{
    // Map 1000 x 1100 in a 400 x 400 view: fit scale is 400/1100.
    static MapCamera Cam()
    {
        var c = new MapCamera(1000, 1100);
        c.SetView(400, 400);
        return c;
    }

    [Fact]
    public void FirstView_ShowsWholeMapCentred()
    {
        var c = Cam();
        Assert.Equal(400.0 / 1100, c.Scale, 9);
        Assert.Equal(c.MinScale, c.Scale, 9);
        var centre = c.ToMap(200, 200);
        Assert.Equal(500, centre.X, 6);
        Assert.Equal(550, centre.Y, 6);
    }

    [Fact]
    public void ToMapToView_RoundTrip()
    {
        var c = Cam();
        c.ZoomAbout(4, 120, 90);
        c.PanBy(-30, -40);
        var v = c.ToView(333, 444);
        var m = c.ToMap(v.X, v.Y);
        Assert.Equal(333, m.X, 6);
        Assert.Equal(444, m.Y, 6);
    }

    [Fact]
    public void ZoomAbout_KeepsPointUnderFingerFixed()
    {
        var c = Cam();
        c.ZoomAbout(2.2, 300, 150);
        var before = c.ToMap(300, 150);
        c.ZoomAbout(1.5, 300, 150);
        var after = c.ToMap(300, 150);
        Assert.Equal(before.X, after.X, 6);
        Assert.Equal(before.Y, after.Y, 6);
    }

    [Fact]
    public void Zoom_IsClampedToMinAndMax()
    {
        var c = Cam();
        c.ZoomAbout(0.01, 200, 200);
        Assert.Equal(c.MinScale, c.Scale, 9);
        c.ZoomAbout(1000, 200, 200);
        Assert.Equal(MapCamera.DefaultMaxScale, c.Scale, 9);
    }

    [Fact]
    public void Pan_CannotLeaveTheMap_NoEmptyBorderWhenMapIsLarger()
    {
        var c = Cam();
        c.SetScaleAndCenter(1, 500, 550);   // map is 1000 x 1100 px, view 400 x 400
        c.PanBy(5000, 5000);                // drag far right/down
        Assert.Equal(0, c.OffsetX, 9);
        Assert.Equal(0, c.OffsetY, 9);
        c.PanBy(-99999, -99999);
        Assert.Equal(400 - 1000, c.OffsetX, 9);
        Assert.Equal(400 - 1100, c.OffsetY, 9);
        // the view always lies inside the map
        var tl = c.ToMap(0, 0);
        var br = c.ToMap(400, 400);
        Assert.InRange(tl.X, 0, 1000);
        Assert.InRange(br.Y, 0, 1100);
    }

    [Fact]
    public void Pan_MovesMapWithTheFinger()
    {
        var c = Cam();
        c.SetScaleAndCenter(1, 500, 550);
        var before = c.ToMap(200, 200);
        c.PanBy(-40, 25);
        var after = c.ToMap(200, 200);
        Assert.Equal(before.X + 40, after.X, 6);
        Assert.Equal(before.Y - 25, after.Y, 6);
    }

    [Fact]
    public void WholeMapSmallerThanView_StaysCentred()
    {
        var c = Cam();           // fit: map is 363.6 px wide in a 400 px view
        c.PanBy(80, 0);
        Assert.Equal((400 - 1000 * c.Scale) / 2, c.OffsetX, 6);
    }

    [Fact]
    public void Pinch_MapPointUnderOldCentreFollowsTheNewCentre()
    {
        var c = Cam();
        c.SetScaleAndCenter(1, 500, 550);
        var m = c.ToMap(180, 220);
        c.Pinch(1.4, 180, 220, 200, 210);
        var v = c.ToView(m.X, m.Y);
        Assert.Equal(200, v.X, 6);
        Assert.Equal(210, v.Y, 6);
        Assert.Equal(1.4, c.Scale, 9);
    }

    [Fact]
    public void ViewResize_KeepsCentrePoint()
    {
        var c = Cam();
        c.SetScaleAndCenter(1.5, 700, 300);
        c.SetView(300, 500);
        var m = c.ToMap(150, 250);
        Assert.Equal(700, m.X, 6);
        Assert.Equal(300, m.Y, 6);
    }

    [Fact]
    public void DegenerateView_IsIgnored()
    {
        var c = new MapCamera(100, 100);
        c.SetView(0, 50);
        c.PanBy(10, 10);          // no view yet: nothing to clamp against, must not throw
        Assert.Equal(1, c.MinScale);
    }

    [Fact]
    public void HitTest_InMapCoordinates_AfterZoomAndPan()
    {
        // Two districts side by side in a 1000 x 1100 map.
        var a = new District("a", "A", "", "t", new[] { new MapPoint(0, 0), new MapPoint(500, 0), new MapPoint(500, 1100), new MapPoint(0, 1100) }, new MapPoint(250, 550));
        var b = new District("b", "B", "", "t", new[] { new MapPoint(500, 0), new MapPoint(1000, 0), new MapPoint(1000, 1100), new MapPoint(500, 1100) }, new MapPoint(750, 550));
        var map = new CityMap(1000, 1100, new[] { a, b });
        var c = Cam();

        string? Tap(double vx, double vy)
        {
            var m = c.ToMap(vx, vy);
            return map.HitTest(m.X, m.Y)?.Id;
        }

        // Fully zoomed out the view centre (map x 500) is on the border: the district listed first wins.
        Assert.Equal("a", Tap(200, 200));
        // Zoom 2x on a's label: a tap at the view centre hits a.
        c.SetScaleAndCenter(2, 250, 550);
        Assert.Equal("a", Tap(200, 200));
        // b's label is off screen to the right. Drag the map left by 900 px and it comes into view.
        var vb0 = c.ToView(750, 550);
        Assert.True(vb0.X > 400);
        c.PanBy(-900, 0);
        var vb = c.ToView(750, 550);
        Assert.Equal(vb0.X - 900, vb.X, 6);
        Assert.InRange(vb.X, 0, 400);
        Assert.Equal("b", Tap(vb.X, vb.Y));
        // The hit test follows the camera: the old screen position of b's label is now outside the map.
        Assert.NotEqual("b", Tap(vb.X + 900, vb.Y));
        // A point outside the map (in the letterbox) hits nothing once zoomed out again.
        c.ShowAll();
        Assert.Null(Tap(1, 200));
    }
}

public class TapDetectorTests
{
    [Fact]
    public void SmallMovement_IsStillATap()
    {
        var t = new TapDetector(10);
        t.Begin(100, 100);
        Assert.False(t.Move(104, 103));
        Assert.True(t.End());
    }

    [Fact]
    public void MovementBeyondThreshold_IsADrag_EvenIfItReturns()
    {
        var t = new TapDetector(10);
        t.Begin(100, 100);
        Assert.True(t.Move(100, 115));
        Assert.True(t.Move(100, 100));
        Assert.False(t.End());
    }

    [Fact]
    public void Cancelled_NeverTaps_AndNothingWithoutBegin()
    {
        var t = new TapDetector(10);
        t.Begin(0, 0);
        t.Cancel();
        Assert.False(t.End());
        Assert.False(t.End());
    }
}

public class LabelPlacementTests
{
    [Fact]
    public void Overlapping_LowerPriorityIsHidden_NonOverlappingKept()
    {
        var ids = LabelPlacement.Choose(new[]
        {
            new LabelCandidate("low", 0, 0, 50, 14, true, 1),
            new LabelCandidate("high", 40, 5, 50, 14, true, 5),
            new LabelCandidate("far", 200, 200, 50, 14, true, 0),
        });
        Assert.Equal(new[] { "high", "far" }, ids);
    }

    [Fact]
    public void LabelThatDoesNotFitItsDistrict_IsHidden()
    {
        var ids = LabelPlacement.Choose(new[] { new LabelCandidate("x", 0, 0, 50, 14, false, 9) });
        Assert.Empty(ids);
    }
}
