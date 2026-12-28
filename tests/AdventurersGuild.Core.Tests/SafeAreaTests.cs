using Xunit;

namespace AdventurersGuild.Core.Tests;

public class SafeAreaTests
{
    [Fact]
    public void Full_screen_safe_area_gives_no_insets() =>
        Assert.Equal(SafeAreaInsets.None, SafeAreaInsets.Compute(1080, 2400, 0, 0, 1080, 2400, 390, 867));

    [Fact]
    public void Notch_and_gesture_bar_are_scaled_to_viewport_units()
    {
        // Screen 1080x2160 shown on a 360x720 canvas (scale 1/3): 90 px top, 60 px bottom.
        var i = SafeAreaInsets.Compute(1080, 2160, 0, 90, 1080, 2010, 360, 720);
        Assert.Equal(0, i.Left);
        Assert.Equal(30, i.Top);
        Assert.Equal(0, i.Right);
        Assert.Equal(20, i.Bottom);
    }

    [Fact]
    public void Side_cutout_in_landscape_gives_left_inset()
    {
        var i = SafeAreaInsets.Compute(2000, 1000, 100, 0, 1900, 1000, 1000, 500);
        Assert.Equal(50, i.Left);
        Assert.Equal(0, i.Right);
    }

    [Fact]
    public void Degenerate_input_gives_no_insets() =>
        Assert.Equal(SafeAreaInsets.None, SafeAreaInsets.Compute(0, 0, 0, 0, 0, 0, 390, 844));
}
