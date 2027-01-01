namespace AdventurersGuild.Core;

/// <summary>
/// Time speed selected with the time controls. <see cref="GameClock"/> turns it into game days per real
/// second (Paused 0, Play 1, Double 2).
/// </summary>
public enum TimeSpeed
{
    Paused,
    Play,
    Double,
}

/// <summary>Holds the selected <see cref="TimeSpeed"/>. Starts paused (chosen, owner may change). The clock reads it.</summary>
public sealed class TimeState
{
    public TimeSpeed Speed { get; private set; } = TimeSpeed.Paused;

    /// <summary>Raised only when the speed actually changes.</summary>
    public event Action<TimeSpeed>? SpeedChanged;

    /// <summary>Raised on every accepted <see cref="Set"/> call, also when the speed is already the one selected (a press on the button that is already down; <see cref="AutoPause"/> reads it as the player's choice).</summary>
    public event Action<TimeSpeed>? SpeedSelected;

    /// <summary>True after <see cref="Lock"/>: the speed can no longer be changed (game over).</summary>
    public bool Locked { get; private set; }

    /// <summary>Forces the speed to Paused and refuses every later <see cref="Set"/> (game over: the time controls are inert).</summary>
    public void Lock()
    {
        Set(TimeSpeed.Paused);
        Locked = true;
    }

    /// <summary>Selects a speed. Returns true if it changed, false if it was already selected or the state is <see cref="Locked"/>.</summary>
    public bool Set(TimeSpeed speed)
    {
        if (!Enum.IsDefined(speed)) throw new ArgumentOutOfRangeException(nameof(speed));
        if (Locked) return false;
        SpeedSelected?.Invoke(speed);
        if (speed == Speed) return false;
        Speed = speed;
        SpeedChanged?.Invoke(speed);
        return true;
    }
}
