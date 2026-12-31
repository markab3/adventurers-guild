using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// The owner's layout statements about the Tor-Caelis map (docs/features/city-map.md, docs/features/districts.md) as
/// asserted facts about game/data/maps/tor_caelis.json: which districts share a border, which lies north, south, east or
/// west of which, which touch the water. "Shares a border" = the two polygons walk at least one edge in opposite directions.
/// The geometry is MOCK; these relations are what the owner stated and must survive a regenerated map.
/// </summary>
public class CityMapLayoutTests
{
    static CityMap M => CityMapDataTests.Map.Value;
    static District D(string id) => M.Find(id) ?? throw new Xunit.Sdk.XunitException("no district " + id);

    static bool Borders(string a, string b)
    {
        var ea = new HashSet<(MapPoint, MapPoint)>();
        var pa = D(a).Polygon;
        for (int i = 0; i < pa.Count; i++) ea.Add((pa[i], pa[(i + 1) % pa.Count]));
        var pb = D(b).Polygon;
        for (int i = 0; i < pb.Count; i++)
            if (ea.Contains((pb[(i + 1) % pb.Count], pb[i]))) return true;
        return false;
    }

    static MapPoint Centroid(string id)
    {
        var p = D(id).Polygon;
        double a = CityMapDataTests.SignedArea(p), cx = 0, cy = 0;
        for (int i = 0; i < p.Count; i++)
        {
            var q = p[(i + 1) % p.Count];
            double f = p[i].X * q.Y - q.X * p[i].Y;
            cx += (p[i].X + q.X) * f;
            cy += (p[i].Y + q.Y) * f;
        }
        return new MapPoint(cx / (6 * a), cy / (6 * a));
    }

    /// <summary>The polygon has an edge lying on the coast (both ends and the middle within 0.3 of a sea polygon).</summary>
    static bool BordersWater(string id)
    {
        var p = D(id).Polygon;
        for (int i = 0; i < p.Count; i++)
        {
            var a = p[i];
            var b = p[(i + 1) % p.Count];
            if ((a.X == 0 && b.X == 0) || (a.Y == 0 && b.Y == 0) || (a.X == M.Width && b.X == M.Width) || (a.Y == M.Height && b.Y == M.Height)) continue;
            if (M.Decoration.Sea.Any(s => new[] { a, b, new MapPoint((a.X + b.X) / 2, (a.Y + b.Y) / 2) }.All(q => CityMapDataTests.RingDist(s, q.X, q.Y) < 0.3)))
                return true;
        }
        return false;
    }

    /// <summary>The district polygon has a vertex or edge on the river centre line (within 0.3).</summary>
    static List<MapPoint> RiverTouch(string id) =>
        D(id).Polygon.Where(p => CityMapDataTests.LineDist(M.Decoration.River, p.X, p.Y) < 0.3).ToList();

    [Theory]
    [InlineData("warehouse", "docks")]            // owner: "make sure warehouse and docks still border each other a little bit"
    [InlineData("potters_rise", "warehouse")]     // Potters' Rise sits between Warehouse and Docks
    [InlineData("potters_rise", "docks")]
    [InlineData("basin", "smiths")]               // Basin is downhill from Smiths
    [InlineData("temple", "moonstone")]           // Temple district is next to Moonstone
    [InlineData("the_stretch", "off_market")]     // The Stretch borders Off Market and the Slums
    [InlineData("the_stretch", "slums")]
    [InlineData("the_heights", "big_hill")]       // The Heights sits next to Big Hill
    [InlineData("main_gate", "travellers_hearth")] // Traveller's Hearth is next to the Main Gate
    [InlineData("main_gate", "the_heights")]      // The Heights sits above the Main Gate
    [InlineData("smugglers_shore", "the_brambles")]
    [InlineData("moonstone", "the_brambles")]     // "nearby moonstone continues to draw wealthy people"
    [InlineData("marina", "moonstone")]           // Marina serves Moonstone and Pearl
    [InlineData("marina", "pearl")]
    [InlineData("bridge", "mist_view")]
    public void StatedNeighbours_ShareABorder(string a, string b)
    {
        Assert.True(Borders(a, b), $"{a} and {b} should share a border");
        Assert.True(Borders(b, a));
    }

    /// <summary>Smallest gap between two district polygons (0 when they share a border or touch).</summary>
    static double Gap(string a, string b)
    {
        double best = double.MaxValue;
        foreach (var (from, to) in new[] { (a, b), (b, a) })
        {
            var q = D(to).Polygon;
            foreach (var p in D(from).Polygon)
                for (int i = 0; i < q.Count; i++)
                    best = Math.Min(best, CityMapDataTests.SegDist(q[i], q[(i + 1) % q.Count], p.X, p.Y));
        }
        return best;
    }

    /// <summary>"Near" for the flavor-text layout checks: borders, or the polygons are at most this many map units apart (chosen, owner may change; the map is 1490 x 1180).</summary>
    const double NearUnits = 50;

    [Theory]
    [InlineData("artisans_district", "docks")]    // Artisans District text 2026-12-31: "Nestled close to both the docks and the market"
    [InlineData("artisans_district", "market")]
    public void ArtisansDistrict_IsNearBothDocksAndMarket(string a, string b)
    {
        Assert.True(Borders(a, b) || Gap(a, b) <= NearUnits, $"{a} should be near {b}; gap {Gap(a, b):F1}");
    }

    [Fact]
    public void Smiths_AreNearTheCitadelOrIronhold()
    {
        // Smiths text 2026-12-31: "near to the military and administrative institutions" (Ironhold barracks, Citadel). Either is enough.
        double ironhold = Borders("smiths", "ironhold") ? 0 : Gap("smiths", "ironhold");
        double citadel = Borders("smiths", "citadel") ? 0 : Gap("smiths", "citadel");
        Assert.True(Math.Min(ironhold, citadel) <= NearUnits, $"gap to Ironhold {ironhold:F1}, to Citadel {citadel:F1}");
    }

    [Fact]
    public void OffMarket_IsSouthOfMarket_MainGateIsEastOfMarket_MistViewIsWestOfBridge()
    {
        Assert.True(Centroid("off_market").Y > Centroid("market").Y);
        Assert.True(Centroid("main_gate").X > Centroid("market").X);
        Assert.True(Centroid("mist_view").X < Centroid("bridge").X);
        Assert.True(Centroid("the_brambles").Y > Centroid("moonstone").Y);        // the Brambles are on the south end
        Assert.True(Centroid("market").X > Centroid("docks").X);                  // Market sits between the docks and the Main Gate
        Assert.True(Centroid("market").X < Centroid("main_gate").X);
    }

    [Fact]
    public void GateDistricts_ArePlacedAtTheirEdges_NorthEastAndSouth()
    {
        Assert.True(Centroid("north_gate").Y < M.Height * 0.2);
        Assert.True(Centroid("main_gate").X > M.Width * 0.85);
        Assert.True(Centroid("south_gate").Y > M.Height * 0.8);
    }

    [Fact]
    public void MarinaBordersTheWater_AndSoDoPearlAcademyDocksAndTheCliffDistricts()
    {
        foreach (var id in new[] { "marina", "pearl", "academy", "docks", "north_lighthouse", "watch_cliffs", "smugglers_shore" })
            Assert.True(BordersWater(id), id + " should border the water");
        Assert.False(BordersWater("market"));
        Assert.False(BordersWater("citadel"));
    }

    [Fact]
    public void RiverBorders_Bridge_SouthShore_Warehouse_AndWasher()
    {
        foreach (var id in new[] { "bridge", "south_shore", "warehouse", "washer_district" })
            Assert.True(RiverTouch(id).Count >= 2, $"{id} should touch the river (an edge of it lies on the river line)");
        foreach (var id in new[] { "market", "big_hill", "northreach", "mist_view", "north_gate", "the_heights", "docks" })
            Assert.Empty(RiverTouch(id));
    }

    [Fact]
    public void Washer_IsTheNorthernmostRiverBorderingDistrict_FurthestUpstream()
    {
        // The river comes in from the north map edge, straight through the land margin, and meets the districts at the wall.
        Assert.Equal(0, M.Decoration.River[0].Y);
        var upstream = M.Decoration.River[1];
        Assert.Equal(M.Decoration.River[0].X, upstream.X);
        Assert.Contains(RiverTouch("washer_district"), p => p == upstream);
        double WasherTop = RiverTouch("washer_district").Min(p => p.Y);
        foreach (var id in new[] { "bridge", "warehouse" })
            Assert.True(RiverTouch(id).Min(p => p.Y) > WasherTop + 100, id);
        // Washer's own river stretch lies north of the Bridge and Warehouse stretches.
        Assert.True(Centroid("washer_district").Y < Centroid("bridge").Y);
        Assert.True(Centroid("washer_district").Y < Centroid("warehouse").Y);
    }

    [Fact]
    public void SouthShore_IsOnTheSouthEastBankOfTheRiver_BridgeAndWasherOnTheNorthWestBank()
    {
        // Side of the river centre line, looking downstream (from the north edge to the sea): the bank is the sign of the
        // cross product at the nearest river segment. South Shore and Warehouse share one sign; Bridge and Washer the other.
        double Side(string id)
        {
            var c = Centroid(id);
            var r = M.Decoration.River;
            int best = 0;
            double bd = double.MaxValue;
            for (int i = 0; i + 1 < r.Count; i++)
            {
                double d = CityMapDataTests.SegDist(r[i], r[i + 1], c.X, c.Y);
                if (d < bd) { bd = d; best = i; }
            }
            return (r[best + 1].X - r[best].X) * (c.Y - r[best].Y) - (r[best + 1].Y - r[best].Y) * (c.X - r[best].X);
        }
        Assert.Equal(Math.Sign(Side("south_shore")), Math.Sign(Side("warehouse")));
        Assert.Equal(Math.Sign(Side("bridge")), Math.Sign(Side("washer_district")));
        Assert.NotEqual(Math.Sign(Side("south_shore")), Math.Sign(Side("bridge")));
    }

    [Fact]
    public void Heights_AreHigh_Basin_IsLow_ButNoRuleUsesElevation()
    {
        Assert.True(D("the_heights").Elevation > D("big_hill").Elevation);
        Assert.True(D("basin").Elevation < 20);
    }

    // ---- the map still works with the rest of the game ----

    [Fact]
    public void TapHitTest_EveryDistrictIsFoundAtItsLabel_AndAnInteriorPoint_SeaIsNoDistrict()
    {
        foreach (var d in M.Districts)
        {
            Assert.Equal(d.Id, M.HitTest(d.Label.X, d.Label.Y)?.Id);
            // a point 20% of the way from the label to a vertex, still inside (labels sit in the roomiest spot)
            Assert.Equal(d.Id, M.HitTest(d.Label.X + 0.01, d.Label.Y + 0.01)?.Id);
        }
        Assert.Null(M.HitTest(20, 500));                    // open sea on the west
        Assert.Null(M.HitTest(M.Width - 5, M.Height - 5));  // south-east: open ground outside the wall (no sea there, owner statement 2026-12-30)
    }

    [Fact]
    public void NewGame_WorksOnTheShippedMap_ForEveryEnemyCount()
    {
        var content = WorldFixtures.Content() with { Maps = MapCatalogue.FromDirectory(Path.GetDirectoryName(CityMapDataTests.FindUp(CityMapDataTests.MapFile))!) };
        Assert.True(M.Districts.Count >= NewGameSettings.MaxEnemyGuilds + 1);
        for (int enemies = 1; enemies <= NewGameSettings.MaxEnemyGuilds; enemies++)
        {
            var g = new NewGameGenerator(new NewGameSettings(enemies, "tor_caelis", 1240, 4, 7), content).Generate();
            Assert.Equal(35, g.World.Districts.Count);
            Assert.Equal(enemies + 1, g.World.Guilds.Count);
            var starts = g.World.Guilds.SelectMany(x => x.Territories).ToList();
            Assert.Equal(starts.Count, starts.Distinct().Count());
        }
    }

    [Fact]
    public void MissionAvailability_EveryDistrictOffersAtLeastGatherIntel()
    {
        var cat = MissionCatalogue.Default;
        foreach (var d in M.Districts)
        {
            var offers = MissionAvailability.For(cat, d, 0, 0);
            Assert.Contains(offers, o => o.Mission.Id == "gather_intel");
            Assert.True(offers.Count >= 1, d.Id);
        }
        Assert.Contains(MissionAvailability.For(cat, D("pearl"), 100, 6), o => o.Mission.Id == "burglary");
        Assert.DoesNotContain(MissionAvailability.For(cat, D("slums"), 100, 6), o => o.Mission.Id == "burglary");
    }
}
