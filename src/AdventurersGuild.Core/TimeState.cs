namespace AdventurersGuild.Core;

/// <summary>
/// Time speed selected with the time controls. What each speed means for the game is undecided
/// (no timer or game loop exists); the value is only stored.
/// </summary>
public enum TimeSpeed
{
    Paused,
    Play,
    Double,
}

/// <summary>Holds the selected <see cref="TimeSpeed"/>. Starts paused (chosen, owner may change). Does nothing else.</summary>
public sealed class TimeState
{
    public TimeSpeed Speed { get; private set; } = TimeSpeed.Paused;

    /// <summary>Raised only when the speed actually changes.</summary>
    public event Action<TimeSpeed>? SpeedChanged;

    /// <summary>Selects a speed. Returns true if it changed, false if it was already selected.</summary>
    public bool Set(TimeSpeed speed)
    {
        if (!Enum.IsDefined(speed)) throw new ArgumentOutOfRangeException(nameof(speed));
        if (speed == Speed) return false;
        Speed = speed;
        SpeedChanged?.Invoke(speed);
        return true;
    }
}
