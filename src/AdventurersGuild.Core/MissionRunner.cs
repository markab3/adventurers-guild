using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>The district a mission is run in: its id and its type (compared with <see cref="MissionDef.DistrictTypes"/>).</summary>
public sealed record MissionDistrict(string Id, string Type);

/// <summary>A mission in progress. <see cref="FinishDate"/> is start plus the duration in game days.</summary>
public sealed record ActiveMission(
    MissionDef Mission, MissionDistrict District, IReadOnlyList<MissionAgent> Team, GameDate StartDate, GameDate FinishDate);

/// <summary>Result of <see cref="MissionRunner.Start"/>. <see cref="Reason"/> is set exactly when not started.</summary>
public sealed record StartResult(bool Started, string? Reason, ActiveMission? Active);

/// <summary>What happened to one participant.</summary>
public enum CharacterOutcome { Unharmed, Wounded, Imprisoned }

/// <summary>One participant's result: outcome, whether a level-up became pending, and the day they are available again (wounded or imprisoned).</summary>
public sealed record ParticipantResult(
    string CharacterId, string Name, CharacterOutcome Outcome, bool GainedLevelUp, GameDate? AvailableOn);

/// <summary>
/// What a finished mission did, for the UI. <see cref="Failure"/> is the consequence picked on failure (null on
/// success, or when the failure table is empty). <see cref="Summary"/> is display text.
/// </summary>
public sealed record MissionResult(
    string MissionId, string MissionName, string DistrictId, GameDate FinishedOn,
    bool Success, double Chance, double Roll,
    int GoldGained, FailureKind? Failure, int ControlLost,
    IReadOnlyList<ParticipantResult> Participants, string Summary);

/// <summary>
/// Runs missions on the game clock. Driven by <see cref="Advance"/> (called on each <see cref="GameClock.DayAdvanced"/>,
/// or hook it up with <see cref="Attach"/>); it has no timer of its own and reads no wall clock. Randomness comes
/// from the injected <see cref="Random"/>, so a seed makes a run repeatable.
/// <para>Rolls (order matters for determinism): one <c>NextDouble</c> for success (success when roll &lt; chance);
/// on failure one <c>NextDouble</c> for the weighted consequence, and for Wounded or Imprisoned one <c>Next(teamSize)</c>
/// for who. Missions finishing on the same day resolve in the order they were started.</para>
/// <para>EVERY number comes from MOCK data (<see cref="MissionCatalogue"/>); none is a rule. Chosen, owner may
/// change: a failure applies exactly ONE consequence, and a wounded or imprisoned consequence hits ONE random participant.
/// Extra characters beyond the minimum raise only the success CHANCE (MOCK bonus each, capped); they do not change the reward.</para>
/// </summary>
public sealed class MissionRunner
{
    readonly MissionSettings _settings;
    readonly Random _rng;
    readonly List<ActiveMission> _active = new();
    readonly List<MissionAgent> _recovering = new();
    readonly Dictionary<string, int> _controlLost = new(StringComparer.Ordinal);

    /// <summary>Id of the Gather Intel mission in the catalogue: a success raises the player's intel in its district.</summary>
    public const string GatherIntelMissionId = "gather_intel";

    /// <summary>Intel a successful Gather Intel mission adds (chosen, owner may change; owner: "increase your Intel level").</summary>
    public const int GatherIntelAmount = 1;

    /// <summary>
    /// The world whose intel and control this runner changes (optional). A successful Gather Intel mission raises the player's
    /// intel in the district by <see cref="GatherIntelAmount"/>; a failed mission's control loss lowers the player's control there.
    /// No other mission changes intel.
    /// </summary>
    public WorldState? World { get; set; }

    public MissionRunner(MissionSettings settings, Random rng, GuildState guild, WorldState? world = null)
    {
        World = world;
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _rng = rng ?? throw new ArgumentNullException(nameof(rng));
        Guild = guild ?? throw new ArgumentNullException(nameof(guild));
        Guild.Dissolved += Discard;
    }

    /// <summary>
    /// Game over: every running mission and recovery is dropped with no result and no reward, and nothing starts or
    /// advances afterwards (<see cref="Start"/> refuses, <see cref="Advance"/> does nothing). Called when the guild dissolves.
    /// </summary>
    void Discard()
    {
        _active.Clear();
        _recovering.Clear();
    }

    /// <summary>The guild state that owns the gold; mission rewards are credited to it.</summary>
    public GuildState Guild { get; }

    /// <summary>Missions in progress, in start order.</summary>
    public IReadOnlyList<ActiveMission> Active => _active;

    /// <summary>Total control lost in a district through failed missions (0 when none). The caller applies it to its control value.</summary>
    public int ControlLost(string districtId) => _controlLost.TryGetValue(districtId, out var v) ? v : 0;

    /// <summary>Raised when a mission ends with no outcome because its last participant left the guild (see <see cref="RemoveParticipant"/>).</summary>
    public event Action<ActiveMission>? MissionCancelled;

    /// <summary>
    /// A character left the guild (dropped at month end): removes them from any active mission and from recovery tracking.
    /// The mission continues with the remaining participants; when none remain it ends with no outcome and no reward
    /// (chosen, owner may change). Returns the mission affected, or null.
    /// </summary>
    public ActiveMission? RemoveParticipant(MissionAgent agent)
    {
        ArgumentNullException.ThrowIfNull(agent);
        _recovering.Remove(agent);
        int i = _active.FindIndex(m => m.Team.Any(t => t.Id == agent.Id));
        if (i < 0) return null;
        var m = _active[i];
        var team = m.Team.Where(t => t.Id != agent.Id).ToList();
        if (team.Count == 0)
        {
            _active.RemoveAt(i);
            MissionCancelled?.Invoke(m);
            return m;
        }
        var updated = m with { Team = team };
        _active[i] = updated;
        return updated;
    }

    /// <summary>Raised for each mission as it finishes, before <see cref="Advance"/> returns.</summary>
    public event Action<MissionResult>? MissionFinished;

    /// <summary>Success chance for a team size: the mission's MOCK chance plus the MOCK bonus per extra character, capped (never below the mission's own chance).</summary>
    public double ChanceFor(MissionDef mission, int teamSize)
    {
        int extras = Math.Max(0, teamSize - mission.TeamMin);
        double chance = mission.SuccessChance + extras * _settings.ExtraAgentChanceBonus;
        return Math.Clamp(Math.Max(mission.SuccessChance, Math.Min(chance, _settings.MaxSuccessChance)), 0, 1);
    }

    /// <summary>
    /// Registers a character who is already Wounded or Imprisoned (for example at the start of a game) so that
    /// <see cref="Advance"/> frees them on their date. Does nothing for an Available or Busy character or one already tracked.
    /// </summary>
    public void Track(MissionAgent agent)
    {
        ArgumentNullException.ThrowIfNull(agent);
        if (agent.Status.Until == null || _recovering.Contains(agent)) return;
        _recovering.Add(agent);
    }

    /// <summary>Subscribes <see cref="Advance"/> to the clock's DayAdvanced notification.</summary>
    public void Attach(GameClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        clock.DayAdvanced += date => Advance(date);
    }

    /// <summary>
    /// Validates and starts a mission on date <paramref name="today"/>. Checks district type, team size, that everyone
    /// is Available and that every requirement is covered (see <see cref="MissionCoverage"/>). On success the
    /// characters become Busy with the mission id.
    /// </summary>
    public StartResult Start(MissionDef mission, IReadOnlyList<MissionAgent> team, MissionDistrict district, GameDate today)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(team);
        ArgumentNullException.ThrowIfNull(district);
        if (Guild.IsDissolved) return Refuse("The guild is dissolved");
        if (!mission.AllowsDistrictType(district.Type))
            return Refuse($"{mission.Name} cannot be run in a {district.Type} district");
        if (team.Select(t => t.Id).Distinct(StringComparer.Ordinal).Count() != team.Count)
            return Refuse("A character is assigned twice");
        var report = MissionCoverage.Evaluate(mission, team);
        if (!report.CanStart) return Refuse(string.Join("; ", report.Problems));

        var active = new ActiveMission(mission, district, team.ToList(), today, today.AddDays(mission.DurationDays));
        foreach (var a in team) a.Status = CharacterStatus.Busy(mission.Id);
        _active.Add(active);
        return new StartResult(true, null, active);

        static StartResult Refuse(string why) => new(false, why, null);
    }

    /// <summary>
    /// Brings the runner up to <paramref name="today"/>: wounded and imprisoned characters whose date has come become
    /// Available, then every mission whose finish date is on or before today is resolved. Returns the results in order.
    /// </summary>
    public IReadOnlyList<MissionResult> Advance(GameDate today)
    {
        if (Guild.IsDissolved) return Array.Empty<MissionResult>();
        for (int i = _recovering.Count - 1; i >= 0; i--)
        {
            var a = _recovering[i];
            if (a.Status.Until is { } until && until.DaysSinceStart <= today.DaysSinceStart)
            {
                a.Status = CharacterStatus.Available;
                _recovering.RemoveAt(i);
            }
        }

        var results = new List<MissionResult>();
        var due = _active.Where(m => m.FinishDate.DaysSinceStart <= today.DaysSinceStart).ToList();
        foreach (var m in due)
        {
            _active.Remove(m);
            var result = Resolve(m, today);
            results.Add(result);
            MissionFinished?.Invoke(result);
        }
        return results;
    }

    MissionResult Resolve(ActiveMission m, GameDate today)
    {
        var mission = m.Mission;
        double chance = ChanceFor(mission, m.Team.Count);
        double roll = _rng.NextDouble();
        bool success = roll < chance;

        int gold = 0, controlLost = 0;
        FailureKind? failure = null;
        MissionAgent? victim = null;
        if (success)
        {
            gold = mission.RewardGold;
            Guild.AddGold(gold);
            if (mission.Id == GatherIntelMissionId && World?.Map.Find(m.District.Id) != null)
                World.RaiseIntel(m.District.Id, GatherIntelAmount, today);
        }
        else
        {
            failure = PickFailure(mission);
            if (failure == FailureKind.ControlLoss)
            {
                controlLost = _settings.ControlLossAmount;
                _controlLost[m.District.Id] = ControlLost(m.District.Id) + controlLost;
                if (World?.Map.Find(m.District.Id) != null) World.LoseControl(m.District.Id, controlLost);
            }
            else if (failure != null)
            {
                victim = m.Team[_rng.Next(m.Team.Count)];
            }
        }

        var participants = new List<ParticipantResult>();
        foreach (var a in m.Team)
        {
            var before = a.Progress;
            a.Progress = before.RecordMission(success);
            var outcome = CharacterOutcome.Unharmed;
            GameDate? until = null;
            a.Status = CharacterStatus.Available;
            if (ReferenceEquals(a, victim))
            {
                if (failure == FailureKind.Imprisoned)
                {
                    outcome = CharacterOutcome.Imprisoned;
                    until = today.AddDays(_settings.ImprisonedDays);
                    a.Status = CharacterStatus.Imprisoned(until.Value);
                }
                else
                {
                    outcome = CharacterOutcome.Wounded;
                    until = today.AddDays(_settings.WoundedDays);
                    a.Status = CharacterStatus.Wounded(until.Value);
                }
                _recovering.Add(a);
            }
            participants.Add(new ParticipantResult(a.Id, a.Name, outcome, a.Progress.PendingLevelUps > before.PendingLevelUps, until));
        }

        return new MissionResult(mission.Id, mission.Name, m.District.Id, today, success, chance, roll,
            gold, failure, controlLost, participants, Describe(mission, success, gold, failure, controlLost, participants));
    }

    FailureKind? PickFailure(MissionDef mission)
    {
        int total = mission.FailureTable.Sum(f => f.Weight);
        if (total <= 0) return null;
        double pick = _rng.NextDouble() * total;
        double acc = 0;
        foreach (var f in mission.FailureTable)
        {
            if (f.Weight <= 0) continue;
            acc += f.Weight;
            if (pick < acc) return f.Kind;
        }
        return mission.FailureTable.Last(f => f.Weight > 0).Kind;
    }

    static string Describe(MissionDef mission, bool success, int gold, FailureKind? failure, int controlLost, IReadOnlyList<ParticipantResult> who)
    {
        if (success)
            return gold > 0 ? $"{mission.Name} succeeded. The guild gains {gold} gold." : $"{mission.Name} succeeded.";
        string head = $"{mission.Name} failed.";
        var hit = who.FirstOrDefault(p => p.Outcome != CharacterOutcome.Unharmed);
        return failure switch
        {
            FailureKind.ControlLoss => $"{head} The guild loses {controlLost} control in the district.",
            FailureKind.Imprisoned when hit != null => $"{head} {hit.Name} is imprisoned.",
            FailureKind.Wounded when hit != null => $"{head} {hit.Name} is wounded.",
            _ => head,
        };
    }
}
