using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>How the game ended: the player won (every rival guild fell) or lost (the player's guild was eliminated).</summary>
public enum GameOutcome { InProgress, Won, Lost }

/// <summary>
/// The win and lose conditions over a <see cref="WorldState"/> (docs/features/victory-and-rivals.md). Tracks which guilds are standing
/// (a guild stands while it has at least one character and one holding; <see cref="WorldState.Eliminate"/> removes the others) and
/// ends the game the instant the result is decided:
/// <list type="bullet">
/// <item>The player's guild is eliminated: <see cref="GameOutcome.Lost"/>, whatever else is standing, with the cause
/// (<see cref="LossCause"/>: no characters, owner statement 2026-12-29, or no holdings, owner statement 2026-12-30).</item>
/// <item>Exactly one guild stands and it is the player's: <see cref="GameOutcome.Won"/> (owner 2026-12-30: "Add the win condition for only 1 guild standing").</item>
/// <item>Several guilds fall in the same instant (one mission result, one <see cref="WorldState.BeginSettle"/> scope): they are
/// judged together, the player's first. The last two falling together with the player among them is a loss (chosen tie rule); the
/// player standing while every other guild falls at once is a win.</item>
/// </list>
/// The constabulary is not a guild and does not count (not modelled yet). The control-all-districts win is not built.
/// When the game ends <see cref="WorldState.IsOver"/> becomes true: the runners, the rival planner and the month end process
/// nothing more, and the UI pauses and locks the clock. A New Game builds a fresh world and a fresh <see cref="GameState"/>.
/// Chosen, owner may change: the tie rule, and that the win is judged only after an elimination (a world that starts with one
/// guild is not won at the start).
/// </summary>
public sealed class GameState
{
    readonly WorldState _world;

    public GameState(WorldState world)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _world.StandingSettled += Evaluate;
    }

    public WorldState World => _world;

    public GameOutcome Outcome { get; private set; } = GameOutcome.InProgress;

    /// <summary>True once the game has been won or lost; it never reverts.</summary>
    public bool IsOver => Outcome != GameOutcome.InProgress;

    /// <summary>Why the player lost (set with <see cref="GameOutcome.Lost"/>); null otherwise.</summary>
    public EliminationCause? LossCause { get; private set; }

    /// <summary>The guilds that still stand, in guild list order.</summary>
    public IReadOnlyList<GuildRecord> Standing => _world.StandingGuilds.ToList();

    /// <summary>Raised once, when the game ends, after <see cref="WorldState.IsOver"/> is set.</summary>
    public event Action<GameOutcome>? Ended;

    void Evaluate()
    {
        if (IsOver) return;
        var player = _world.Player;
        if (player.Elimination is { } cause)
        {
            LossCause = cause;
            End(GameOutcome.Lost);
            return;
        }
        var standing = _world.StandingGuilds.ToList();
        if (standing.Count == 1 && standing[0].IsPlayer) End(GameOutcome.Won);
        // Exactly one rival standing means the player fell first (handled above); nobody standing cannot happen with the player standing.
    }

    void End(GameOutcome outcome)
    {
        Outcome = outcome;
        _world.IsOver = true;
        Ended?.Invoke(outcome);
    }
}
