using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

public class MapCatalogueTests
{
    [Fact]
    public void ListsMapsInIdOrder_WithNameFromTheFile_OrTheIdWhenAbsent()
    {
        var c = WorldFixtures.Maps();
        Assert.Equal(new[] { "other", "small", "test" }, c.Maps.Select(m => m.Id));
        Assert.Equal(new[] { "other", "Small", "Test Map" }, c.Maps.Select(m => m.Name));
        Assert.Equal("other", c.DefaultMapId);
    }

    [Fact]
    public void LoadsAMapById()
    {
        var c = WorldFixtures.Maps();
        Assert.Equal(3, c.Load("small").Districts.Count);
        Assert.Equal(20, c.Load("other").Districts.Count);
        Assert.Equal("Small", c.Load("small").Name);
        Assert.True(c.Contains("test"));
        Assert.False(c.Contains("nope"));
        Assert.False(c.Contains(null));
        Assert.Throws<ArgumentException>(() => c.Load("nope"));
    }

    [Fact]
    public void DuplicateIdEmptyIdEmptyListAndBadMap_AreRefused()
    {
        string j = WorldFixtures.MapJson(3);
        Assert.Throws<FormatException>(() => new MapCatalogue(new[] { ("a", j), ("a", j) }));
        Assert.Throws<FormatException>(() => new MapCatalogue(new[] { (" ", j) }));
        Assert.Throws<FormatException>(() => new MapCatalogue(Array.Empty<(string, string)>()));
        var ex = Assert.Throws<FormatException>(() => new MapCatalogue(new[] { ("bad", "{}") }));
        Assert.Contains("bad", ex.Message);
    }

    [Fact]
    public void FromDirectory_ReadsJsonFiles_FileNameIsTheId()
    {
        string dir = Path.Combine(Path.GetTempPath(), "agmaps_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(Path.Combine(dir, "alpha.json"), WorldFixtures.MapJson(4, "Alpha Town"));
            File.WriteAllText(Path.Combine(dir, "beta.json"), WorldFixtures.MapJson(5, null));
            File.WriteAllText(Path.Combine(dir, "notes.txt"), "ignored");
            var c = MapCatalogue.FromDirectory(dir);
            Assert.Equal(new[] { "alpha", "beta" }, c.Maps.Select(m => m.Id));
            Assert.Equal("Alpha Town", c.Maps[0].Name);
            Assert.Equal(5, c.Load("beta").Districts.Count);
        }
        finally { Directory.Delete(dir, true); }
    }
}

/// <summary>Every map file shipped in game/data/maps/ must be a valid map (a new data file is checked automatically).</summary>
public class ShippedMapsTests
{
    static readonly Lazy<string> Dir = new(() => Path.GetDirectoryName(CityMapDataTests.FindUp("game/data/maps/tor_caelis.json"))!);

    [Fact]
    public void TheTorCaelisMapIsInTheCatalogue_AsTheDefault()
    {
        var c = MapCatalogue.FromDirectory(Dir.Value);
        Assert.Contains(c.Maps, m => m.Id == "tor_caelis" && m.Name == "Tor-Caelis");
        Assert.Equal("tor_caelis", c.DefaultMapId);
    }

    [Fact]
    public void EveryMap_HasUniqueIds_AtLeast20Districts_ValidPolygons_AndNoOverlaps()
    {
        var c = MapCatalogue.FromDirectory(Dir.Value);
        Assert.Equal(c.Maps.Count, c.Maps.Select(m => m.Id).Distinct().Count());
        foreach (var info in c.Maps)
        {
            var m = c.Load(info.Id);
            string who = info.Id;
            Assert.True(m.Districts.Count >= 20, $"{who}: only {m.Districts.Count} districts");
            Assert.Equal(m.Districts.Count, m.Districts.Select(d => d.Id).Distinct().Count());
            double total = 0;
            foreach (var d in m.Districts)
            {
                var p = d.Polygon;
                double area = CityMapDataTests.SignedArea(p);
                Assert.True(area > 0, $"{who}/{d.Id}: area {area} (one positive orientation for all)");
                total += area;
                foreach (var pt in p)
                {
                    Assert.InRange(pt.X, -0.01, m.Width + 0.01);
                    Assert.InRange(pt.Y, -0.01, m.Height + 0.01);
                }
                for (int i = 0; i < p.Count; i++)
                    for (int j = i + 2; j < p.Count; j++)
                    {
                        if (i == 0 && j == p.Count - 1) continue;
                        Assert.False(CityMapDataTests.Cross(p[i], p[(i + 1) % p.Count], p[j], p[(j + 1) % p.Count]), $"{who}/{d.Id}: edges {i} and {j} cross");
                    }
                Assert.Equal(d.Id, m.HitTest(d.Label.X, d.Label.Y)?.Id);
            }
            Assert.True(total <= m.Width * m.Height + 1, $"{who}: districts overlap (total area {total} > map area)");
            for (double x = 3.37; x < m.Width; x += 11)
                for (double y = 3.61; y < m.Height; y += 11)
                    Assert.True(m.Districts.Count(d => d.Contains(x, y)) <= 1, $"{who}: point ({x},{y}) is in two districts");
        }
    }

    [Fact]
    public void EveryMap_FitsTheLargestGame()
    {
        // Up to 5 enemies plus the player need one district each (the settings range, MOCK).
        var c = MapCatalogue.FromDirectory(Dir.Value);
        foreach (var info in c.Maps)
            Assert.True(c.Load(info.Id).Districts.Count >= NewGameSettings.MaxEnemyGuilds + 1, info.Id);
    }
}
