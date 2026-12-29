using System.Globalization;

namespace AdventurersGuild.Core;

/// <summary>
/// A date in the game calendar, stored as a count of whole days since the start date
/// (1 January 1312). Calendar (chosen, owner may change): twelve months of 31/28/31/30/31/30/31/31/30/31/30/31
/// days, 365 days a year, NO leap years. Only the start year 1312 and the display format were stated by the owner.
/// </summary>
public readonly record struct GameDate
{
    /// <summary>First year of the game (owner-stated).</summary>
    public const int StartYear = 1312;

    public const int DaysPerYear = 365;

    static readonly int[] MonthLengths = { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };

    static readonly string[] MonthNames =
    {
        "January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December",
    };

    /// <summary>Whole days since 1 January 1312 (0 = the start date).</summary>
    public int DaysSinceStart { get; }

    public GameDate(int daysSinceStart)
    {
        if (daysSinceStart < 0) throw new ArgumentOutOfRangeException(nameof(daysSinceStart));
        DaysSinceStart = daysSinceStart;
    }

    /// <summary>1 January 1312 (start date: day and month chosen, owner may change).</summary>
    public static GameDate Start => new(0);

    public int Year => StartYear + DaysSinceStart / DaysPerYear;

    /// <summary>Month number 1 (January) to 12.</summary>
    public int Month => Locate().month + 1;

    /// <summary>Day of the month, from 1.</summary>
    public int Day => Locate().day;

    public string MonthName => MonthNames[Locate().month];

    /// <summary>English name of a month number 1 (January) to 12.</summary>
    public static string NameOfMonth(int month) =>
        month is >= 1 and <= 12 ? MonthNames[month - 1] : throw new ArgumentOutOfRangeException(nameof(month));

    public GameDate AddDays(int days) => new(DaysSinceStart + days);

    /// <summary>Formatted like "20 January 1312": day without leading zero, full English month name, year.</summary>
    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{Day} {MonthName} {Year}");

    (int month, int day) Locate()
    {
        int d = DaysSinceStart % DaysPerYear;
        int m = 0;
        while (d >= MonthLengths[m]) { d -= MonthLengths[m]; m++; }
        return (m, d + 1);
    }
}
