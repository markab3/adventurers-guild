using System;

namespace AdventurersGuild.Core;

/// <summary>
/// Display helpers for missions in progress and recovering characters, all in game days read from the clock's date
/// and day fraction (so nothing moves while the clock is Paused). Plain arithmetic, no rules.
/// </summary>
public static class MissionProgress
{
    /// <summary>Whole game days left until the mission finishes (0 when it is due). Never negative.</summary>
    public static int DaysLeft(ActiveMission mission, GameDate today)
    {
        ArgumentNullException.ThrowIfNull(mission);
        return Math.Max(0, mission.FinishDate.DaysSinceStart - today.DaysSinceStart);
    }

    /// <summary>
    /// How far a mission is, 0 to 1: whole days elapsed plus the part of the current day already elapsed
    /// (<paramref name="dayFraction"/>, from <see cref="GameClock.DayFraction"/>), over the duration.
    /// </summary>
    public static double Fraction(ActiveMission mission, GameDate today, double dayFraction = 0)
    {
        ArgumentNullException.ThrowIfNull(mission);
        int duration = mission.FinishDate.DaysSinceStart - mission.StartDate.DaysSinceStart;
        if (duration <= 0) return 1;
        double elapsed = today.DaysSinceStart - mission.StartDate.DaysSinceStart + Math.Clamp(dayFraction, 0, 1);
        return Math.Clamp(elapsed / duration, 0, 1);
    }

    /// <summary>Whole game days from <paramref name="today"/> until <paramref name="until"/> (0 when reached). Never negative.</summary>
    public static int DaysUntil(GameDate until, GameDate today) =>
        Math.Max(0, until.DaysSinceStart - today.DaysSinceStart);

    /// <summary>"1 day" or "N days".</summary>
    public static string Days(int n) => n == 1 ? "1 day" : $"{n} days";
}
