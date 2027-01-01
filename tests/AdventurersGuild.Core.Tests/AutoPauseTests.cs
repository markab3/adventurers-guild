using Xunit;

namespace AdventurersGuild.Core.Tests;

public class AutoPauseTests
{
    static (TimeState time, AutoPause ap) Make(TimeSpeed speed)
    {
        var t = new TimeState();
        t.Set(speed);
        return (t, new AutoPause(t));
    }

    [Theory]
    [InlineData(TimeSpeed.Play)]
    [InlineData(TimeSpeed.Double)]
    public void A_popup_pauses_the_clock_and_dismissing_it_restores_the_speed(TimeSpeed before)
    {
        var (t, ap) = Make(before);
        ap.PopupShown();
        Assert.Equal(TimeSpeed.Paused, t.Speed);
        Assert.True(ap.Holding);
        ap.PopupDismissed();
        Assert.Equal(before, t.Speed);
        Assert.False(ap.Holding);
        Assert.Equal(0, ap.Pending);
    }

    [Fact]
    public void A_clock_that_was_paused_stays_paused()
    {
        var (t, ap) = Make(TimeSpeed.Paused);
        ap.PopupShown();
        Assert.Equal(TimeSpeed.Paused, t.Speed);
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Paused, t.Speed);
    }

    [Fact]
    public void Several_popups_pause_once_and_resume_after_the_last()
    {
        var (t, ap) = Make(TimeSpeed.Double);
        int changes = 0;
        t.SpeedChanged += _ => changes++;
        ap.PopupShown();
        ap.PopupShown();
        ap.PopupShown();
        Assert.Equal(3, ap.Pending);
        Assert.Equal(1, changes);
        ap.PopupDismissed();
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Paused, t.Speed);
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Double, t.Speed);
        Assert.Equal(2, changes);
    }

    [Theory]
    [InlineData(TimeSpeed.Play)]
    [InlineData(TimeSpeed.Double)]
    public void A_speed_the_player_picks_while_the_popup_is_up_is_honoured(TimeSpeed chosen)
    {
        var (t, ap) = Make(chosen == TimeSpeed.Play ? TimeSpeed.Double : TimeSpeed.Play);
        ap.PopupShown();
        t.Set(chosen);
        Assert.False(ap.Holding);
        ap.PopupDismissed();
        Assert.Equal(chosen, t.Speed);
    }

    [Fact]
    public void The_player_pausing_again_while_the_popup_is_up_keeps_it_paused_after_dismissal()
    {
        var (t, ap) = Make(TimeSpeed.Play);
        ap.PopupShown();
        t.Set(TimeSpeed.Double);
        t.Set(TimeSpeed.Paused);
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Paused, t.Speed);
    }

    [Fact]
    public void Pressing_Pause_while_the_popup_has_paused_the_clock_keeps_it_paused()
    {
        var (t, ap) = Make(TimeSpeed.Double);
        ap.PopupShown();
        Assert.False(t.Set(TimeSpeed.Paused));   // already Paused: no change, but the player chose it
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Paused, t.Speed);
    }

    [Fact]
    public void A_new_popup_while_the_player_runs_the_clock_pauses_again_and_remembers_the_chosen_speed()
    {
        var (t, ap) = Make(TimeSpeed.Play);
        ap.PopupShown();
        t.Set(TimeSpeed.Double);
        ap.PopupShown();
        Assert.Equal(TimeSpeed.Paused, t.Speed);
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Paused, t.Speed);
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Double, t.Speed);
    }

    [Fact]
    public void Game_over_never_restores()
    {
        var (t, ap) = Make(TimeSpeed.Double);
        ap.PopupShown();
        t.Lock();
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Paused, t.Speed);
        Assert.False(t.Set(TimeSpeed.Play));
    }

    [Fact]
    public void A_popup_after_game_over_changes_nothing()
    {
        var (t, ap) = Make(TimeSpeed.Double);
        t.Lock();
        ap.PopupShown();
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Paused, t.Speed);
        Assert.False(ap.Holding);
    }

    [Fact]
    public void Extra_dismissals_are_ignored_and_a_second_cycle_works()
    {
        var (t, ap) = Make(TimeSpeed.Play);
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Play, t.Speed);
        Assert.Equal(0, ap.Pending);
        ap.PopupShown();
        ap.PopupDismissed();
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Play, t.Speed);
        t.Set(TimeSpeed.Double);
        ap.PopupShown();
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Double, t.Speed);
    }

    [Fact]
    public void Reset_forgets_pending_popups_without_touching_the_speed()
    {
        var (t, ap) = Make(TimeSpeed.Play);
        ap.PopupShown();
        ap.Reset();
        Assert.Equal(0, ap.Pending);
        Assert.Equal(TimeSpeed.Paused, t.Speed);
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Paused, t.Speed);
    }

    [Fact]
    public void A_pause_inside_a_day_handler_stops_the_tick_and_keeps_the_days_owed()
    {
        var (t, ap) = Make(TimeSpeed.Double);
        var clock = new GameClock(t);
        int days = 0;
        clock.DayAdvanced += _ => { days++; if (days == 1) ap.PopupShown(); };
        clock.Tick(1.0);   // 2x: two days due, the first day's handler pauses
        Assert.Equal(1, days);
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Double, t.Speed);
        clock.Tick(0.5);   // the owed day runs first (1 owed + 1 new)
        Assert.Equal(3, days);
    }
}
