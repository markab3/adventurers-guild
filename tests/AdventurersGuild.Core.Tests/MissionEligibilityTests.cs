using System.Collections.Generic;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

public class MissionEligibilityTests
{
    static AgentState Agent(int pickpocketing = 0, bool away = false, string? awayDetail = null,
        bool injured = false, string? injuryDetail = null) =>
        new(away, awayDetail, injured, injuryDetail,
            new Dictionary<string, int> { ["Pickpocketing"] = pickpocketing });

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(10)]
    public void Pickpocket_NeedsPickpocketingOneOrMore_Eligible(int level)
    {
        var r = MissionEligibility.Check(Agent(level), "Pickpocket");
        Assert.True(r.IsEligible);
        Assert.Null(r.Reason);
    }

    [Fact]
    public void Pickpocket_LevelZero_IsIneligibleWithReason()
    {
        var r = MissionEligibility.Check(Agent(0), "Pickpocket");
        Assert.False(r.IsEligible);
        Assert.Equal("Needs Pickpocketing 1+ (has 0)", r.Reason);
    }

    [Fact]
    public void Pickpocket_SkillMissingFromDictionary_CountsAsZero()
    {
        var agent = new AgentState(false, null, false, null, new Dictionary<string, int> { ["Stealth"] = 3 });
        var r = MissionEligibility.Check(agent, "Pickpocket");
        Assert.False(r.IsEligible);
        Assert.Equal("Needs Pickpocketing 1+ (has 0)", r.Reason);
    }

    [Fact]
    public void OtherMissions_HaveNoStatedSkillRule()
    {
        Assert.True(MissionEligibility.Check(Agent(0), "Gather Intel").IsEligible);
        Assert.True(MissionEligibility.Check(Agent(0), "Burglary").IsEligible);
        Assert.Null(MissionEligibility.SkillRequirement("Burglary"));
    }

    [Fact]
    public void SkillRequirement_Pickpocket()
    {
        Assert.Equal(("Pickpocketing", 1), MissionEligibility.SkillRequirement("Pickpocket"));
    }

    [Theory]
    [InlineData("Pickpocket")]
    [InlineData("Gather Intel")]
    public void Away_IsIneligibleForAnyMission(string mission)
    {
        var r = MissionEligibility.Check(Agent(3, away: true, awayDetail: "Burglary"), mission);
        Assert.False(r.IsEligible);
        Assert.Equal("Away on a mission: Burglary", r.Reason);
    }

    [Fact]
    public void Away_WithoutDetail_StillGivesAReason()
    {
        var r = MissionEligibility.Check(Agent(3, away: true), "Pickpocket");
        Assert.Equal("Away on a mission", r.Reason);
    }

    [Theory]
    [InlineData("Pickpocket")]
    [InlineData("Patrol")]
    public void Injured_IsIneligibleForAnyMission(string mission)
    {
        var r = MissionEligibility.Check(Agent(3, injured: true, injuryDetail: "recovers soon"), mission);
        Assert.False(r.IsEligible);
        Assert.Equal("Injured, recovers soon", r.Reason);
    }

    [Fact]
    public void Injured_WithoutDetail_StillGivesAReason()
    {
        Assert.Equal("Injured", MissionEligibility.Check(Agent(3, injured: true), "Patrol").Reason);
    }

    [Fact]
    public void ReasonOrder_AwayThenInjuredThenSkill()
    {
        Assert.StartsWith("Away", MissionEligibility.Check(Agent(0, away: true, injured: true), "Pickpocket").Reason);
        Assert.StartsWith("Injured", MissionEligibility.Check(Agent(0, injured: true), "Pickpocket").Reason);
    }

    [Fact]
    public void Check_NullAgent_Throws()
    {
        Assert.Throws<System.ArgumentNullException>(() => MissionEligibility.Check(null!, "Pickpocket"));
    }

    [Fact]
    public void TeamSize_SingleAgentWithExtras_Describe()
    {
        Assert.Equal("1 agent required. Extra agents may improve success or yield.", new TeamSize(1, true).Describe());
    }

    [Fact]
    public void TeamSize_TeamWithoutExtras_Describe()
    {
        Assert.Equal("3 agents required.", new TeamSize(3, false).Describe());
    }

    [Fact]
    public void TeamSize_Satisfaction()
    {
        var single = new TeamSize(1, false);
        Assert.False(single.IsSatisfiedBy(0));
        Assert.True(single.IsSatisfiedBy(1));
        Assert.False(single.IsSatisfiedBy(2));
        var extras = new TeamSize(2, true);
        Assert.False(extras.IsSatisfiedBy(1));
        Assert.True(extras.IsSatisfiedBy(2));
        Assert.True(extras.IsSatisfiedBy(5));
    }

    [Fact]
    public void TeamSize_RequiresAtLeastOne()
    {
        Assert.Throws<System.ArgumentOutOfRangeException>(() => new TeamSize(0, false));
    }
}
