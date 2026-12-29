using Xunit;

namespace AdventurersGuild.Core.Tests;

public class TimeStateTests
{
    [Fact]
    public void Starts_paused() => Assert.Equal(TimeSpeed.Paused, new TimeState().Speed);

    [Theory]
    [InlineData(TimeSpeed.Play)]
    [InlineData(TimeSpeed.Double)]
    [InlineData(TimeSpeed.Paused)]
    public void Set_selects_the_speed(TimeSpeed speed)
    {
        var s = new TimeState();
        s.Set(TimeSpeed.Double);
        s.Set(speed);
        Assert.Equal(speed, s.Speed);
    }

    [Fact]
    public void Only_one_speed_is_selected_at_a_time()
    {
        var s = new TimeState();
        s.Set(TimeSpeed.Play);
        s.Set(TimeSpeed.Double);
        Assert.Equal(TimeSpeed.Double, s.Speed);
        s.Set(TimeSpeed.Paused);
        Assert.Equal(TimeSpeed.Paused, s.Speed);
    }

    [Fact]
    public void Set_reports_whether_it_changed_and_raises_the_event_only_then()
    {
        var s = new TimeState();
        var seen = new List<TimeSpeed>();
        s.SpeedChanged += seen.Add;
        Assert.False(s.Set(TimeSpeed.Paused));
        Assert.True(s.Set(TimeSpeed.Play));
        Assert.False(s.Set(TimeSpeed.Play));
        Assert.True(s.Set(TimeSpeed.Double));
        Assert.Equal(new[] { TimeSpeed.Play, TimeSpeed.Double }, seen);
    }

    [Fact]
    public void Undefined_speed_is_rejected_and_keeps_the_old_one()
    {
        var s = new TimeState();
        Assert.Throws<ArgumentOutOfRangeException>(() => s.Set((TimeSpeed)99));
        Assert.Equal(TimeSpeed.Paused, s.Speed);
    }
}
