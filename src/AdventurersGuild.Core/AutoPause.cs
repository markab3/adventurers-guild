namespace AdventurersGuild.Core;

/// <summary>
/// Pauses the game clock while a popup the player must clear is pending, and gives the speed back afterwards
/// (owner statement 2027-01-01: "It should auto pause when your missions finish until you clear the pop up notification";
/// the rules below are chosen, owner may change; see docs/features/game-clock.md).
/// The UI calls <see cref="PopupShown"/> the moment a popup is queued and <see cref="PopupDismissed"/> when the player clears it.
/// <list type="bullet">
/// <item>The first popup pauses the clock and remembers the speed it had. Further popups only add to the count (pause once).</item>
/// <item>When the last popup is dismissed the remembered speed returns (Play or 2x; a clock that was Paused stays Paused).</item>
/// <item>If the player picks a speed while a popup is pending, that choice is honoured: nothing is restored afterwards.</item>
/// <item>A popup that arrives while the player has the clock running pauses it again and remembers the speed they chose.</item>
/// <item>After game over (<see cref="TimeState.Locked"/>) nothing is paused or restored.</item>
/// </list>
/// </summary>
public sealed class AutoPause
{
    readonly TimeState _time;
    TimeSpeed _previous;
    bool _paused;          // true while this class holds the pause and the player has not chosen a speed since
    bool _settingSpeed;    // true while this class itself changes the speed

    public AutoPause(TimeState time)
    {
        _time = time ?? throw new ArgumentNullException(nameof(time));
        _time.SpeedSelected += OnSpeedChanged;   // also a press on the speed already selected (Pause while auto paused) is the player's choice
    }

    /// <summary>Popups shown and not yet dismissed.</summary>
    public int Pending { get; private set; }

    /// <summary>True while the clock is held paused by a popup (and the player has not chosen another speed).</summary>
    public bool Holding => _paused;

    /// <summary>The speed that returns when the last popup is dismissed (meaningful while <see cref="Holding"/>).</summary>
    public TimeSpeed SpeedToRestore => _previous;

    void OnSpeedChanged(TimeSpeed _)
    {
        if (!_settingSpeed) _paused = false;   // the player chose a speed (or the game ended): honour it, restore nothing
    }

    void SetSpeed(TimeSpeed speed)
    {
        _settingSpeed = true;
        try { _time.Set(speed); }
        finally { _settingSpeed = false; }
    }

    /// <summary>A popup the player must clear was queued: pauses the clock now (before the next game day is processed).</summary>
    public void PopupShown()
    {
        Pending++;
        if (_time.Locked) return;
        if (_paused) return;   // already held: pause once
        _previous = _time.Speed;
        _paused = true;
        SetSpeed(TimeSpeed.Paused);
    }

    /// <summary>The player cleared one popup. The last one returns the clock to the speed it had before the pause.</summary>
    public void PopupDismissed()
    {
        if (Pending == 0) return;
        Pending--;
        if (Pending > 0) return;
        if (_paused && !_time.Locked) SetSpeed(_previous);
        _paused = false;
    }

    /// <summary>Forgets every pending popup without touching the speed (a new game starts).</summary>
    public void Reset()
    {
        Pending = 0;
        _paused = false;
    }
}
