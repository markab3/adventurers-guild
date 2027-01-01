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
        // A day handler may pause the clock (a result popup, see AutoPause): the days still owed stay in _progress and run on resume.
        while (_progress >= 1m && Multiplier(Speed) != 0)
        {
            _progress -= 1m;
            Date = Date.AddDays(1);
            RaiseDayAdvanced(Date);
        }
    }

    /// <summary>Number of <see cref="DayAdvanced"/> handlers that threw so far (a healthy game keeps 0).</summary>
    public int HandlerFailures { get; private set; }

    /// <summary>The most recent handler failure (null while none): the exception with its stack and the date it happened on.</summary>
    public (GameDate Date, Exception Error)? LastHandlerFailure { get; private set; }

    /// <summary>
    /// Raised when a <see cref="DayAdvanced"/> handler throws. The game logs it loudly (Godot output and the DEBUG panel). The clock itself
    /// never swallows silently: it counts the failure, keeps it in <see cref="LastHandlerFailure"/> and raises this event, and only then goes on.
    /// </summary>
    public event Action<GameDate, Delegate, Exception>? HandlerFailed;

    // One failing handler must not stop the others (the runner, the month end, the rival planner, the screens) on that day.
    void RaiseDayAdvanced(GameDate date)
    {
        var handlers = DayAdvanced;
        if (handlers == null) return;
        foreach (var h in handlers.GetInvocationList())
        {
            try { ((Action<GameDate>)h)(date); }
            catch (Exception e)
            {
                HandlerFailures++;
                LastHandlerFailure = (date, e);
                if (HandlerFailed == null) Console.Error.WriteLine($"GameClock: a DayAdvanced handler failed on {date}: {e}");
                else HandlerFailed.Invoke(date, h, e);
            }
        }
    }
}
