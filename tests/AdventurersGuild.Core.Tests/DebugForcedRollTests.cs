using System;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// The DEBUG-ONLY forced chance and forced score on <see cref="MissionRunner"/> (card "Mission rules in the UI"): they exist so
/// every outcome can be tried on a phone. They last for one mission. Remove with the debug buttons.
/// </summary>
public class DebugForcedRollTests
{
    static readonly MissionDistrict Slums = new("slums", "Slums");
    static readonly MissionDistrict Noble = new("pearl", "Noble");

    static (MissionRunner runner, MissionResult result) Run(int? chance, int? score, MissionDef mission, double successRoll = 0.5, int scoreRoll = 90)
    {
        var member = ResolutionFixtures.Member("a", ("Lockpicking", 3), ("Intimidation", 3), ("Persuasion", 3), ("Thievery", 3));
        var guild = new GuildState(0, new[] { member, ResolutionFixtures.Member("b", ("Lockpicking", 3), ("Intimidation", 3)) });
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new ScriptedRandom(new[] { successRoll }, new[] { scoreRoll, 0 }), guild)
        {
            DebugForcedChance = chance,
            DebugForcedScore = score,
        };
        var team = mission.TeamMin == 1 ? new[] { member.Agent } : new[] { member.Agent, guild.Roster[1].Agent };
        Assert.True(runner.Start(mission, team, mission.AllowsDistrict(Slums.Id, Slums.Type) ? Slums : Noble, GameDate.Start).Started);
        var result = Assert.Single(runner.Advance(GameDate.Start.AddDays(mission.DurationDays)));
        return (runner, result);
    }

    [Fact]
    public void ForcedChanceZero_AlwaysFails_AndHundredAlwaysSucceeds()
    {
        var m = ResolutionFixtures.Mock("pickpocket");
        Assert.False(Run(0, null, m, successRoll: 0.0).result.Success);   // a roll of 0 would pass any chance above 0
        Assert.True(Run(100, null, m, successRoll: 0.99).result.Success);
        Assert.Equal(0, Run(0, null, m).result.Chance);
        Assert.Equal(100, Run(100, null, m).result.Chance);
    }

    [Fact]
    public void ForcedScore_ReplacesTheRolledScore_AndPicksTheBand()
    {
        var heist = ResolutionFixtures.Mock("heist");   // MOCK bands: Killed to 5, Captured to 25, ...
        var (_, killed) = Run(0, 0, heist, scoreRoll: 90);
        Assert.Equal(FailureOutcome.CharacterKilled, killed.Outcome);
        Assert.Equal(0, killed.Score);
        var (_, clean) = Run(0, 100, heist, scoreRoll: 0);
        Assert.Equal(FailureOutcome.CleanGetaway, clean.Outcome);
    }

    [Fact]
    public void TheOverrides_LastForOneMission()
    {
        var m = ResolutionFixtures.Mock("pickpocket");
        var (runner, _) = Run(0, 0, m);
        Assert.Null(runner.DebugForcedChance);
        Assert.Null(runner.DebugForcedScore);
    }

    [Fact]
    public void NoOverride_LeavesTheFormulaAlone()
    {
        var m = ResolutionFixtures.Mock("pickpocket");
        var (_, r) = Run(null, null, m, successRoll: 0.0);
        Assert.True(r.Success);
        Assert.Equal(MissionChance.SuccessChance(m, new[] { ResolutionFixtures.Agent("a", ("Thievery", 3)) }, Slums).Total, r.Chance);
    }
}
