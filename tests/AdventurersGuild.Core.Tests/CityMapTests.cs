using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

public class CityMapTests
{
    static District Poly(string id, params (double x, double y)[] pts) =>
        new(id, id, "", "t", pts.Select(p => new MapPoint(p.x, p.y)).ToArray(), new MapPoint(0, 0));

    // L shape: the notch (5..10, 0..5) is outside.
    static District L() => Poly("L", (0, 0), (5, 0), (5, 5), (10, 5), (10, 10), (0, 10));

    [Fact]
    public void Square_InsideAndOutside()
    {
        var d = Poly("sq", (0, 0), (10, 0), (10, 10), (0, 10));
        Assert.True(d.Contains(5, 5));
        Assert.False(d.Contains(-1, 5));
        Assert.False(d.Contains(5, 11));
    }

    [Fact]
    public void Concave_NotchIsOutside_ArmsAreInside()
    {
        var d = L();
        Assert.True(d.Contains(2, 2));
        Assert.True(d.Contains(2, 8));
        Assert.True(d.Contains(8, 8));
        Assert.False(d.Contains(8, 2));   // inside the bounding box, in the notch
        Assert.False(d.Contains(7.5, 4.9));
    }

    [Fact]
    public void Concave_UShape_GapBetweenArmsIsOutside()
    {
        var u = Poly("U", (0, 0), (3, 0), (3, 6), (6, 6), (6, 0), (9, 0), (9, 9), (0, 9));
        Assert.True(u.Contains(1.5, 3));
        Assert.True(u.Contains(7.5, 3));
        Assert.True(u.Contains(4.5, 8));
        Assert.False(u.Contains(4.5, 3));
    }

    [Fact]
    public void BorderAndVertexCountAsInside()
    {
        var d = L();
        Assert.True(d.Contains(0, 5));      // left edge
        Assert.True(d.Contains(5, 2));      // inner edge of the notch
        Assert.True(d.Contains(7, 5));      // notch floor
        Assert.True(d.Contains(5, 5));      // reflex vertex
        Assert.True(d.Contains(10, 10));    // corner
    }

    [Fact]
    public void SharedBorder_ResolvesToFirstListedDistrict()
    {
        var a = Poly("a", (0, 0), (5, 0), (5, 5), (0, 5));
        var b = Poly("b", (5, 0), (10, 0), (10, 5), (5, 5));
        var map = new CityMap(10, 5, new[] { a, b });
        Assert.Equal("a", map.HitTest(5, 2.5)!.Id);   // on the shared edge
        Assert.Equal("a", map.HitTest(5, 0)!.Id);     // shared vertex
        Assert.Equal("a", map.HitTest(4.99, 2.5)!.Id);
        Assert.Equal("b", map.HitTest(5.01, 2.5)!.Id);
        var reversed = new CityMap(10, 5, new[] { b, a });
        Assert.Equal("b", reversed.HitTest(5, 2.5)!.Id);
    }

    [Fact]
    public void HitTest_ConcaveDistrictLeavesNotchToNeighbour()
    {
        var notch = Poly("notch", (5, 0), (10, 0), (10, 5), (5, 5));
        var map = new CityMap(10, 10, new[] { L(), notch });
        Assert.Equal("notch", map.HitTest(8, 2)!.Id);
        Assert.Equal("L", map.HitTest(2, 2)!.Id);
        Assert.Null(map.HitTest(20, 20));
    }

    [Fact]
    public void Constructor_RejectsTooFewPoints()
    {
        Assert.Throws<ArgumentException>(() => Poly("x", (0, 0), (1, 1)));
    }

    const string Json = """
    { "width": 10, "height": 10, "districts": [
      { "id": "a", "name": "Alpha", "shortName": "Al", "type": "T", "label": [2, 2],
        "polygon": [[0,0],[5,0],[5,5],[0,5]] },
      { "id": "b", "name": "Beta", "type": "U", "label": [7, 2],
        "polygon": [[5,0],[10,0],[10,5],[5,5]] } ] }
    """;

    [Fact]
    public void FromJson_ReadsDistricts()
    {
        var map = CityMap.FromJson(Json);
        Assert.Equal(10, map.Width);
        Assert.Equal(2, map.Districts.Count);
        var a = map.Find("a")!;
        Assert.Equal("Alpha", a.Name);
        Assert.Equal("Al", a.ShortName);
        Assert.Equal("T", a.DistrictType);
        Assert.Equal(new MapPoint(2, 2), a.Label);
        Assert.Equal(4, a.Polygon.Count);
        Assert.Equal("Beta", map.Find("b")!.ShortName);   // falls back to the name
        Assert.Null(map.Find("zzz"));
    }

    [Theory]
    [InlineData("""{ "width": 1, "height": 1 }""")]
    [InlineData("not json")]
    [InlineData("""{ "width": 1, "height": 1, "districts": [ { "id": "a", "name": "A", "type": "T", "label": [0,0], "polygon": [[0,0],[1,1]] } ] }""")]
    [InlineData("""{ "width": 1, "height": 1, "districts": [ { "id": "a", "name": "A", "type": "T", "label": [0], "polygon": [[0,0],[1,0],[1,1]] } ] }""")]
    [InlineData("""{ "width": 1, "height": 1, "districts": [ { "id": "a", "name": "A", "type": "T", "label": [0,0], "polygon": [[0,0],[1,0],[1,1]] }, { "id": "a", "name": "B", "type": "T", "label": [0,0], "polygon": [[0,0],[1,0],[1,1]] } ] }""")]
    public void FromJson_RejectsBadData(string json)
    {
        Assert.Throws<FormatException>(() => CityMap.FromJson(json));
    }

    [Fact]
    public void MockDataFile_LoadsAndEveryDistrictIsHittableAtItsLabel()
    {
        var path = FindUp("game/data/mock_city_districts.json");
        var map = CityMap.FromJson(File.ReadAllText(path));
        Assert.True(map.Districts.Count >= 20);
        foreach (var d in map.Districts)
        {
            // The label point is placed inside its own district.
            Assert.Equal(d.Id, map.HitTest(d.Label.X, d.Label.Y)?.Id);
        }
    }

    [Fact]
    public void Fit_CentresAndScalesUniformly()
    {
        var fit = MapFit.Compute(360, 340, 390, 400);
        Assert.Equal(390.0 / 360, fit.Scale, 6);
        Assert.Equal(0, fit.OffsetX, 6);
        Assert.Equal((400 - 340 * fit.Scale) / 2, fit.OffsetY, 6);
        var v = fit.ToView(100, 100);
        var m = fit.ToMap(v.X, v.Y);
        Assert.Equal(100, m.X, 6);
        Assert.Equal(100, m.Y, 6);
    }

    [Fact]
    public void Fit_WideAreaLetterboxesSides()
    {
        var fit = MapFit.Compute(100, 100, 300, 100);
        Assert.Equal(1, fit.Scale, 6);
        Assert.Equal(100, fit.OffsetX, 6);
        Assert.Equal(0, fit.OffsetY, 6);
    }

    [Fact]
    public void Fit_DegenerateAreaGivesIdentity()
    {
        Assert.Equal(new MapFit(1, 0, 0), MapFit.Compute(100, 100, 0, 50));
    }

    static string FindUp(string rel)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var p = Path.Combine(dir.FullName, rel);
            if (File.Exists(p)) return p;
            dir = dir.Parent;
        }
        throw new FileNotFoundException(rel);
    }
}
