using System.Text.Json.Nodes;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>City file checks (docs/city-files.md): the built-in map and the template are valid, every kind of broken file is reported with its district id and JSON path, and all problems come back together.</summary>
public class CityFileTests
{
    static readonly string[] Types = { "Residential", "Craft", "Market", "Noble", "Docks", "Slums", "Temple", "Park" };
    static readonly string[] Ids = { "alpha", "bravo", "slums", "docks", "echo", "foxtrot", "golf", "hotel" };

    /// <summary>A valid 8 district city: a 4 x 2 grid of 100 x 100 cells on a 400 x 200 map with no sea. District ids include "slums" and "docks".</summary>
    internal static JsonObject Valid()
    {
        var districts = new JsonArray();
        for (int i = 0; i < 8; i++)
        {
            int cx = (i % 4) * 100, cy = (i / 4) * 100;
            districts.Add(new JsonObject
            {
                ["id"] = Ids[i],
                ["name"] = "District " + Ids[i],
                ["shortName"] = Ids[i],
                ["type"] = Types[i],
                ["label"] = Pt(cx + 50, cy + 50),
                ["flavor"] = "Some text.",
                ["polygon"] = new JsonArray(Pt(cx, cy), Pt(cx + 100, cy), Pt(cx + 100, cy + 100), Pt(cx, cy + 100)),
            });
        }
        return new JsonObject
        {
            ["formatVersion"] = 1, ["id"] = "grid", ["name"] = "Grid", ["width"] = 400, ["height"] = 200, ["districts"] = districts,
        };
    }

    internal static JsonArray Pt(double x, double y) => new(x, y);

    static JsonObject D(JsonObject city, int i) => city["districts"]![i]!.AsObject();

    static CityFileReport Check(JsonObject city) => CityFile.Validate(city.ToJsonString());

    static CityProblem Only(CityFileReport r, string code, string path)
    {
        var hits = r.Errors.Where(e => e.Code == code && e.Path == path).ToList();
        Assert.True(hits.Count == 1, $"expected one {code} at {path}; errors were:\n{string.Join("\n", r.Errors)}");
        return hits[0];
    }

    // ---- the files that must be valid

    [Fact]
    public void TheBuiltInMap_HasNoErrors_AndOnlyFlavorWarnings()
    {
        var r = CityFile.Validate(File.ReadAllText(CityMapDataTests.FindUp(CityMapDataTests.MapFile)));
        Assert.True(r.IsValid, string.Join("\n", r.Errors));
        Assert.NotNull(r.Map);
        Assert.Equal(35, r.Map!.Districts.Count);
        Assert.Equal("tor_caelis", r.Map.Id);
        // The seven districts without owner text are the only warnings: no gaps, no unknown fields, Slums and Docks exist.
        Assert.All(r.Warnings, w => Assert.Equal(CityFile.NoFlavorText, w.Code));
        Assert.Equal(7, r.Warnings.Count);
    }

    [Fact]
    public void TheTemplate_IsValid_Has8Districts_AndNoWarnings()
    {
        var r = CityFile.Validate(File.ReadAllText(CityMapDataTests.FindUp("game/data/maps/_template.json")));
        Assert.True(r.IsValid, string.Join("\n", r.Errors));
        Assert.Empty(r.Warnings);
        Assert.Equal(CityFile.MinDistricts, r.Map!.Districts.Count);
    }

    [Fact]
    public void ABasicValidCity_IsValid()
    {
        var r = Check(Valid());
        Assert.True(r.IsValid, string.Join("\n", r.Errors));
        Assert.Empty(r.Warnings);
    }

    // ---- errors, one broken file each

    [Fact]
    public void FormatVersion_Missing_WrongType_AndUnsupported()
    {
        var c = Valid(); c.Remove("formatVersion");
        Only(Check(c), CityFile.MissingField, "$.formatVersion");
        c = Valid(); c["formatVersion"] = "1";
        Only(Check(c), CityFile.WrongType, "$.formatVersion");
        c = Valid(); c["formatVersion"] = 2;
        Only(Check(c), CityFile.UnsupportedFormatVersion, "$.formatVersion");
    }

    [Fact]
    public void NotJson_AndNotAnObject_AndEmpty()
    {
        Assert.Equal(CityFile.InvalidJson, CityFile.Validate("{ nope").Errors.Single().Code);
        Assert.Equal(CityFile.InvalidJson, CityFile.Validate("").Errors.Single().Code);
        Assert.Equal(CityFile.WrongType, CityFile.Validate("[1,2]").Errors.Single().Code);
        Assert.Equal(CityFile.FileTooLarge, CityFile.Validate(new string(' ', CityFile.MaxFileChars + 1)).Errors.Single().Code);
    }

    [Fact]
    public void DuplicateDistrictId_NamesTheSecondAndTheFirst()
    {
        var c = Valid(); D(c, 4)["id"] = "alpha";
        var p = Only(Check(c), CityFile.DuplicateId, "$.districts[4].id");
        Assert.Equal("alpha", p.DistrictId);
        Assert.Contains("$.districts[0]", p.Message);
    }

    [Theory]
    [InlineData("id")] [InlineData("name")] [InlineData("shortName")] [InlineData("type")] [InlineData("label")] [InlineData("polygon")]
    public void MissingDistrictField_IsReportedWithPath(string field)
    {
        var c = Valid(); D(c, 2).Remove(field);
        var p = Only(Check(c), CityFile.MissingField, $"$.districts[2].{field}");
        Assert.Equal(field == "id" ? null : "slums", p.DistrictId);
    }

    [Theory]
    [InlineData("width")] [InlineData("height")] [InlineData("districts")] [InlineData("id")] [InlineData("name")]
    public void MissingTopLevelField_IsReported(string field)
    {
        var c = Valid(); c.Remove(field);
        Assert.Contains(Check(c).Errors, e => e.Code == CityFile.MissingField && e.Path == "$." + field);
    }

    [Fact]
    public void UnknownType_ListsTheAllowedTypes_AndIsCaseSensitive()
    {
        var c = Valid(); D(c, 1)["type"] = "Dragonlair";
        var p = Only(Check(c), CityFile.UnknownType, "$.districts[1].type");
        Assert.Equal("bravo", p.DistrictId);
        Assert.Contains("Residential", p.Message);
        c = Valid(); D(c, 1)["type"] = "market";
        Only(Check(c), CityFile.UnknownType, "$.districts[1].type");
    }

    [Fact]
    public void PolygonWithFewerThan3Points()
    {
        var c = Valid(); D(c, 3)["polygon"] = new JsonArray(Pt(0, 0), Pt(10, 10));
        var p = Only(Check(c), CityFile.PolygonTooFewPoints, "$.districts[3].polygon");
        Assert.Equal("docks", p.DistrictId);
    }

    [Fact]
    public void PolygonThatCrossesItself()
    {
        var c = Valid();
        // A bow tie inside its own cell: points 0-1 and 2-3 cross.
        D(c, 0)["polygon"] = new JsonArray(Pt(0, 0), Pt(100, 100), Pt(100, 0), Pt(0, 100));
        D(c, 0)["label"] = Pt(50, 25);
        var r = Check(c);
        Assert.Contains(r.Errors, e => e.Code == CityFile.PolygonSelfIntersects && e.Path == "$.districts[0].polygon" && e.DistrictId == "alpha");
    }

    [Fact]
    public void PolygonThatTouchesItselfAtACorner_IsRefused_AndRepeatedPoint()
    {
        var c = Valid();
        D(c, 0)["polygon"] = new JsonArray(Pt(0, 0), Pt(100, 0), Pt(50, 50), Pt(100, 100), Pt(0, 100), Pt(50, 50));
        D(c, 0)["label"] = Pt(10, 50);
        Assert.Contains(Check(c).Errors, e => e.Code == CityFile.PolygonSelfIntersects && e.DistrictId == "alpha");
        c = Valid();
        D(c, 0)["polygon"] = new JsonArray(Pt(0, 0), Pt(0, 0), Pt(100, 0), Pt(100, 100), Pt(0, 100));
        Assert.Contains(Check(c).Errors, e => e.Code == CityFile.DuplicatePoint && e.Path == "$.districts[0].polygon[0]");
    }

    [Fact]
    public void OverlappingDistricts_Partial_Identical_AndContained()
    {
        var c = Valid();   // bravo (x 100..200) grows 30 into charlie? make alpha reach into bravo
        D(c, 0)["polygon"] = new JsonArray(Pt(0, 0), Pt(130, 0), Pt(130, 100), Pt(0, 100));
        var p = Check(c).Errors.Single(e => e.Code == CityFile.DistrictsOverlap);
        Assert.Equal("alpha", p.DistrictId);
        Assert.Equal("$.districts[0].polygon", p.Path);
        Assert.Contains("'bravo'", p.Message);

        c = Valid();   // identical polygons: no edge crosses, found by sampling
        D(c, 1)["polygon"] = D(c, 0)["polygon"]!.DeepClone();
        D(c, 1)["label"] = Pt(50, 50);
        Assert.Contains(Check(c).Errors, e => e.Code == CityFile.DistrictsOverlap);

        c = Valid();   // a small district entirely inside another
        D(c, 4)["polygon"] = new JsonArray(Pt(120, 20), Pt(180, 20), Pt(180, 80), Pt(120, 80));
        D(c, 4)["label"] = Pt(150, 50);
        Assert.Contains(Check(c).Errors, e => e.Code == CityFile.DistrictsOverlap);
    }

    [Fact]
    public void PointsOutsideTheMap_PolygonLabelGateAndSea()
    {
        var c = Valid();
        D(c, 3)["polygon"] = new JsonArray(Pt(300, 0), Pt(450, 0), Pt(450, 100), Pt(300, 100));
        var r = Check(c);
        var p = r.Errors.First(e => e.Code == CityFile.OutOfBounds);
        Assert.Equal("$.districts[3].polygon[1]", p.Path);
        Assert.Equal("docks", p.DistrictId);
        Assert.Equal(2, r.Errors.Count(e => e.Code == CityFile.OutOfBounds));

        c = Valid(); D(c, 3)["label"] = Pt(-5, 50);
        Assert.Contains(Check(c).Errors, e => e.Code == CityFile.OutOfBounds && e.Path == "$.districts[3].label");

        c = Valid(); c["sea"] = new JsonArray(new JsonArray(Pt(0, 0), Pt(10, 0), Pt(10, 999)));
        Assert.Contains(Check(c).Errors, e => e.Code == CityFile.OutOfBounds && e.Path == "$.sea[0][2]");
    }

    [Fact]
    public void LabelOutsideItsDistrict()
    {
        var c = Valid(); D(c, 5)["label"] = Pt(50, 50);   // foxtrot is at x 100..200, y 100..200
        var p = Only(Check(c), CityFile.LabelOutsideDistrict, "$.districts[5].label");
        Assert.Equal("foxtrot", p.DistrictId);
    }

    [Fact]
    public void ShortNameLongerThan12()
    {
        var c = Valid(); D(c, 6)["shortName"] = "1234567890123";
        var p = Only(Check(c), CityFile.ShortNameTooLong, "$.districts[6].shortName");
        Assert.Equal("golf", p.DistrictId);
        c = Valid(); D(c, 6)["shortName"] = "123456789012";   // exactly 12 is fine
        Assert.True(Check(c).IsValid);
    }

    [Fact]
    public void FewerThan8Districts_AndExactly8IsEnough()
    {
        var c = Valid(); c["districts"]!.AsArray().RemoveAt(7);
        var p = Only(Check(c), CityFile.TooFewDistricts, "$.districts");
        Assert.Contains("8", p.Message);
        Assert.True(Check(Valid()).IsValid);
    }

    [Fact]
    public void TinyArea()
    {
        var c = Valid();
        D(c, 0)["polygon"] = new JsonArray(Pt(0, 0), Pt(5, 0), Pt(5, 5), Pt(0, 5));
        D(c, 0)["label"] = Pt(2, 2);
        var p = Only(Check(c), CityFile.TinyArea, "$.districts[0].polygon");
        Assert.Equal("alpha", p.DistrictId);
    }

    [Fact]
    public void WrongTypedFields_AndBadValues()
    {
        var c = Valid(); D(c, 0)["name"] = 5; D(c, 1)["flavor"] = 7; D(c, 2)["elevation"] = 150; D(c, 3)["label"] = "x";
        var r = Check(c);
        Only(r, CityFile.WrongType, "$.districts[0].name");
        Only(r, CityFile.WrongType, "$.districts[1].flavor");
        Only(r, CityFile.BadValue, "$.districts[2].elevation");
        Only(r, CityFile.WrongType, "$.districts[3].label");
        c = Valid(); D(c, 0)["id"] = "Not Valid";
        Only(Check(c), CityFile.InvalidId, "$.districts[0].id");
    }

    [Fact]
    public void GateAndMarkerNamingAnUnknownDistrict()
    {
        var c = Valid();
        c["gates"] = new JsonArray(new JsonObject { ["id"] = "g1", ["name"] = "G", ["districtId"] = "nowhere", ["point"] = Pt(1, 1) });
        c["markers"] = new JsonArray(new JsonObject { ["kind"] = "bridge", ["name"] = "B", ["districtId"] = "alpha", ["point"] = Pt(1, 1) });
        var r = Check(c);
        Assert.Equal(CityFile.UnknownDistrict, Only(r, CityFile.UnknownDistrict, "$.gates[0].districtId").Code);
        Assert.Single(r.Errors);
    }

    // ---- all problems at once

    [Fact]
    public void AllProblemsAreReported_NotJustTheFirst()
    {
        var c = Valid();
        c["formatVersion"] = 9;
        D(c, 0)["type"] = "Nope";
        D(c, 1)["shortName"] = "waytoolongshortname";
        D(c, 2).Remove("polygon");
        D(c, 3)["label"] = Pt(399, 199);
        var r = Check(c);
        Assert.Equal(5, r.Errors.Count);
        Assert.Equal(new[] { "$.formatVersion", "$.districts[0].type", "$.districts[1].shortName", "$.districts[2].polygon", "$.districts[3].label" },
            r.Errors.Select(e => e.Path));
        Assert.Equal(new string?[] { null, "alpha", "bravo", "slums", "docks" }, r.Errors.Select(e => e.DistrictId));
        Assert.Null(r.Map);
        Assert.Equal(r.Errors[0].Describe(), r.FirstProblem);
    }

    // ---- warnings

    [Fact]
    public void Warnings_NoFlavor_NoSlumsOrDocks_AndGaps_DoNotBlock()
    {
        var c = Valid(); D(c, 0)["flavor"] = ""; D(c, 1).Remove("flavor");
        var r = Check(c);
        Assert.True(r.IsValid);
        Assert.NotNull(r.Map);
        Assert.Equal(new[] { "$.districts[0].flavor", "$.districts[1].flavor" }, r.Warnings.Where(w => w.Code == CityFile.NoFlavorText).Select(w => w.Path));

        c = Valid(); D(c, 2)["id"] = "s2"; D(c, 3)["id"] = "d2";
        r = Check(c);
        Assert.True(r.IsValid);
        Assert.Contains(r.Warnings, w => w.Code == CityFile.NoRewardDistrict);

        c = Valid();   // shrink two cells so a strip of the map is in no district and there is no sea
        D(c, 0)["polygon"] = new JsonArray(Pt(0, 0), Pt(100, 0), Pt(100, 50), Pt(0, 50));
        D(c, 0)["label"] = Pt(50, 25);
        D(c, 1)["polygon"] = new JsonArray(Pt(100, 0), Pt(200, 0), Pt(200, 50), Pt(100, 50));
        D(c, 1)["label"] = Pt(150, 25);
        r = Check(c);
        Assert.True(r.IsValid, string.Join("\n", r.Errors));
        Assert.Contains(r.Warnings, w => w.Code == CityFile.GapsBetweenDistricts);
    }

    [Fact]
    public void OpenGroundOutsideTheWall_IsNotAGap_WhenTheCityHasAWall()
    {
        var c = Valid();   // the same strip with no district and no sea, but now a wall: the strip reaches the map edge, so it is land outside the wall
        D(c, 0)["polygon"] = new JsonArray(Pt(0, 0), Pt(100, 0), Pt(100, 50), Pt(0, 50));
        D(c, 0)["label"] = Pt(50, 25);
        D(c, 1)["polygon"] = new JsonArray(Pt(100, 0), Pt(200, 0), Pt(200, 50), Pt(100, 50));
        D(c, 1)["label"] = Pt(150, 25);
        c["walls"] = new JsonArray(new JsonObject { ["id"] = "wall", ["points"] = new JsonArray(Pt(0, 50), Pt(200, 50)) });
        var r = Check(c);
        Assert.True(r.IsValid, string.Join("\n", r.Errors));
        Assert.DoesNotContain(r.Warnings, w => w.Code == CityFile.GapsBetweenDistricts);
    }

    [Fact]
    public void SeaCoversWhatDistrictsLeave_SoNoGapWarning()
    {
        var c = Valid();
        D(c, 0)["polygon"] = new JsonArray(Pt(0, 0), Pt(100, 0), Pt(100, 50), Pt(0, 50));
        D(c, 0)["label"] = Pt(50, 25);
        c["sea"] = new JsonArray(new JsonArray(Pt(0, 50), Pt(100, 50), Pt(100, 100), Pt(0, 100)));
        var r = Check(c);
        Assert.True(r.IsValid, string.Join("\n", r.Errors));
        Assert.DoesNotContain(r.Warnings, w => w.Code == CityFile.GapsBetweenDistricts);
    }

    [Fact]
    public void UnknownFields_AreWarnings()
    {
        var c = Valid(); c["colour"] = "red"; D(c, 0)["falvor"] = "typo";
        var r = Check(c);
        Assert.True(r.IsValid);
        Assert.Contains(r.Warnings, w => w.Code == CityFile.UnknownField && w.Path == "$.colour");
        Assert.Contains(r.Warnings, w => w.Code == CityFile.UnknownField && w.Path == "$.districts[0].falvor" && w.DistrictId == "alpha");
    }

    // ---- export and round trip

    internal static void AssertSameCity(CityMap a, CityMap b)
    {
        Assert.Equal(a.Id, b.Id); Assert.Equal(a.Name, b.Name); Assert.Equal(a.Author, b.Author); Assert.Equal(a.Notes, b.Notes); Assert.Equal(a.Mock, b.Mock);
        Assert.Equal(a.Width, b.Width); Assert.Equal(a.Height, b.Height);
        Assert.Equal(a.Districts.Count, b.Districts.Count);
        for (int i = 0; i < a.Districts.Count; i++)
        {
            var x = a.Districts[i]; var y = b.Districts[i];
            Assert.Equal((x.Id, x.Name, x.ShortName, x.DistrictType, x.Label, x.Flavor, x.Elevation), (y.Id, y.Name, y.ShortName, y.DistrictType, y.Label, y.Flavor, y.Elevation));
            Assert.Equal(x.Polygon, y.Polygon);
        }
        var da = a.Decoration; var db = b.Decoration;
        Assert.Equal(da.Sea.Count, db.Sea.Count);
        for (int i = 0; i < da.Sea.Count; i++) Assert.Equal(da.Sea[i], db.Sea[i]);
        Assert.Equal(da.River, db.River); Assert.Equal(da.RiverWidth, db.RiverWidth);
        Assert.Equal(da.Walls.Select(w => w.Id), db.Walls.Select(w => w.Id));
        for (int i = 0; i < da.Walls.Count; i++) Assert.Equal(da.Walls[i].Points, db.Walls[i].Points);
        Assert.Equal(da.Gates, db.Gates);
        Assert.Equal(da.Markers, db.Markers);
        Assert.Equal(da.Cliffs.Count, db.Cliffs.Count);
        for (int i = 0; i < da.Cliffs.Count; i++) Assert.Equal(da.Cliffs[i], db.Cliffs[i]);
    }

    [Fact]
    public void RoundTrip_TheBuiltInMap_LoadExportLoad_IsEqual_AndTheTextIsStable()
    {
        var first = CityMapDataTests.Map.Value;
        string text = CityFile.ToJson(first);
        var report = CityFile.Validate(text);
        Assert.True(report.IsValid, string.Join("\n", report.Errors));
        AssertSameCity(first, report.Map!);
        Assert.Equal(text, CityFile.ToJson(report.Map!));   // export of an export is byte for byte the same
        Assert.EndsWith("}\n", text);
        Assert.DoesNotContain("\r", text);
    }

    [Fact]
    public void RoundTrip_AFileWithAuthorNotesElevationAndDecoration()
    {
        var c = Valid();
        c["author"] = "Test Author"; c["notes"] = "Line one\nsecond \"quoted\" line, it's fine."; c["mock"] = true;
        D(c, 0)["elevation"] = 42.5;
        D(c, 1)["flavor"] = "Ünïcode — and an apostrophe: it's";
        c["sea"] = new JsonArray(new JsonArray(Pt(0, 0), Pt(1, 0), Pt(0, 1)));
        c["river"] = new JsonObject { ["width"] = 8, ["points"] = new JsonArray(Pt(10, 0), Pt(10, 100)) };
        c["walls"] = new JsonArray(new JsonObject { ["id"] = "w", ["points"] = new JsonArray(Pt(1, 1), Pt(399, 1)) });
        c["gates"] = new JsonArray(new JsonObject { ["id"] = "g", ["name"] = "Gate", ["districtId"] = "alpha", ["point"] = Pt(50, 1) });
        c["markers"] = new JsonArray(new JsonObject { ["kind"] = "bridge", ["name"] = "Bridge", ["districtId"] = "bravo", ["point"] = Pt(150, 10) });
        c["cliffs"] = new JsonArray(new JsonArray(Pt(0, 0), Pt(10, 10)));
        var a = CityFile.Validate(c.ToJsonString());
        Assert.True(a.IsValid, string.Join("\n", a.Errors));
        string text = CityFile.ToJson(a.Map!);
        var b = CityFile.Validate(text);
        Assert.True(b.IsValid, string.Join("\n", b.Errors));
        AssertSameCity(a.Map!, b.Map!);
        Assert.Contains("it's", text);   // apostrophes are not escaped, so diffs stay readable
        Assert.Equal("Test Author", b.Map!.Author);
        Assert.Equal(42.5, b.Map.Districts[0].Elevation);
    }

    [Fact]
    public void Export_UsesAFixedKeyOrder_AndOnePointPerLine()
    {
        string text = CityFile.ToJson(CityMapDataTests.Map.Value);
        var top = text.Split('\n').Where(l => l.StartsWith("  \"")).Select(l => l.Split('"')[1]).ToList();
        Assert.Equal(new[] { "formatVersion", "id", "name", "notes", "mock", "width", "height", "sea", "river", "walls", "gates", "markers", "cliffs", "districts" }, top);
        var lines = text.Split('\n');
        int start = Array.FindIndex(lines, l => l.Contains("\"polygon\": ["));
        Assert.Matches(@"^\s+\[-?[\d.]+, -?[\d.]+\],?$", lines[start + 1]);
        // District keys in order.
        var keys = lines.Skip(Array.FindIndex(lines, l => l == "  \"districts\": [") + 1).Where(l => l.StartsWith("      \"")).Take(8).Select(l => l.Split('"')[1]).ToList();
        Assert.Equal(new[] { "id", "name", "shortName", "type", "label", "flavor", "polygon" }, keys.Take(7));
    }

    [Fact]
    public void Export_ALegacyMapWithoutAnId_GetsTheFallbackId_AndIsValid()
    {
        var legacy = CityMap.FromJson(WorldFixtures.MapJson(12));
        string text = CityFile.ToJson(legacy, "legacy_map");
        var r = CityFile.Validate(text);
        Assert.Equal("legacy_map", JsonNode.Parse(text)!["id"]!.GetValue<string>());
        // The legacy test map is a strip of 10 x 10 cells with ids d0..d11; short but not tiny, and its types are all legal.
        Assert.True(r.IsValid, string.Join("\n", r.Errors));
    }

    // ---- types

    [Fact]
    public void DistrictTypes_CoverTheBuiltInMap_AndEveryTypeTheMissionCatalogueNames()
    {
        var types = DistrictTypeCatalogue.Default;
        foreach (var d in CityMapDataTests.Map.Value.Districts) Assert.True(types.Contains(d.DistrictType), $"{d.Id}: {d.DistrictType}");
        foreach (var m in MissionCatalogue.Default.Missions)
            foreach (var t in m.DistrictTypes) Assert.True(types.Contains(t), $"mission {m.Id} names type {t}");
        Assert.Equal(types.Types.Count, types.Types.Select(t => t.Id).Distinct().Count());
        Assert.False(types.Contains("market"));
    }

    [Fact]
    public void MissionAvailabilityOfACustomDistrict_FollowsItsType()
    {
        var cat = MissionCatalogue.Default;
        var map = CityFile.Validate(Valid().ToJsonString()).Map!;
        var noble = map.Districts.First(d => d.DistrictType == "Noble");
        var park = map.Districts.First(d => d.DistrictType == "Park");
        var nobleMissions = MissionAvailability.For(cat, noble, 100, 100).Select(o => o.Mission.Id).ToList();
        var parkMissions = MissionAvailability.For(cat, park, 100, 100).Select(o => o.Mission.Id).ToList();
        Assert.Contains("burglary", nobleMissions);
        Assert.Contains("heist", nobleMissions);
        Assert.DoesNotContain("burglary", parkMissions);
        Assert.NotEmpty(parkMissions);   // the unrestricted missions are offered everywhere
    }
}
