using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using AdventurersGuild.Core;
using Xunit;

namespace AdventurersGuild.Core.Tests;

/// <summary>
/// Integration pass 2026-12-31 #2 (docs/integration-tests/mission-resolution.md, cases MRES-01 to MRES-05): the shipped mission
/// data and the real <see cref="MissionRunner"/> are checked against the tables WRITTEN IN docs/features/mission-resolution.md
/// (parsed from the markdown, not copied here), so a change to the data or the document that makes them disagree fails.
/// Every band number is MOCK; the test asserts that the document and the game agree, not that the numbers are right.
/// </summary>
public class MissionResolutionDocConformanceTests
{
    static readonly string[] Outcomes = { "Killed", "Captured", "Wounded", "Fight Broke Out", "Close Call", "Clean Getaway" };
    static readonly FailureOutcome[] OutcomeEnum =
    {
        FailureOutcome.CharacterKilled, FailureOutcome.CharacterCaptured, FailureOutcome.CharacterWounded,
        FailureOutcome.FightBrokeOut, FailureOutcome.CloseCall, FailureOutcome.CleanGetaway,
    };

    static string[] DocLines => File.ReadAllLines(CityMapDataTests.FindUp("docs/features/mission-resolution.md"));

    /// <summary>The band table: mission name to six cells, null for "none", else the upper bound.</summary>
    static Dictionary<string, int?[]> DocBands()
    {
        var lines = DocLines;
        int h = Array.FindIndex(lines, l => l.StartsWith("| Mission | Killed |", StringComparison.Ordinal));
        Assert.True(h >= 0, "the band table header was not found in mission-resolution.md");
        var map = new Dictionary<string, int?[]>();
        for (int i = h + 2; i < lines.Length && lines[i].StartsWith("|", StringComparison.Ordinal); i++)
        {
            var cells = lines[i].Trim().Trim('|').Split('|').Select(c => c.Trim()).ToArray();
            Assert.Equal(7, cells.Length);
            map[cells[0]] = cells.Skip(1).Select(c => c == "none" ? (int?)null : int.Parse(Regex.Match(c, @"^to (\d+)$").Groups[1].Value)).ToArray();
        }
        return map;
    }

    static IEnumerable<(FailureOutcome outcome, int upTo)> Expected(int?[] cells) =>
        cells.Select((c, i) => (i, c)).Where(x => x.c != null).Select(x => (OutcomeEnum[x.i], x.c!.Value));

    public static IEnumerable<object[]> DocMissionNames() => DocBands().Keys.Select(k => new object[] { k });

    // MRES-01: the document's table and the shipped data describe the same bands.
    [Fact]
    public void MRES01_EveryMissionInTheCatalogueHasARowInTheDocumentTable_AndNothingElse()
    {
        var doc = DocBands().Keys.OrderBy(x => x).ToList();
        var data = MissionCatalogue.Default.Missions.Select(m => m.Name).OrderBy(x => x).ToList();
        Assert.Equal(data, doc);
        Assert.Equal(19 + UniqueMissions.ByDistrict.Count, doc.Count);   // 33: the 17 owner missions, two Establish, the 14 district missions
    }

    [Theory]
    [MemberData(nameof(DocMissionNames))]
    public void MRES01_TheShippedBandsEqualTheDocumentRow(string name)
    {
        var m = MissionCatalogue.Default.Missions.Single(x => x.Name == name);
        var actual = m.FailureBands.Select(b => (b.Outcome, b.UpTo)).ToList();
        Assert.Equal(Expected(DocBands()[name]).ToList(), actual);
        Assert.Equal(100, actual[^1].UpTo);   // "The bands cover 0 to 100 with no gap and the last band's upper bound is 100"
    }

    // MRES-02: through the runner, every bound and the score above it, without and with a Safehouse (+20, capped at 100).
    [Theory]
    [MemberData(nameof(DocMissionNames))]
    public void MRES02_TheRunnerPicksTheDocumentedBand_AtEveryBoundary_WithAndWithoutASafehouse(string name)
    {
        var m = MissionCatalogue.Default.Missions.Single(x => x.Name == name);
        var bands = Expected(DocBands()[name]).ToList();
        // Free of the MOCK gating that is not under test (district list, skills, team, cost, target); the bands stay the shipped ones.
        var open = m with
        {
            DistrictTypes = Array.Empty<string>(), DistrictIds = Array.Empty<string>(), ExcludeDistrictIds = Array.Empty<string>(),
            Requirements = Array.Empty<SkillRequirement>(), TeamMin = 1, Cost = 0, ProducesHolding = null, NeedsTarget = null,
            RequiresHold = false, Effects = Array.Empty<MissionEffect>(),   // the district missions' own gating (hold, prisoner, chosen district) is not under test either
            NeedsIntel = false, MinControl = 0, MinIntel = 0, LockedReason = null,
        };
        var scores = new SortedSet<int> { 0, 100 };
        foreach (var (_, upTo) in bands) { scores.Add(upTo); if (upTo < 100) scores.Add(upTo + 1); }
        FailureOutcome Doc(int s) => bands.First(b => s <= b.upTo).outcome;
        foreach (bool safehouse in new[] { false, true })
            foreach (int s in scores)
            {
                var (world, guild) = ResolutionFixtures.World(0, ResolutionFixtures.Member("a"));
                if (safehouse) world.AddHolding("player", new Holding("player_safehouse_slums", Holding.SafehouseKind, "Safehouse", "slums"));
                var runner = new MissionRunner(MissionCatalogue.Default.Settings, new ScriptedRandom(new[] { 0.99 }, new[] { s, 0 }), guild, world);
                var start = runner.Start(open with { BaseChance = 0 }, new[] { guild.Roster[0].Agent }, new MissionDistrict("slums", "Slums"), GameDate.Start);
                Assert.True(start.Started, start.Reason);
                var r = Assert.Single(runner.Advance(GameDate.Start.AddDays(open.DurationDays)));
                int used = safehouse ? Math.Min(100, s + 20) : s;
                Assert.False(r.Success);
                Assert.Equal(used, r.Score);
                Assert.Equal(safehouse, r.SafehouseApplied);
                Assert.True(Doc(used) == r.Outcome, $"{name}: rolled {s}{(safehouse ? " + Safehouse = " + used : "")}, document says {Doc(used)}, game gave {r.Outcome}");
            }
    }

    // MRES-03: the document's own failure examples (Heist, with and without the Safehouse).
    [Theory]
    [InlineData(22, false, 22, FailureOutcome.CharacterCaptured)]
    [InlineData(22, true, 42, FailureOutcome.FightBrokeOut)]
    [InlineData(4, true, 24, FailureOutcome.CharacterCaptured)]
    [InlineData(90, true, 100, FailureOutcome.CleanGetaway)]
    public void MRES03_TheDocumentsHeistFailureExamples(int rolled, bool safehouse, int used, FailureOutcome outcome)
    {
        var heist = ResolutionFixtures.Mock("heist");
        var (world, guild) = ResolutionFixtures.World(0, ResolutionFixtures.Member("a", ("Lockpicking", 2), ("Intimidation", 1)), ResolutionFixtures.Member("b"));
        if (safehouse) world.AddHolding("player", new Holding("player_safehouse_pearl", Holding.SafehouseKind, "Safehouse", "pearl"));
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new ScriptedRandom(new[] { 0.99 }, new[] { rolled, 0 }), guild, world);
        var team = new[] { guild.Roster[0].Agent, guild.Roster[1].Agent };
        Assert.True(runner.Start(heist, team, ResolutionFixtures.District(world, "pearl"), GameDate.Start).Started);
        var r = Assert.Single(runner.Advance(GameDate.Start.AddDays(heist.DurationDays)));
        Assert.Equal(used, r.Score);
        Assert.Equal(outcome, r.Outcome);
    }

    // MRES-04: the document's worked chance examples (arithmetic of the formula; MOCK skills as written in the table).
    static MissionAgent A(string id, params (string, int)[] s) => ResolutionFixtures.Agent(id, s);
    static int Chance(MissionDef m, params MissionAgent[] team) => MissionChance.SuccessChance(m, team, ResolutionFixtures.Any).Total;
    static int Raw(MissionDef m, params MissionAgent[] team) => MissionChance.SuccessChance(m, team, ResolutionFixtures.Any).Raw;

    [Fact]
    public void MRES04_HeistWithFourAssigned_IsOneHundredAndFive_ClampedToOneHundred()
    {
        var heist = ResolutionFixtures.Mock("heist") with { OptionalSkills = new[] { "Stealth" } };   // the document's example optional skill
        var team = new[] { A("a", ("Lockpicking", 3), ("Intimidation", 1), ("Stealth", 1)), A("b"), A("c"), A("d") };
        Assert.Equal(105, Raw(heist, team));
        Assert.Equal(100, Chance(heist, team));
    }

    [Fact]
    public void MRES04_TheRemainingWorkedExamples()
    {
        Assert.Equal(50, Chance(ResolutionFixtures.NoOpt("heist"), A("a", ("Lockpicking", 2), ("Intimidation", 1)), A("b")));
        Assert.Equal(80, Chance(ResolutionFixtures.NoOpt("gather_intel"), A("a", ("Gather Information", 1))));
        Assert.Equal(90, Chance(ResolutionFixtures.NoOpt("pickpocket"), A("a", ("Thievery", 3))));
        Assert.Equal(70, Chance(ResolutionFixtures.NoOpt("assassinate_official"), A("a", ("Poisons", 1), ("Stealth", 3)), A("b")));
        Assert.Equal(65, Chance(ResolutionFixtures.NoOpt("patrol"), A("a"), A("b"), A("c")));
        Assert.Equal(70, Chance(ResolutionFixtures.NoOpt("root_out_enemy_holding"),
            A("a", ("Combat: Melee Weapons", 1)), A("b"), A("c"), A("d"), A("e"), A("f")));
        Assert.Equal(80, Chance(ResolutionFixtures.NoOpt("establish_storehouse"), A("a", ("Persuasion", 2)), A("b")));
    }

    [Fact]
    public void MRES04_RootOutWithSevenAssigned_IsRefused()
    {
        var m = ResolutionFixtures.NoOpt("root_out_enemy_holding") with { NeedsTarget = null, NeedsIntel = false };   // the target gate is not under test here
        var (world, guild) = ResolutionFixtures.World(0, Enumerable.Range(0, 7).Select(i => ResolutionFixtures.Member("m" + i, ("Combat: Melee Weapons", 1))).ToArray());
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new Random(1), guild, world);
        var start = runner.Start(m, guild.Roster.Select(r => r.Agent).ToList(), new MissionDistrict("slums", "Slums"), GameDate.Start);
        Assert.False(start.Started);
        Assert.Contains("at most", start.Reason, StringComparison.OrdinalIgnoreCase);
    }

    // MRES-05: the infamy sentence of the document table: Clean Getaway adds 0, each other outcome adds 1, once per mission.
    [Theory]
    [InlineData(0, 1)]    // Killed
    [InlineData(10, 1)]   // Captured
    [InlineData(30, 1)]   // Wounded
    [InlineData(45, 1)]   // Fight Broke Out
    [InlineData(70, 1)]   // Close Call
    [InlineData(90, 0)]   // Clean Getaway
    public void MRES05_HeistInfamyChangeByOutcome(int score, int infamy)
    {
        var heist = ResolutionFixtures.Mock("heist");
        var (world, guild) = ResolutionFixtures.World(0, ResolutionFixtures.Member("a", ("Lockpicking", 2), ("Intimidation", 1)), ResolutionFixtures.Member("b"), ResolutionFixtures.Member("c"));
        var runner = new MissionRunner(MissionCatalogue.Default.Settings, new ScriptedRandom(new[] { 0.99 }, new[] { score, 0 }), guild, world);
        var team = new[] { guild.Roster[0].Agent, guild.Roster[1].Agent, guild.Roster[2].Agent };
        Assert.True(runner.Start(heist, team, ResolutionFixtures.District(world, "pearl"), GameDate.Start).Started);
        var r = Assert.Single(runner.Advance(GameDate.Start.AddDays(heist.DurationDays)));
        Assert.Equal(infamy, r.InfamyChange);
    }
}
