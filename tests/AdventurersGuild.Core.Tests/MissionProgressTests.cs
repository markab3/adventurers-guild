using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

public class MissionProgressTests
{
    static ActiveMission Mission(int start, int days)
    {
        var def = new MissionDef("m", "M", System.Array.Empty<string>(), System.Array.Empty<SkillRequirement>(),
            1, 1, days, 0.5, 0, System.Array.Empty<FailureOption>());
        return new ActiveMission(def, new MissionDistrict("d", "T"), System.Array.Empty<MissionAgent>(),
            new GameDate(start), new GameDate(start + days));
    }

    [Fact]
    public void DaysLeft_counts_down_and_stops_at_zero()
    {
        var m = Mission(2, 6);
        Assert.Equal(6, MissionProgress.DaysLeft(m, new GameDate(2)));
        Assert.Equal(1, MissionProgress.DaysLeft(m, new GameDate(7)));
        Assert.Equal(0, MissionProgress.DaysLeft(m, new GameDate(8)));
        Assert.Equal(0, MissionProgress.DaysLeft(m, new GameDate(20)));
    }

    [Fact]
    public void Fraction_uses_days_and_day_fraction()
    {
        var m = Mission(0, 4);
        Assert.Equal(0.0, MissionProgress.Fraction(m, new GameDate(0)));
        Assert.Equal(0.25, MissionProgress.Fraction(m, new GameDate(1)));
        Assert.Equal(0.375, MissionProgress.Fraction(m, new GameDate(1), 0.5));
        Assert.Equal(1.0, MissionProgress.Fraction(m, new GameDate(9), 0.9));
    }

    [Fact]
    public void Fraction_does_not_move_when_the_clock_does_not_move()
    {
        var m = Mission(0, 4);
        var clock = new GameClock();   // starts Paused
        double before = MissionProgress.Fraction(m, clock.Date, clock.DayFraction);
        clock.Tick(1.0);
        Assert.Equal(before, MissionProgress.Fraction(m, clock.Date, clock.DayFraction));
    }

    [Fact]
    public void DaysUntil_and_text()
    {
        Assert.Equal(5, MissionProgress.DaysUntil(new GameDate(15), new GameDate(10)));
        Assert.Equal(0, MissionProgress.DaysUntil(new GameDate(10), new GameDate(12)));
        Assert.Equal("1 day", MissionProgress.Days(1));
        Assert.Equal("3 days", MissionProgress.Days(3));
        Assert.Equal("0 days", MissionProgress.Days(0));
    }
}

public class MissionRunnerTrackTests
{
    static readonly MissionSettings Settings = new(6, 10, 5, 0.05, 0.95);

    [Fact]
    public void Track_frees_an_already_wounded_character_on_their_date()
    {
        var a = new MissionAgent("a", "A", CharacterProgression.NewHire());
        a.Status = CharacterStatus.Wounded(new GameDate(5));
        var runner = new MissionRunner(Settings, new System.Random(1), new GuildState(0));
        runner.Track(a);
        runner.Track(a);   // a second call changes nothing
        runner.Advance(new GameDate(4));
        Assert.Equal(StatusKind.Wounded, a.Status.Kind);
        runner.Advance(new GameDate(5));
        Assert.True(a.Status.IsAvailable);
    }

    [Fact]
    public void Track_ignores_available_and_busy_characters()
    {
        var a = new MissionAgent("a", "A", CharacterProgression.NewHire());
        var runner = new MissionRunner(Settings, new System.Random(1), new GuildState(0));
        runner.Track(a);
        a.Status = CharacterStatus.Busy("m");
        runner.Track(a);
        runner.Advance(new GameDate(50));
        Assert.Equal(StatusKind.Busy, a.Status.Kind);
    }
}
