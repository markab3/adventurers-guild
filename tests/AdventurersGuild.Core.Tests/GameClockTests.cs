using Xunit;

namespace AdventurersGuild.Core.Tests;

public class GameClockTests
{
    static GameClock At(TimeSpeed speed)
    {
        var c = new GameClock();
        c.Time.Set(speed);
        return c;
    }

    [Fact]
    public void Starts_paused_on_1_January_1312()
    {
        var c = new GameClock();
        Assert.Equal(TimeSpeed.Paused, c.Speed);
        Assert.Equal("1 January 1312", c.Date.ToString());
    }

    [Fact]
    public void One_x_gives_one_day_per_real_second()
    {
        var c = At(TimeSpeed.Play);
        c.Tick(1.0);
        Assert.Equal(1, c.Date.DaysSinceStart);
        c.Tick(0.5);
        Assert.Equal(1, c.Date.DaysSinceStart);
        c.Tick(0.5);
        Assert.Equal(2, c.Date.DaysSinceStart);
    }

    [Fact]
    public void Two_x_gives_two_days_per_real_second()
    {
        var c = At(TimeSpeed.Double);
        c.Tick(1.0);
        Assert.Equal(2, c.Date.DaysSinceStart);
        c.Tick(0.25);
        Assert.Equal(2, c.Date.DaysSinceStart);
        Assert.Equal(0.5, c.DayFraction, 9);
        c.Tick(0.25);
        Assert.Equal(3, c.Date.DaysSinceStart);
    }

    [Fact]
    public void Fractions_accumulate_ten_tenths_make_a_day()
    {
        var c = At(TimeSpeed.Play);
        for (int i = 0; i < 9; i++) c.Tick(0.1);
        Assert.Equal(0, c.Date.DaysSinceStart);
        c.Tick(0.1);
        Assert.Equal(1, c.Date.DaysSinceStart);
        Assert.Equal(0.0, c.DayFraction);
    }

    [Fact]
    public void Many_small_frames_lose_no_time()
    {
        var c = At(TimeSpeed.Play);
        for (int i = 0; i < 600; i++) c.Tick(1.0 / 60.0);   // ten seconds of 60 fps frames
        Assert.InRange(c.Date.DaysSinceStart, 9, 10);
        c.Tick(0.05);
        Assert.Equal(10, c.Date.DaysSinceStart);
    }

    [Fact]
    public void Paused_changes_nothing_and_keeps_the_fraction()
    {
        var c = At(TimeSpeed.Play);
        c.Tick(0.5);
        c.Time.Set(TimeSpeed.Paused);
        c.Tick(1.0);
        Assert.Equal(0, c.Date.DaysSinceStart);
        Assert.Equal(0.5, c.DayFraction, 9);
        c.Time.Set(TimeSpeed.Play);
        c.Tick(0.5);
        Assert.Equal(1, c.Date.DaysSinceStart);
    }

    [Fact]
    public void Delta_spanning_several_days_raises_each_day_in_order()
    {
        var c = At(TimeSpeed.Double);
        var seen = new List<string>();
        c.DayAdvanced += d => seen.Add(d.ToString());
        c.Tick(1.0);     // 2 days
        c.Tick(1.0);     // 2 more
        Assert.Equal(new[] { "2 January 1312", "3 January 1312", "4 January 1312", "5 January 1312" }, seen);
    }

    [Fact]
    public void No_event_when_no_whole_day_is_crossed()
    {
        var c = At(TimeSpeed.Play);
        int n = 0;
        c.DayAdvanced += _ => n++;
        c.Tick(0.4);
        Assert.Equal(0, n);
    }

    [Fact]
    public void One_tick_is_clamped_to_one_real_second()
    {
        var c = At(TimeSpeed.Play);
        c.Tick(100.0);
        Assert.Equal(1, c.Date.DaysSinceStart);
        var d = At(TimeSpeed.Double);
        d.Tick(5.0);
        Assert.Equal(2, d.Date.DaysSinceStart);
    }

    [Fact]
    public void Zero_negative_and_nan_deltas_are_ignored()
    {
        var c = At(TimeSpeed.Play);
        c.Tick(0); c.Tick(-3); c.Tick(double.NaN);
        Assert.Equal(0, c.Date.DaysSinceStart);
        Assert.Equal(0.0, c.DayFraction);
    }

    [Fact]
    public void Clock_crosses_the_year_end()
    {
        var c = new GameClock(start: new GameDate(364));
        c.Time.Set(TimeSpeed.Play);
        Assert.Equal("31 December 1312", c.Date.ToString());
        c.Tick(1.0);
        Assert.Equal("1 January 1313", c.Date.ToString());
    }

    [Fact]
    public void Clock_shares_the_given_TimeState()
    {
        var t = new TimeState();
        var c = new GameClock(t);
        t.Set(TimeSpeed.Play);
        c.Tick(1.0);
        Assert.Equal(1, c.Date.DaysSinceStart);
    }

    [Theory]
    [InlineData(TimeSpeed.Paused, 0)]
    [InlineData(TimeSpeed.Play, 1)]
    [InlineData(TimeSpeed.Double, 2)]
    public void Multipliers(TimeSpeed s, int m) => Assert.Equal(m, GameClock.Multiplier(s));
}
