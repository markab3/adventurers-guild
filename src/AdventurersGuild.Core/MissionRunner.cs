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

/// <summary>What happened to one participant. Killed appears only on <see cref="MissionResult.Affected"/>.</summary>
public enum CharacterOutcome { Unharmed, Wounded, Imprisoned, Killed }

/// <summary>One participant's result: outcome, whether a level-up became pending, and the day they are available again (wounded or imprisoned).</summary>
public sealed record ParticipantResult(
    string CharacterId, string Name, CharacterOutcome Outcome, bool GainedLevelUp, GameDate? AvailableOn);

/// <summary>
/// What a finished mission did, for the UI. <see cref="Chance"/> is the success percentage used (0 to 100) and <see cref="Roll"/>
/// the roll against it (0 up to 100; success when below the chance). On failure <see cref="Outcome"/> is the band outcome,
/// <see cref="Score"/> the score used (after the Safehouse bonus, capped at 100) and <see cref="SafehouseApplied"/> says whether the
/// bonus was added. <see cref="Affected"/> is the one character hit by Captured, Wounded or Killed; a killed character is not in
/// <see cref="Participants"/> (they left the roster). <see cref="InfamyChange"/> is the infamy actually added (0 or 1).
/// <see cref="Summary"/> is display text.
/// </summary>
public sealed record MissionResult(
    string MissionId, string MissionName, string DistrictId, GameDate FinishedOn,
    bool Success, int Chance, double Roll,
    int GoldGained, FailureOutcome? Outcome, int Score, bool SafehouseApplied, int ControlLost, int InfamyChange,
    ParticipantResult? Affected, IReadOnlyList<ParticipantResult> Participants, string Summary,
    string? HoldingAdded = null, int ControlGained = 0);

/// <summary>
/// Runs missions on the game clock. Driven by <see cref="Advance"/> (called on each <see cref="GameClock.DayAdvanced"/>,
/// or hook it up with <see cref="Attach"/>); it has no timer of its own and reads no wall clock. Randomness comes
/// from the injected <see cref="Random"/>, so a seed makes a run repeatable.
/// <para>Rolls (order matters for determinism): one <c>NextDouble</c> for success (the roll is times 100; success when below the
/// <see cref="MissionChance"/>); on failure one <c>Next(101)</c> for the score (0 to 100, plus 20 capped at 100 with a Safehouse in
/// the district), and for Captured, Wounded or Killed one <c>Next(teamSize)</c> for who. Missions finishing on the same day
/// resolve in the order they were started.</para>
/// <para>EVERY number that is not owner-stated comes from MOCK data (<see cref="MissionCatalogue"/>). Chosen, owner may
/// change: a failure applies exactly ONE outcome, and a Captured, Wounded or Killed outcome hits ONE random participant.
/// Extra characters beyond the team size raise only the success CHANCE; they do not change the reward.</para>
/// </summary>
public sealed class MissionRunner
{
    readonly MissionSettings _settings;
    readonly Random _rng;
    readonly List<ActiveMission> _active = new();
    readonly List<MissionAgent> _recovering = new();
    readonly Dictionary<string, int> _controlLost = new(StringComparer.Ordinal);
    readonly string? _guildId;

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

    /// <param name="guildId">
    /// The guild this runner runs missions for: the player (the default) or a rival, by guild id. Its gold, roster, holdings and
    /// control are those of that guild; <paramref name="guild"/> must be that guild's <see cref="GuildState"/>. Infamy changes
    /// only for the player. One runner per guild.
    /// </param>
    public MissionRunner(MissionSettings settings, Random rng, GuildState guild, WorldState? world = null, string? guildId = null)
    {
        World = world;
        _guildId = guildId;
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

    /// <summary>Score added to the failure roll when the player has a Safehouse in the district (owner 2026-12-30: "adds 20%").</summary>
    public const int SafehouseScoreBonus = 20;

    /// <summary>Infamy a failed mission adds unless the outcome is Clean Getaway (owner 2026-12-30: "add 1 to infamy"; once per mission is chosen).</summary>
    public const int InfamyPerFailure = 1;

    /// <summary>The id of the guild this runner plays for: the one given at construction, else the player's; null without a world and an id.</summary>
    public string? GuildId => _guildId ?? World?.Player.Id;

    /// <summary>This runner's guild record in <see cref="World"/>, or null when there is no world.</summary>
    GuildRecord? OwnRecord => World?.FindGuild(GuildId);

    /// <summary>True unless this runner plays for a known rival: infamy is the player's (owner: "your organization").</summary>
    bool IsPlayerGuild => OwnRecord is not { IsPlayer: false };

    /// <summary>True when THIS guild has the holding in the district (a rival's holdings never count for anyone else).</summary>
    bool OwnHas(string kind, string districtId) => OwnRecord?.HasHolding(kind, districtId) == true;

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
        if (!mission.AllowsDistrict(district.Id, district.Type))
            return Refuse($"{mission.Name} cannot be run in a {district.Type} district");
        if (mission.ProducesHolding != null
            && (OwnHas(mission.ProducesHolding, district.Id)
                || _active.Any(a => a.Mission.ProducesHolding == mission.ProducesHolding && a.District.Id == district.Id)))
            return Refuse(MissionAvailability.AlreadyEstablished);
        if (team.Select(t => t.Id).Distinct(StringComparer.Ordinal).Count() != team.Count)
            return Refuse("A character is assigned twice");
        var report = MissionCoverage.Evaluate(mission, team);
        if (!report.CanStart) return Refuse(string.Join("; ", report.Problems));
        if (mission.Cost > Guild.Gold) return Refuse($"Not enough gold (need {mission.Cost})");

        Guild.Pay(mission.Cost);   // charged at the start, not refunded on failure (chosen, owner may change)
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
            if (Guild.IsDissolved) break;   // a death emptied the roster: nothing else resolves
            _active.Remove(m);
            var result = Resolve(m, today);
            results.Add(result);
            MissionFinished?.Invoke(result);
        }
        return results;
    }

    // ---- DEBUG-ONLY (REMOVE): forced rolls so every outcome can be tried on a phone (card "Mission rules in the UI") ----
    /// <summary>DEBUG-ONLY (REMOVE): when set (0 to 100), the next mission to resolve uses this success chance instead of the formula. Cleared after that mission.</summary>
    public int? DebugForcedChance { get; set; }

    /// <summary>DEBUG-ONLY (REMOVE): when set (0 to 100), the next failing mission uses this as the rolled score (before the Safehouse bonus). Cleared after the next mission resolves.</summary>
    public int? DebugForcedScore { get; set; }
    // ---- END DEBUG-ONLY ----

    MissionResult Resolve(ActiveMission m, GameDate today)
    {
        var mission = m.Mission;
        var breakdown = MissionChance.SuccessChance(mission, m.Team, m.District);
        int chance = DebugForcedChance is { } fc ? Math.Clamp(fc, 0, 100) : breakdown.Total;   // DEBUG-ONLY override
        double roll = _rng.NextDouble() * 100;
        bool success = roll < chance;

        int gold = 0, controlLost = 0, controlGained = 0, score = 0, infamy = 0;
        bool safehouse = false;
        FailureOutcome? outcome = null;
        MissionAgent? victim = null;
        string? holdingAdded = null;
        if (success)
        {
            gold = mission.RewardGold;
            Guild.AddGold(gold);
            // Intel is the player's; a rival knows the whole map (chosen), so its Gather Intel changes nothing.
            if (mission.Id == GatherIntelMissionId && IsPlayerGuild && World?.Map.Find(m.District.Id) != null)
                World.RaiseIntel(m.District.Id, GatherIntelAmount, today);
            if (mission.ProducesHolding is { } kind && World != null && GuildId is { } me && World.Map.Find(m.District.Id) != null
                && !OwnHas(kind, m.District.Id))
            {
                World.AddHolding(me, new Holding(Holding.IdFor(me, kind, m.District.Id), kind, kind, m.District.Id));
                holdingAdded = kind;
            }
            if (mission.ControlGain > 0 && World != null && GuildId is { } gid && World.Map.Find(m.District.Id) != null)
                controlGained = World.ChangeControl(gid, m.District.Id, mission.ControlGain);
        }
        else
        {
            safehouse = OwnHas(Holding.SafehouseKind, m.District.Id);   // only this guild's own Safehouse counts
            score = _rng.Next(101);   // 0 to 100
            if (DebugForcedScore is { } fs) score = Math.Clamp(fs, 0, 100);   // DEBUG-ONLY override
            if (safehouse) score = Math.Min(100, score + SafehouseScoreBonus);
            outcome = mission.OutcomeFor(score);
            if (outcome == FailureOutcome.FightBrokeOut)
            {
                controlLost = _settings.ControlLossAmount;
                _controlLost[m.District.Id] = ControlLost(m.District.Id) + controlLost;
                if (World != null && GuildId is { } lid && World.Map.Find(m.District.Id) != null)
                    World.ChangeControl(lid, m.District.Id, -controlLost);
            }
            else if (outcome is FailureOutcome.CharacterCaptured or FailureOutcome.CharacterWounded or FailureOutcome.CharacterKilled)
            {
                victim = m.Team[_rng.Next(m.Team.Count)];
            }
            if (outcome != FailureOutcome.CleanGetaway && IsPlayerGuild)   // rivals have no infamy
            {
                int before = Guild.Infamy;
                infamy = Guild.ChangeInfamy(InfamyPerFailure) - before;
            }
        }

        DebugForcedChance = null;   // DEBUG-ONLY: the overrides last for one mission
        DebugForcedScore = null;
        var participants = new List<ParticipantResult>();
        ParticipantResult? affected = null;
        foreach (var a in m.Team)
        {
            var before = a.Progress;
            a.Progress = before.RecordMission(success);
            var result = CharacterOutcome.Unharmed;
            GameDate? until = null;
            a.Status = CharacterStatus.Available;
            if (ReferenceEquals(a, victim))
            {
                if (outcome == FailureOutcome.CharacterCaptured)
                {
                    result = CharacterOutcome.Imprisoned;
                    until = today.AddDays(_settings.ImprisonedDays);
                    a.Status = CharacterStatus.Imprisoned(until.Value);
                    _recovering.Add(a);
                }
                else if (outcome == FailureOutcome.CharacterWounded)
                {
                    result = CharacterOutcome.Wounded;
                    until = today.AddDays(_settings.WoundedDays);
                    a.Status = CharacterStatus.Wounded(until.Value);
                    _recovering.Add(a);
                }
                else
                {
                    result = CharacterOutcome.Killed;
                }
            }
            var pr = new ParticipantResult(a.Id, a.Name, result, a.Progress.PendingLevelUps > before.PendingLevelUps, until);
            if (ReferenceEquals(a, victim)) affected = pr;
            if (result != CharacterOutcome.Killed) participants.Add(pr);
        }

        var summary = Describe(mission, success, gold, outcome, controlLost, affected, holdingAdded, controlGained);
        var res = new MissionResult(mission.Id, mission.Name, m.District.Id, today, success, chance, roll,
            gold, outcome, score, safehouse, controlLost, infamy, affected, participants, summary, holdingAdded, controlGained);
        // The death is applied last, after every other participant is freed: it may dissolve the guild (no characters left),
        // which drops every running mission and recovery (see Discard).
        if (victim != null && outcome == FailureOutcome.CharacterKilled)
        {
            _recovering.Remove(victim);
            Guild.RemoveCharacter(victim.Id);
        }
        return res;
    }

    static string Describe(MissionDef mission, bool success, int gold, FailureOutcome? outcome, int controlLost, ParticipantResult? who, string? holding, int controlGained = 0)
    {
        if (success)
        {
            string s = gold > 0 ? $"{mission.Name} succeeded. The guild gains {gold} gold." : $"{mission.Name} succeeded.";
            if (controlGained > 0) s += $" The guild gains {controlGained} control in the district.";
            return holding != null ? $"{s} A {holding} is established." : s;
        }
        string head = $"{mission.Name} failed.";
        return outcome switch
        {
            FailureOutcome.CleanGetaway => $"{head} A clean getaway: nothing is lost.",
            FailureOutcome.CloseCall => $"{head} A close call: the team got away.",
            FailureOutcome.FightBrokeOut => $"{head} A fight broke out. The guild loses {controlLost} control in the district.",
            FailureOutcome.CharacterCaptured when who != null => $"{head} {who.Name} is captured and imprisoned.",
            FailureOutcome.CharacterWounded when who != null => $"{head} {who.Name} is wounded.",
            FailureOutcome.CharacterKilled when who != null => $"{head} {who.Name} was killed.",
            _ => head,
        };
    }
}
