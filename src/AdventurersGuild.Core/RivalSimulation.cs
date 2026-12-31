using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace AdventurersGuild.Core;

/// <summary>What one headless game plays: the New Game choices that matter, how long, and how the player's guild behaves.</summary>
/// <param name="PlayerGold">The player's gold (the rivals start with the New Game default, 1,240). The idle player never earns or hires, so the default is high enough that wages cannot dissolve the guild within a game: only the rivals can end it.</param>
/// <param name="PlayerBot">SIMULATION ONLY: the planner plays the player's guild too (Domination), and it hires with the rival rule, standing in for a human to measure whether the game can be won.</param>
public sealed record RivalSimOptions(int Seed, int Enemies, int Days, int PlayerGold = 10000, bool PlayerBot = false, int StartingRecruits = 4, string MapId = "tor_caelis");

/// <summary>What one guild did in a headless game (for the simulation tool and the tests; never shown to the player).</summary>
public sealed class GuildSimStats
{
    public string GuildId { get; init; } = "";
    public string Name { get; init; } = "";
    public string? Aim { get; init; }
    public bool IsPlayer { get; init; }
    /// <summary>Days the guild stood: until it was eliminated, else until the game ended.</summary>
    public int DaysAlive { get; internal set; }
    public bool Eliminated { get; internal set; }
    public EliminationCause? Cause { get; internal set; }
    public int HoldingsDestroyed { get; internal set; }
    public int CharactersKilled { get; internal set; }
    /// <summary>Characters this guild lost on its own failed missions (Character Killed).</summary>
    public int KilledOnMissions { get; internal set; }
    public int Hired { get; internal set; }
    public int DroppedForWages { get; internal set; }
    public SortedDictionary<string, int> StartedByKind { get; } = new(StringComparer.Ordinal);
    /// <summary>Highest intel level the guild had in any district, and how many districts it knew at 1+ and at 5 at the end.</summary>
    public int MaxIntel { get; internal set; }
    public int DistrictsKnown { get; internal set; }
    public int DistrictsAtLevel5 { get; internal set; }
    /// <summary>First day the guild had intel 5 in a district, or -1.</summary>
    public int FirstLevel5Day { get; internal set; } = -1;
    public int FinalGold { get; internal set; }
    public int FinalCharacters { get; internal set; }
    public int FinalHoldings { get; internal set; }
    public int FinalDistrictsHeld { get; internal set; }
    public int Infamy { get; internal set; }
    public int Started { get; internal set; }
    /// <summary>Every 90 days: (day, gold, characters, districts held, districts known, districts at intel 5).</summary>
    public List<(int Day, int Gold, int Characters, int Held, int Known, int Level5)> Samples { get; } = new();
}

/// <summary>The outcome of one headless game.</summary>
public sealed record RivalSimResult(RivalSimOptions Options, GameOutcome Outcome, int EndDay, string? WinnerId, EliminationCause? PlayerLossCause,
    IReadOnlyList<GuildSimStats> Guilds, string WorldHash, int RefusedStarts)
{
    public GuildSimStats Player => Guilds.First(g => g.IsPlayer);
    public IEnumerable<GuildSimStats> Rivals => Guilds.Where(g => !g.IsPlayer);
    /// <summary>"Won", "Lost" or "Day N" when nobody had won by the last day.</summary>
    public string EndKind => Outcome == GameOutcome.InProgress ? "Unfinished" : Outcome == GameOutcome.Won ? "PlayerWon" : WinnerId != null ? "RivalWon" : "PlayerLost";
}

/// <summary>
/// A whole game without UI (docs/features/rival-ai.md, tools/RivalSim): a New Game, the clock ticking one game day at a time with the rival planner, the rivals' and
/// the player's month end, the daily snapshots and the win and lose conditions, until the game ends or the last day. Used by the simulation tool and by
/// the long-run tests. The player either does nothing (idle) or is played by the same planner (<see cref="RivalSimOptions.PlayerBot"/>). Deterministic: the
/// same options and content give the same result and the same <see cref="RivalSimResult.WorldHash"/>.
/// </summary>
public static class RivalSimulation
{
    /// <param name="setup">Called once before the first day with the world, the planner and the clock, for a caller that wants to watch the game (events, daily checks).</param>
    public static RivalSimResult Run(NewGameContent content, RivalSimOptions o, MissionCatalogue? catalogue = null, Action<WorldState, RivalPlanner, GameClock>? setup = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(o);
        catalogue ??= MissionCatalogue.Default;
        var income = DistrictIncomeTable.Default;
        var rewards = DistrictRewardTable.Default;
        var game = new NewGameGenerator(new NewGameSettings(o.Enemies, o.MapId, NewGameSettings.DefaultStartingGold, o.StartingRecruits, o.Seed), content).Generate();
        var w = game.World;
        // Every guild starts with the New Game default gold (the rivals as in the real game); the idle player is given extra so wages cannot dissolve the guild.
        if (o.PlayerGold > NewGameSettings.DefaultStartingGold) w.Player.State!.AddGold(o.PlayerGold - NewGameSettings.DefaultStartingGold);
        var clock = new GameClock();
        clock.Time.Set(TimeSpeed.Play);
        w.Attach(clock);
        var state = new GameState(w);
        var planner = new RivalPlanner(w, catalogue, income, new Random(o.Seed ^ 0xA11), o.PlayerBot);
        planner.Attach(clock);
        var rivalMonth = new RivalMonthEnd(w, content.Rivals, content.Pool, rewards, new Random(o.Seed ^ 0xCAFE), planner);
        var monthEnd = new MonthEnd(w.Player.State!, new Random(o.Seed ^ 0xBEE), clock.Date, o.PlayerBot ? planner.RunnerOf(w.Player.Id) : null, w, rewards, income, rivalMonth, HoldingIncomeTable.Default);
        monthEnd.Attach(clock);
        if (o.PlayerBot)
            monthEnd.MonthPaid += r => { if (!w.IsOver) rivalMonth.Hire(w.Player, r.Month, r.Year); };

        setup?.Invoke(w, planner, clock);   // tests and tools subscribe to the planner, the clock or the world before the first day
        var stats = w.Guilds.ToDictionary(g => g.Id, g => new GuildSimStats { GuildId = g.Id, Name = g.Name, Aim = g.Goal?.ToString(), IsPlayer = g.IsPlayer }, StringComparer.Ordinal);
        planner.MissionStarted += s =>
        {
            var st = stats[s.GuildId];
            st.StartedByKind[s.Mission.Id] = st.StartedByKind.GetValueOrDefault(s.Mission.Id) + 1;
            st.Started++;
        };
        planner.MissionFinished += (id, r) =>
        {
            var st = stats[id];
            if (r.DestroyedHolding != null) st.HoldingsDestroyed++;
            if (r.KilledCharacter != null) st.CharactersKilled++;
            if (r.Outcome == FailureOutcome.CharacterKilled) st.KilledOnMissions++;
        };
        rivalMonth.Paid += r => { var st = stats[r.GuildId]; st.Hired += r.Hired.Count; st.DroppedForWages += r.Dropped.Count; };
        w.GuildEliminated += (g, cause) =>
        {
            var st = stats[g.Id];
            st.Eliminated = true;
            st.Cause = cause;
            st.DaysAlive = clock.Date.DaysSinceStart;
        };

        int day = 0;
        for (; day < o.Days && !state.IsOver; day++)
        {
            clock.Tick(1.0);
            if (state.IsOver) { day++; break; }
            if (clock.Date.DaysSinceStart % 90 == 0)
                foreach (var g in w.Guilds)
                    stats[g.Id].Samples.Add((clock.Date.DaysSinceStart, g.Gold, g.Characters.Count, w.Districts.Count(d => w.HolderOf(d.Id)?.Id == g.Id),
                        w.Districts.Count(d => w.IntelOf(g.Id, d.Id) >= 1), w.Districts.Count(d => w.IntelOf(g.Id, d.Id) >= IntelLevel.Everything)));
            foreach (var g in w.Guilds)
            {
                var st = stats[g.Id];
                if (st.FirstLevel5Day >= 0 || !g.IsStanding) continue;
                foreach (var d in w.Districts)
                    if (w.IntelOf(g.Id, d.Id) >= IntelLevel.Everything) { st.FirstLevel5Day = clock.Date.DaysSinceStart; break; }
            }
        }
        int endDay = clock.Date.DaysSinceStart;
        string? winner = null;
        if (state.Outcome == GameOutcome.Won) winner = w.Player.Id;
        else if (state.Outcome == GameOutcome.Lost && w.StandingGuilds.Count() == 1) winner = w.StandingGuilds.First().Id;
        foreach (var g in w.Guilds)
        {
            var st = stats[g.Id];
            if (!st.Eliminated) st.DaysAlive = endDay;
            st.FinalGold = g.Gold;
            st.FinalCharacters = g.Characters.Count;
            st.FinalHoldings = g.Holdings.Count;
            st.FinalDistrictsHeld = w.Districts.Count(d => w.HolderOf(d.Id)?.Id == g.Id);
            st.Infamy = g.Infamy;
            foreach (var d in w.Districts)
            {
                int i = w.IntelOf(g.Id, d.Id);
                if (i > st.MaxIntel) st.MaxIntel = i;
                if (i >= 1) st.DistrictsKnown++;
                if (i >= IntelLevel.Everything) st.DistrictsAtLevel5++;
            }
        }
        return new RivalSimResult(o, state.Outcome, endDay, winner, state.LossCause, w.Guilds.Select(g => stats[g.Id]).ToList(), WorldHash(w, planner), planner.RefusedTotal);
    }

    /// <summary>A hash of everything a run changes: standing, control, gold, infamy, intel, holdings, rosters with status, location and skills, and the missions running.</summary>
    public static string WorldHash(WorldState w, RivalPlanner? planner = null)
    {
        var sb = new StringBuilder();
        foreach (var g in w.Guilds)
        {
            sb.Append(g.Id).Append('|').Append(g.Gold).Append('|').Append(g.Infamy).Append('|').Append(g.Elimination).Append('\n');
            foreach (var h in g.Holdings) sb.Append(h.Id).Append(',');
            sb.Append('\n');
            foreach (var c in g.Characters)
                sb.Append(c.Id).Append(':').Append(c.Agent.Status.Kind).Append(c.Agent.Status.MissionId).Append(c.Agent.Status.Until?.DaysSinceStart).Append('@').Append(c.LocationDistrictId)
                  .Append(':').Append(string.Join(",", c.Agent.Progress.SkillLevels.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Key + k.Value))).Append('\n');
            foreach (var d in w.Districts) sb.Append(w.ControlOf(g.Id, d.Id)).Append('/').Append(w.IntelOf(g.Id, d.Id)).Append(',');
            sb.Append('\n');
            if (planner?.RunnerOf(g.Id) is { } r)
                foreach (var m in r.Active)
                    sb.Append(m.Mission.Id).Append('@').Append(m.District.Id).Append(m.FinishDate.DaysSinceStart).Append(string.Join("+", m.Team.Select(t => t.Id))).Append('\n');
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
    }
}
