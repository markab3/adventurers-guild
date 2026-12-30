using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// The owner's statement of 2026-12-30 (verbatim in docs/features/city-map.md) as tests on game/data/maps/tor_caelis.json:
/// "There is not water to the southeast on the map. Slums, Stretch, and Commons have wall bordering them on that side and
/// there is land on the other side. Also the wall should not extend to the edge of the map. Include some land between the
/// edge and the wall". The land margin of at least 80 map units (chosen, owner may change) is the value the card set; the
/// file uses 90. The wall, the sea and the open ground are decoration: none of it takes a tap.
/// </summary>
public class CityWallTests
{
    /// <summary>The smallest land margin the card allows (map units).</summary>
    const double MinMargin = 80;

    static CityMap M => CityMapDataTests.Map.Value;
    static IReadOnlyList<MapPoint> Wall => M.Decoration.Walls.Single().Points;

    static double LineDist(IReadOnlyList<MapPoint> line, MapPoint p) => CityMapDataTests.LineDist(line, p.X, p.Y);

    /// <summary>The walled land: the wall from the northern coast to the southern coast, closed along the west coast.</summary>
    internal static List<MapPoint> CityOutline(CityMap m)
    {
        var wall = m.Decoration.Walls.Single().Points;
        var coast = m.Decoration.Sea.First(s => s.Contains(wall[0]) && s.Contains(wall[^1]));
        int i0 = IndexOf(coast, wall[0]), i1 = IndexOf(coast, wall[^1]);
        var outline = new List<MapPoint>(wall);
        for (int i = i1 - 1; i > i0; i--) outline.Add(coast[i]);   // back up the coast (the coast runs north to south in the sea ring)
        return outline;
    }

    static int IndexOf(IReadOnlyList<MapPoint> ring, MapPoint p)
    {
        for (int i = 0; i < ring.Count; i++) if (ring[i] == p) return i;
        throw new Xunit.Sdk.XunitException("the wall end " + p + " is not a point of the sea coast");
    }

    static bool OutsideWall(double x, double y) => !CityMapDataTests.InRing(CityOutline(M), x, y);

    [Fact]
    public void NoSeaInTheSouthEast_TheSeaIsOnTheWestAndSouthWestOnly()
    {
        foreach (var s in M.Decoration.Sea)
        {
            Assert.All(s, p => Assert.True(p.X < M.Width * 0.5, $"sea point {p} is east of the middle of the map"));
            // the south-east region: east of x = 900 and south of the Main Gate band (y >= 700)
            for (double x = 900.37; x < M.Width; x += 10)
                for (double y = 700.61; y < M.Height; y += 10)
                    Assert.False(CityMapDataTests.InRing(s, x, y), $"({x},{y}) is sea");
        }
        // the west and south-west are still sea at the map edge
        Assert.Contains(M.Decoration.Sea, s => CityMapDataTests.InRing(s, 20, 500));
        Assert.Contains(M.Decoration.Sea, s => CityMapDataTests.InRing(s, 60, M.Height - 20));
    }

    [Fact]
    public void TheWall_NeverComesWithinTheMarginOfTheNorthEastOrSouthEdge()
    {
        foreach (var p in Wall)
        {
            Assert.True(p.Y >= MinMargin, $"wall point {p} is {p.Y} from the north edge");
            Assert.True(M.Width - p.X >= MinMargin, $"wall point {p} is {M.Width - p.X} from the east edge");
            Assert.True(M.Height - p.Y >= MinMargin, $"wall point {p} is {M.Height - p.Y} from the south edge");
        }
        // the districts too: the land outside the wall is a band of at least the margin on each side
        Assert.True(M.Districts.SelectMany(d => d.Polygon).Min(p => p.Y) >= MinMargin);
        Assert.True(M.Districts.SelectMany(d => d.Polygon).Max(p => p.X) <= M.Width - MinMargin);
        Assert.True(M.Districts.SelectMany(d => d.Polygon).Max(p => p.Y) <= M.Height - MinMargin);
    }

    [Theory]
    [InlineData("slums")]
    [InlineData("the_stretch")]
    [InlineData("commons")]
    public void SlumsStretchAndCommons_HaveTheWallOnTheirEastOrSouthEastSide(string id)
    {
        var d = M.Find(id)!;
        bool touches = false;
        for (int i = 0; i < d.Polygon.Count; i++)
        {
            var a = d.Polygon[i];
            var b = d.Polygon[(i + 1) % d.Polygon.Count];
            var mid = new MapPoint((a.X + b.X) / 2, (a.Y + b.Y) / 2);
            if (new[] { a, b, mid }.All(p => LineDist(Wall, p) < 0.3) && mid.X > 900) touches = true;
        }
        Assert.True(touches, $"{id} has no edge on the wall (east or south-east side)");
    }

    [Fact]
    public void TheWall_IsOneContinuousLineFromTheNorthernCoastToTheSouthernCoast_AroundNorthEastSouthEastAndSouth()
    {
        var walls = M.Decoration.Walls;
        Assert.Single(walls);   // one polyline: no gap anywhere along it
        var w = walls[0].Points;
        for (int i = 1; i < w.Count; i++)
            Assert.True(Math.Abs(w[i].X - w[i - 1].X) + Math.Abs(w[i].Y - w[i - 1].Y) > 0.01, $"repeated wall point {w[i]}");
        Assert.True(M.Decoration.Sea.Any(s => CityMapDataTests.RingDist(s, w[0].X, w[0].Y) < 0.3), "the wall starts on the coast");
        Assert.True(M.Decoration.Sea.Any(s => CityMapDataTests.RingDist(s, w[^1].X, w[^1].Y) < 0.3), "the wall ends on the coast");
        Assert.True(w[0].Y < M.Height * 0.2 && w[^1].Y > M.Height * 0.8, "from the north to the south");
        // it passes the north, the east and the south-east and the south
        Assert.Contains(w, p => p.Y < 100 && p.X > M.Width * 0.7);
        Assert.Contains(w, p => p.X > M.Width - 100 && p.Y > M.Height * 0.2 && p.Y < M.Height * 0.5);
        Assert.Contains(w, p => p.X > M.Width * 0.8 && p.Y > M.Height * 0.55 && p.Y < M.Height * 0.9);
        Assert.Contains(w, p => p.Y > M.Height - 100 && p.X < M.Width * 0.7);
        // no single segment is a leap across the city (the east wall is long, but a gap would be much longer)
        for (int i = 1; i < w.Count; i++)
            Assert.True(Math.Sqrt(Math.Pow(w[i].X - w[i - 1].X, 2) + Math.Pow(w[i].Y - w[i - 1].Y, 2)) < 400, $"long segment before {w[i]}");
        // the wall line is the border of the walled land: a simple closed outline
        Assert.Equal(CityOutline(M).Count, CityOutline(M).Distinct().Count());
    }

    [Fact]
    public void Gates_LieOnTheWall_InTheirOwnDistricts_AndThereAreThree()
    {
        Assert.Equal(new[] { "main_gate", "north_gate", "south_gate" }, M.Decoration.Gates.Select(g => g.Id).OrderBy(i => i, StringComparer.Ordinal));
        foreach (var g in M.Decoration.Gates)
        {
            Assert.Equal(g.Id, g.DistrictId);
            var d = M.Find(g.DistrictId)!;
            Assert.True(LineDist(Wall, g.Point) < 0.01, $"gate {g.Id} is on the wall");
            // the wall is the district's border, so the gate is on the polygon edge: inside or within the border tolerance
            Assert.True(d.Contains(g.Point.X, g.Point.Y) || CityMapDataTests.RingDist(d.Polygon, g.Point.X, g.Point.Y) < 0.3, $"gate {g.Id} is in its district");
        }
        var main = M.Decoration.Gates.Single(g => g.Id == "main_gate").Point;
        Assert.True(main.X > M.Width * 0.9 && main.X <= M.Width - MinMargin, "Main Gate on the east side, inside the margin");
        Assert.True(M.Decoration.Gates.Single(g => g.Id == "north_gate").Point.Y < M.Height * 0.2);
        Assert.True(M.Decoration.Gates.Single(g => g.Id == "south_gate").Point.Y > M.Height * 0.8);
    }

    [Fact]
    public void NoDistrictExtendsPastTheWall()
    {
        var outline = CityOutline(M);
        foreach (var d in M.Districts)
            for (int i = 0; i < d.Polygon.Count; i++)
            {
                var a = d.Polygon[i];
                var b = d.Polygon[(i + 1) % d.Polygon.Count];
                var mid = new MapPoint((a.X + b.X) / 2, (a.Y + b.Y) / 2);
                foreach (var p in new[] { a, mid })
                    Assert.True(CityMapDataTests.InRing(outline, p.X, p.Y) || CityMapDataTests.RingDist(outline, p.X, p.Y) < 0.3,
                        $"{d.Id}: {p} is outside the wall");
            }
    }

    [Fact]
    public void TapsOutsideTheWall_SelectNothing_LikeWater()
    {
        // the land margin on every side, the south-east land beyond the wall, the corners
        var outside = new[]
        {
            new MapPoint(700, 40), new MapPoint(1200, 20), new MapPoint(M.Width - 40, 40), new MapPoint(M.Width - 40, 300),
            new MapPoint(M.Width - 30, 700), new MapPoint(1380, 1000), new MapPoint(1300, 1100), new MapPoint(1100, 1150),
            new MapPoint(500, M.Height - 40), new MapPoint(300, M.Height - 30), new MapPoint(M.Width - 5, M.Height - 5),
            new MapPoint(20, 500),   // sea
        };
        foreach (var p in outside)
            Assert.Null(M.HitTest(p.X, p.Y));
        // sampled over the whole map: every point outside the wall (land or sea) selects nothing; inside, something
        var outline = CityOutline(M);
        int outsideHits = 0, insideMisses = 0;
        for (double x = 2.37; x < M.Width; x += 11)
            for (double y = 2.61; y < M.Height; y += 11)
            {
                bool inside = CityMapDataTests.InRing(outline, x, y);
                var hit = M.HitTest(x, y);
                if (!inside && hit != null) outsideHits++;
                if (inside && hit == null) insideMisses++;
            }
        Assert.Equal(0, outsideHits);
        Assert.Equal(0, insideMisses);
        // just inside the wall in the south-east a district is found
        Assert.Equal("the_stretch", M.HitTest(1290, 900)?.Id);
    }

    [Fact]
    public void ThereIsOpenGroundOutsideTheWall_OnEverySideThatHasLand()
    {
        Assert.True(OutsideWall(700, 40) && OutsideWall(M.Width - 40, 300) && OutsideWall(1380, 1000) && OutsideWall(500, M.Height - 40));
        Assert.All(new[] { (700.0, 40.0), (M.Width - 40, 300.0), (1380.0, 1000.0), (500.0, M.Height - 40) },
            p => Assert.DoesNotContain(M.Decoration.Sea, s => CityMapDataTests.InRing(s, p.Item1, p.Item2)));
    }
}
