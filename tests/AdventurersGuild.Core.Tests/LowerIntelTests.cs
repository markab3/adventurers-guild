using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

public class LowerIntelTests
{
    static (WorldState w, string district) Setup()
    {
        var w = WorldFixtures.NewWorld(3);
        string d = w.Districts.First(x => w.OwnerOf(x.Id) == null).Id;
        return (w, d);
    }

    [Fact]
    public void LowersByTheAmount_AndReturnsTheNewLevel()
    {
        var (w, d) = Setup();
        w.SetIntel(d, 4);
        Assert.Equal(3, w.LowerIntel(d, 1));
        Assert.Equal(1, w.LowerIntel(d, 2));
        Assert.Equal(1, w.IntelOf(d));
    }

    [Fact]
    public void NeverGoesBelowZero()
    {
        var (w, d) = Setup();
        w.SetIntel(d, 2);
        Assert.Equal(0, w.LowerIntel(d, 5));
        Assert.Equal(0, w.LowerIntel(d, 1));
        Assert.Equal(0, w.IntelOf(d));
    }

    [Fact]
    public void ZeroAmount_ChangesNothing_NegativeIsRefused_UnknownDistrictIsRefused()
    {
        var (w, d) = Setup();
        w.SetIntel(d, 3);
        Assert.Equal(3, w.LowerIntel(d, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => w.LowerIntel(d, -1));
        Assert.Throws<ArgumentException>(() => w.LowerIntel("nowhere", 1));
        Assert.Equal(3, w.IntelOf(d));
    }

    [Fact]
    public void OtherDistricts_AreNotAffected()
    {
        var (w, d) = Setup();
        string other = w.Districts.First(x => x.Id != d).Id;
        w.SetIntel(d, 3);
        w.SetIntel(other, 3);
        w.LowerIntel(d, 2);
        Assert.Equal(3, w.IntelOf(other));
    }

    [Fact]
    public void LoweringBelowTheRevealingLevel_HidesAForeignDistrictAgain()
    {
        var (w, d) = Setup();
        var today = GameDate.Start;
        w.RaiseIntel(d, 1, today);
        Assert.IsType<DistrictVisibility.Known>(WorldState.VisibleDistrictInfo(w, w.Map.Find(d)!));
        w.LowerIntel(d, 1);
        Assert.IsType<DistrictVisibility.Unknown>(WorldState.VisibleDistrictInfo(w, w.Map.Find(d)!));
    }

    [Fact]
    public void OwnTerritory_StaysKnown_WhateverTheIntel()
    {
        var w = WorldFixtures.NewWorld(3);
        string own = w.Player.Territories[0];
        w.LowerIntel(own, 3);
        Assert.IsType<DistrictVisibility.Known>(WorldState.VisibleDistrictInfo(w, w.Map.Find(own)!));
    }
}
