namespace AdventurersGuild.Core;

/// <summary>
/// The game clock. A game day is the basis unit: at 1x one game day takes 1 real second (owner-stated), 2x is two
/// game days per real second (chosen, owner may change), Paused stops time. <see cref="Tick"/> is fed the real
/// seconds elapsed by the caller; this class never reads a wall clock. Fractions of a day are kept, so no time is lost.
/// </summary>
public sealed class GameClock
{
    /// <summary>Real seconds per game day at 1x (owner-stated).</summary>
    public const decimal RealSecondsPerDayAtOneX = 1.0m;

    /// <summary>
    /// Largest real delta one <see cref="Tick"/> accepts, in seconds (chosen, owner may change). A longer delta
    /// (for example the first frame after the app was in the background) is cut to this, so the clock never
    /// jumps far ahead.
    /// </summary>
    public const double MaxTickRealSeconds = 1.0;

    // Decimal so ten 0.1 s ticks make exactly one day (binary doubles would give 0.9999999999999999).
    decimal _progress;

    public GameClock(TimeState? time = null, GameDate? start = null)
    {
        Time = time ?? new TimeState();
        Date = start ?? GameDate.Start;
    }

    /// <summary>The selected speed (Paused until changed; chosen, owner may change).</summary>
    public TimeState Time { get; }

    public TimeSpeed Speed => Time.Speed;

    /// <summary>The current date (whole days).</summary>
    public GameDate Date { get; private set; }

    /// <summary>Part of the next day already elapsed, 0 up to but excluding 1.</summary>
    public double DayFraction => (double)_progress;

    /// <summary>Raised once for each whole day crossed, in order, with the new date.</summary>
    public event Action<GameDate>? DayAdvanced;

    /// <summary>Game days per real second at a speed: Paused 0, Play 1, Double 2.</summary>
    public static int Multiplier(TimeSpeed speed) => speed switch
    {
        TimeSpeed.Paused => 0,
        TimeSpeed.Play => 1,
        TimeSpeed.Double => 2,
        _ => throw new ArgumentOutOfRangeException(nameof(speed)),
    };

    /// <summary>Advances the clock by real seconds elapsed (cut to <see cref="MaxTickRealSeconds"/>). Does nothing while paused.</summary>
    public void Tick(double realSecondsElapsed)
    {
        if (double.IsNaN(realSecondsElapsed) || realSecondsElapsed <= 0) return;
        int mult = Multiplier(Speed);
        if (mult == 0) return;

        decimal real = (decimal)Math.Min(realSecondsElapsed, MaxTickRealSeconds);
        _progress += real * mult / RealSecondsPerDayAtOneX;
        while (_progress >= 1m)
        {
            _progress -= 1m;
            Date = Date.AddDays(1);
            DayAdvanced?.Invoke(Date);
        }
    }
}
