using Xunit;

namespace AdventurersGuild.Core.Tests;

public class GameDateTests
{
    [Fact]
    public void Start_is_1_January_1312() => Assert.Equal("1 January 1312", GameDate.Start.ToString());

    [Theory]
    [InlineData(19, "20 January 1312")]
    [InlineData(30, "31 January 1312")]
    [InlineData(31, "1 February 1312")]
    [InlineData(58, "28 February 1312")]
    [InlineData(59, "1 March 1312")]
    [InlineData(89, "31 March 1312")]
    [InlineData(90, "1 April 1312")]
    [InlineData(242, "31 August 1312")]
    [InlineData(243, "1 September 1312")]
    [InlineData(334, "1 December 1312")]
    [InlineData(364, "31 December 1312")]
    [InlineData(365, "1 January 1313")]
    [InlineData(365 * 2 + 58, "28 February 1314")]
    [InlineData(365 * 2 + 59, "1 March 1314")]
    public void Formats_like_day_month_name_year(int days, string expected) =>
        Assert.Equal(expected, new GameDate(days).ToString());

    [Fact]
    public void Day_has_no_leading_zero() => Assert.Equal("5 January 1312", new GameDate(4).ToString());

    [Fact]
    public void Components_are_exposed()
    {
        var d = new GameDate(19);
        Assert.Equal(20, d.Day);
        Assert.Equal(1, d.Month);
        Assert.Equal("January", d.MonthName);
        Assert.Equal(1312, d.Year);
    }

    [Fact]
    public void No_leap_years_every_year_has_365_days()
    {
        Assert.Equal("1 January 1316", new GameDate(365 * 4).ToString());
        Assert.Equal("1 March 1312", new GameDate(59).ToString());
        Assert.Equal("1 March 1316", new GameDate(365 * 4 + 59).ToString());
    }

    [Fact]
    public void Every_day_of_ten_years_follows_the_previous_one()
    {
        var prev = GameDate.Start;
        for (int i = 1; i < 3650; i++)
        {
            var d = new GameDate(i);
            bool nextDay = d.Day == prev.Day + 1 && d.Month == prev.Month && d.Year == prev.Year;
            bool nextMonth = d.Day == 1 && d.Month == prev.Month % 12 + 1;
            Assert.True(nextDay || nextMonth, $"{prev} -> {d}");
            prev = d;
        }
    }

    [Fact]
    public void Formatting_ignores_the_current_culture()
    {
        var old = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
            Assert.Equal("20 January 1312", new GameDate(19).ToString());
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = old; }
    }

    [Theory]
    [InlineData(1, "January")]
    [InlineData(2, "February")]
    [InlineData(12, "December")]
    public void NameOfMonth_gives_the_English_name(int month, string expected) =>
        Assert.Equal(expected, GameDate.NameOfMonth(month));

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void NameOfMonth_rejects_out_of_range(int month) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => GameDate.NameOfMonth(month));

    [Fact]
    public void Negative_day_count_is_rejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new GameDate(-1));
}
