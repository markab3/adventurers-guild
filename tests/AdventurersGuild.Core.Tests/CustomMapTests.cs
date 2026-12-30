using System.Text.Json.Nodes;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>Custom city files in the map catalogue (what the New Game map list shows) and New Game on a custom city.</summary>
public class CustomMapTests
{
    static string GridJson(string id = "grid", string name = "Grid") { var c = CityFileTests.Valid(); c["id"] = id; c["name"] = name; return c.ToJsonString(); }

    static string BrokenJson()
    {
        var c = CityFileTests.Valid();
        c["districts"]![2]!.AsObject()["type"] = "Dragonlair";
        c["districts"]![3]!.AsObject()["shortName"] = "waytoolongshortname";
        return c.ToJsonString();
    }

    [Fact]
    public void AValidCustomFile_IsListedAfterTheBuiltInMaps_AsCustom_AndCanBeLoaded()
    {
        var all = WorldFixtures.Maps().WithCustomMaps(new[] { ("zz.json", GridJson("zz_city", "Zed City")), ("aa.json", GridJson("aa_city", "Aye City")) });
        Assert.Equal(new[] { "other", "small", "test", "aa_city", "zz_city" }, all.Maps.Select(m => m.Id));   // built-in first, then custom by file name
        var aye = all.Maps.Single(m => m.Id == "aa_city");
        Assert.True(aye.Custom);
        Assert.True(aye.Selectable);
        Assert.Equal("Aye City", aye.Name);
        Assert.Equal("aa.json", aye.FileName);
        Assert.False(all.Maps[0].Custom);
        Assert.True(all.Contains("aa_city"));
        Assert.Equal(8, all.Load("zz_city").Districts.Count);
        Assert.Equal("other", all.DefaultMapId);
    }

    [Fact]
    public void ABadFile_IsListedGreyedWithItsFirstProblem_AndCannotBeChosen()
    {
        var all = WorldFixtures.Maps().WithCustomMaps(new[] { ("broken.json", BrokenJson()) });
        var bad = all.Maps.Last();
        Assert.True(bad.Custom);
        Assert.False(bad.Selectable);
        Assert.Equal("broken", bad.Name);
        Assert.StartsWith("$.districts[2].type (district 'slums'): Unknown district type 'Dragonlair'", bad.Problem);
        Assert.False(all.Contains(bad.Id));
        Assert.Throws<ArgumentException>(() => all.Load(bad.Id));
        Assert.Equal(3, all.Maps.Count(m => m.Selectable));   // the three built-in ones
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{\"formatVersion\":1}")]
    [InlineData("\u0000\u0001garbage")]
    public void GarbageNeverThrows_ItIsListedAsABadFile(string text)
    {
        var all = WorldFixtures.Maps().WithCustomMaps(new[] { ("junk.json", text) });
        var bad = all.Maps.Last();
        Assert.False(bad.Selectable);
        Assert.False(string.IsNullOrWhiteSpace(bad.Problem));
    }

    [Fact]
    public void AnIdAlreadyUsed_ByABuiltInMap_OrAnEarlierFile_IsRefused()
    {
        var all = WorldFixtures.Maps().WithCustomMaps(new[] { ("a.json", GridJson("test")), ("b.json", GridJson("mine")), ("c.json", GridJson("mine")) });
        Assert.Contains("built-in map 'test'", all.Maps.Single(m => m.FileName == "a.json").Problem);
        Assert.True(all.Maps.Single(m => m.FileName == "b.json").Selectable);
        Assert.Contains("'b.json'", all.Maps.Single(m => m.FileName == "c.json").Problem);
        Assert.Equal(12, all.Load("test").Districts.Count);   // the built-in map is unchanged
    }

    [Fact]
    public void TheBuiltInCatalogue_IsNotChanged_ByAddingCustomMaps()
    {
        var builtIn = WorldFixtures.Maps();
        var all = builtIn.WithCustomMaps(new[] { ("a.json", GridJson("mine")) });
        Assert.Equal(3, builtIn.Maps.Count);
        Assert.False(builtIn.Contains("mine"));
        Assert.True(all.Contains("mine"));
    }

    [Fact]
    public void TheTemplateFile_IsNotListed_ByFromDirectory()
    {
        var dir = Path.GetDirectoryName(CityMapDataTests.FindUp(CityMapDataTests.MapFile))!;
        Assert.True(File.Exists(Path.Combine(dir, "_template.json")));
        var c = MapCatalogue.FromDirectory(dir);
        Assert.DoesNotContain(c.Maps, m => m.Id.StartsWith('_'));
        Assert.Contains(c.Maps, m => m.Id == "tor_caelis");
        Assert.False(MapCatalogue.IsMapFile("_template.json"));
        Assert.True(MapCatalogue.IsMapFile("my_city.json"));
        Assert.False(MapCatalogue.IsMapFile("notes.txt"));
    }

    [Fact]
    public void TheBuiltInMapFile_IsNamedAfterItsId()
    {
        var dir = Path.GetDirectoryName(CityMapDataTests.FindUp(CityMapDataTests.MapFile))!;
        foreach (var f in Directory.GetFiles(dir, "*.json").Where(p => MapCatalogue.IsMapFile(Path.GetFileName(p))))
            Assert.Equal(Path.GetFileNameWithoutExtension(f), CityMap.FromJson(File.ReadAllText(f)).Id);
    }

    [Fact]
    public void NewGameOnACustomCity_StartsWithSeveralSeeds_AndEveryGuildStartsInThatCity()
    {
        var content = WorldFixtures.Content() with { Maps = WorldFixtures.Maps().WithCustomMaps(new[] { ("grid.json", GridJson("grid")) }) };
        var ids = content.Maps.Load("grid").Districts.Select(d => d.Id).ToHashSet();
        foreach (int seed in new[] { 1, 2, 3, 7, 42, 99, 12345, int.MaxValue })
            foreach (int enemies in new[] { 1, 3, 5 })
            {
                var settings = new NewGameSettings(enemies, "grid", 1240, 4, seed);
                Assert.Empty(settings.Problems(content));
                var game = WorldFixtures.Generate(settings, content);
                Assert.Equal("grid", game.World.Map.Id);
                Assert.Equal(enemies + 1, game.World.Guilds.Count);
                var starts = new List<string>();
                foreach (var g in game.World.Guilds)
                {
                    Assert.Single(g.Territories);
                    Assert.Contains(g.Territories[0], ids);
                    Assert.All(g.Holdings, h => Assert.Contains(h.DistrictId, ids));
                    starts.Add(g.Territories[0]);
                }
                Assert.Equal(starts.Count, starts.Distinct().Count());
            }
    }

    [Fact]
    public void NewGameOnTheTemplate_Works()
    {
        string template = File.ReadAllText(CityMapDataTests.FindUp("game/data/maps/_template.json"));
        var content = WorldFixtures.Content() with { Maps = WorldFixtures.Maps().WithCustomMaps(new[] { ("_template.json", template) }) };
        Assert.True(content.Maps.Contains("template_town"));
        for (int seed = 1; seed <= 10; seed++)
            Assert.Equal(4, WorldFixtures.Generate(new NewGameSettings(3, "template_town", 1240, 4, seed), content).World.Guilds.Count);
    }

    [Fact]
    public void AnEightDistrictCity_AllowsFiveEnemies_AndABadFileAllowsNone()
    {
        var content = WorldFixtures.Content() with { Maps = WorldFixtures.Maps().WithCustomMaps(new[] { ("grid.json", GridJson("grid")) }) };
        Assert.Equal(5, NewGameSettings.MaxEnemiesFor(content, "grid"));
        Assert.True(NewGameSettings.MaxEnemiesFor(content, "!bad.json") < NewGameSettings.MinEnemyGuilds);
        Assert.Contains(new NewGameSettings(1, "!bad.json", 1240, 4, 1).Problems(content), p => p.StartsWith("Unknown map"));
    }
}
