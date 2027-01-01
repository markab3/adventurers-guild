using Xunit;

namespace AdventurersGuild.Core.Tests;

public class NoticeTapTests
{
    [Fact]
    public void A_notice_with_a_district_pauses_shows_the_map_selects_and_dismisses()
    {
        var d = NoticeTap.Decide(false, false, "market", mapShowing: false);
        Assert.Equal(new NoticeTapDecision(true, true, true, true, "market"), d);
    }

    [Fact]
    public void On_the_map_tab_the_tab_is_not_switched()
    {
        var d = NoticeTap.Decide(false, false, "market", mapShowing: true);
        Assert.True(d.Act); Assert.True(d.Pause); Assert.False(d.ShowMap); Assert.Equal("market", d.DistrictId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void A_notice_without_a_district_only_dismisses(string? id)
    {
        var d = NoticeTap.Decide(false, false, id, mapShowing: false);
        Assert.Equal(new NoticeTapDecision(true, true, false, false, null), d);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Game_over_or_a_popover_ignores_the_tap(bool gameOver, bool popover)
    {
        Assert.Equal(NoticeTap.Ignored, NoticeTap.Decide(gameOver, popover, "market", mapShowing: false));
    }

    [Theory]
    [InlineData(TimeSpeed.Play)]
    [InlineData(TimeSpeed.Double)]
    public void A_manual_pause_is_not_restored_by_the_auto_pause(TimeSpeed before)
    {
        var t = new TimeState();
        t.Set(before);
        var ap = new AutoPause(t);
        ap.PopupShown();
        t.Set(TimeSpeed.Paused);        // what the tap does
        ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Paused, t.Speed);
    }

    [Fact]
    public void A_tap_pause_with_no_popup_stays_paused_until_the_player_resumes()
    {
        var t = new TimeState();
        t.Set(TimeSpeed.Double);
        var ap = new AutoPause(t);
        t.Set(TimeSpeed.Paused);
        ap.PopupShown(); ap.PopupDismissed();
        Assert.Equal(TimeSpeed.Paused, t.Speed);
    }
}
