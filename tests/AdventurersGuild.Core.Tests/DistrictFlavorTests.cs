using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// The owner's flavor texts of 2026-12-31 for Docks, Artisans District and Smiths (verbatim in docs/features/districts.md),
/// asserted character for character, independently of districts.md. Also that the built-in city file still validates.
/// </summary>
public class DistrictFlavorTests
{
    [Theory]
    [InlineData("docks", "The docks are a hub of shipping activity where ships from all over stop to offload goods and passengers. Amongst so much activity, it is often easy to overlook a few missing items - or people.")]
    [InlineData("artisans_district", "Nestled close to both the docks and the market, artisans congregated where raw materials and customers were plentiful. Today it hosts a great number of skilled workers making all sorts of goods.")]
    [InlineData("smiths", "Every city needs blacksmiths, and here they have been gathered near to the military and administrative institutions. There the output of weapons and armor can be secured and preserved for security purposes.")]
    public void TheThreeOwnerFlavorTexts_AreExact(string id, string text)
    {
        var d = CityMapDataTests.Map.Value.Find(id) ?? throw new Xunit.Sdk.XunitException("no district " + id);
        Assert.Equal(text, d.Flavor);
    }

    [Fact]
    public void DocksText_KeepsTheSpacedHyphenAsTheOwnerWroteIt()
    {
        Assert.Contains("missing items - or people.", CityMapDataTests.Map.Value.Find("docks")!.Flavor);
    }

    [Fact]
    public void TheBuiltInCityFile_StillValidates_WithFourFlavorWarningsLeft()
    {
        var r = CityFile.Validate(File.ReadAllText(CityMapDataTests.FindUp(CityMapDataTests.MapFile)));
        Assert.True(r.IsValid, string.Join("\n", r.Errors));
        Assert.Equal(new[] { "main_gate", "north_gate", "potters_rise", "south_gate" },
            CityMapDataTests.Map.Value.Districts.Where(d => d.Flavor == "").Select(d => d.Id).OrderBy(i => i, StringComparer.Ordinal));
        Assert.Equal(4, r.Warnings.Count);
    }
}
