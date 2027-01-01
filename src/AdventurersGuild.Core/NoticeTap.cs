namespace AdventurersGuild.Core;

/// <summary>What a tap on a notice (an event toast or an Events list entry) does.</summary>
/// <param name="Act">False when the tap is ignored entirely (game over, or a popover is showing): nothing below happens.</param>
/// <param name="Dismiss">The tapped toast is dismissed at once.</param>
/// <param name="Pause">The clock is paused (a manual pause, not an auto pause: nothing restores the speed).</param>
/// <param name="ShowMap">The Map tab is shown (false when it already shows).</param>
/// <param name="DistrictId">The district to select and centre on, or null for none.</param>
public readonly record struct NoticeTapDecision(bool Act, bool Dismiss, bool Pause, bool ShowMap, string? DistrictId);

/// <summary>
/// The decision for a tap on a notice (owner statement 2027-01-01: "Don't pause for rivals but when you tap a notification about a rival
/// operation it should pause and select the district"; the details are chosen, owner may change: docs/features/game-clock.md "Notice tap").
/// No Godot types: the UI asks and then does what the decision says.
/// </summary>
public static class NoticeTap
{
    public static readonly NoticeTapDecision Ignored = new(false, false, false, false, null);

    /// <param name="gameOver">The game has ended (the dissolved or victory popover is, or will be, up).</param>
    /// <param name="popoverShowing">A popover is showing.</param>
    /// <param name="districtId">The notice's district, null or empty when it has none.</param>
    /// <param name="mapShowing">The Map tab is the one showing.</param>
    public static NoticeTapDecision Decide(bool gameOver, bool popoverShowing, string? districtId, bool mapShowing)
    {
        if (gameOver || popoverShowing) return Ignored;
        if (string.IsNullOrEmpty(districtId)) return new NoticeTapDecision(true, true, false, false, null);   // only dismisses
        return new NoticeTapDecision(true, true, true, !mapShowing, districtId);
    }
}
