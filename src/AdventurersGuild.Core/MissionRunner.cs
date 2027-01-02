using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>The district a mission is run in: its id and its type (compared with <see cref="MissionDef.DistrictTypes"/>).</summary>
public sealed record MissionDistrict(string Id, string Type);

/// <summary>A mission in progress. <see cref="FinishDate"/> is start plus the duration in game days.</summary>
public sealed record ActiveMission(
    MissionDef Mission, MissionDistrict District, IReadOnlyList<MissionAgent> Team, GameDate StartDate, GameDate FinishDate,
    MissionTarget? Target = null, string? ChosenDistrictId = null);

/// <summary>Result of <see cref="MissionRunner.Start"/>. <see cref="Reason"/> is set exactly when not started.</summary>
public sealed record StartResult(bool Started, string? Reason, ActiveMission? Active);

/// <summary>What happened to one participant. Killed appears only on <see cref="MissionResult.Affected"/>.</summary>
public enum CharacterOutcome { Unharmed, Wounded, Imprisoned, Killed }

/// <summary>
/// One participant's result: outcome, whether a level-up became pending, and the day they are available again (wounded or imprisoned).
/// <see cref="Experience"/> is the participant's share of the mission's points (0 on failure) and <see cref="LevelUps"/> how many levels it gave
/// (one success can give several).
/// </summary>
public sealed record ParticipantResult(
    string CharacterId, string Name, CharacterOutcome Outcome, bool GainedLevelUp, GameDate? AvailableOn,
    decimal Experience = 0m, int LevelUps = 0);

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
    string? HoldingAdded = null, int ControlGained = 0,
    string? TargetGuildId = null, string? DestroyedHolding = null, string? KilledCharacter = null, IReadOnlyList<string>? EliminatedGuildIds = null,
    decimal ExperienceValue = 0m,
    IReadOnlyList<PerkEffect>? PerkEffects = null, int SafehouseBonus = 0,
    IReadOnlyList<IntelGrant>? IntelGrants = null, string? FreedCharacter = null)
{
    /// <summary>The held-district perks that changed this result (chance, failure score, payout, control, XP), in that order; empty when none.</summary>
    public IReadOnlyList<PerkEffect> Perks => PerkEffects ?? Array.Empty<PerkEffect>();

    /// <summary>The intel the mission's effects gave (district and levels actually added), in order; empty when none. Gather Intel's own +1 is not listed here.</summary>
    public IReadOnlyList<IntelGrant> Intel => IntelGrants ?? Array.Empty<IntelGrant>();
}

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
/// Extra characters beyond the team size raise only the success CHANCE; they do not change the reward (or the mission's experience points:
/// they share them, so they dilute each share, owner 2027-01-01).</para>
/// </summary>
public sealed class MissionRunner
{
    readonly MissionSettings _settings;
    readonly Random _rng;
    readonly List<ActiveMission> _active = new();
    readonly List<MissionAgent> _recovering = new();
    readonly Dictionary<string, int> _controlLost = new(StringComparer.Ordinal);
    readonly string? _guildId;

    /// <summary>Id of the Gather Intel mission in the catalogue: a success raises the acting guild's intel in its district (up to the cap, 5).</summary>
    public const string GatherIntelMissionId = "gather_intel";

    /// <summary>Intel a successful Gather Intel mission adds (chosen, owner may change; owner: "increase your Intel level").</summary>
    public const int GatherIntelAmount = 1;

    /// <summary>
    /// The world whose intel and control this runner changes (optional). A successful Gather Intel mission raises the player's
    /// intel in the district by <see cref="GatherIntelAmount"/>; a failed mission's control loss lowers the player's control there.
    /// No other mission changes intel.
    /// </summary>
    public WorldState? World
    {
        get => _world;
        set { _world = value; value?.RegisterRunner(this); }
    }
    WorldState? _world;

    /// <param name="guildId">
    /// The guild this runner runs missions for: the player (the default) or a rival, by guild id. Its gold, roster, holdings and
    /// control are those of that guild; <paramref name="guild"/> must be that guild's <see cref="GuildState"/>. Infamy changes
    /// only for the player. One runner per guild.
    /// </param>
    public MissionRunner(MissionSettings settings, Random rng, GuildState guild, WorldState? world = null, string? guildId = null)
    {
        _guildId = guildId;
        World = world;
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _rng = rng ?? throw new ArgumentNullException(nameof(rng));
        Guild = guild ?? throw new ArgumentNullException(nameof(guild));
        Guild.Dissolved += Discard;
        // A character who leaves the guild for good (killed by an enemy, dropped, removed) leaves any mission they were on.
        Guild.CharacterRemoved += m => RemoveParticipant(m.Agent);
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

    /// <summary>The payout multipliers applied to a mission's reward gold at resolution (<c>game/data/payout_scale.json</c>). Tests may set <see cref="PayoutScaleTable.Neutral"/>.</summary>
    public PayoutScaleTable Payout { get; set; } = PayoutScaleTable.Default;

    /// <summary>
    /// The district perks (<c>game/data/district_perks.json</c>), evaluated at resolution for THIS guild from its current control, never stored.
    /// Tests may set <see cref="DistrictPerkTable.None"/>.
    /// </summary>
    public DistrictPerkTable Perks { get; set; } = DistrictPerkTable.Default;

    /// <summary>The chance perks this guild has right now for <paramref name="mission"/> in <paramref name="district"/> (the mission dialog shows them before Start).</summary>
    public IReadOnlyList<PerkEffect> ChancePerks(MissionDef mission, MissionDistrict district) =>
        Perks.ChanceEffects(World, GuildId, mission.Id, district);

    /// <summary>
    /// The infamy and intel terms this guild has right now for <paramref name="mission"/> in <paramref name="district"/>: null unless the mission
    /// is stealthy (owner 2027-01-02). The guild's OWN infamy and its OWN intel in the district, for the player and a rival alike; read at
    /// resolution, never stored. The mission dialog shows them before Start.
    /// </summary>
    public StealthyTerms? StealthyTerms(MissionDef mission, MissionDistrict district)
    {
        if (!mission.Stealthy) return null;
        int intel = World != null ? World.IntelOf(GuildId ?? World.Player.Id, district.Id) : 0;
        return MissionChance.TermsFor(mission, _settings, Guild.Infamy, intel);
    }

    /// <summary>
    /// The costScale perks this guild has right now for the gold cost of <paramref name="mission"/> (card "Perk engine B"): Establish Storehouse and
    /// Establish Safehouse only; other missions cost what their data says. The mission dialog and the mission list show the scaled price.
    /// </summary>
    public IReadOnlyList<PerkEffect> CostPerks(MissionDef mission) => mission.ProducesHolding switch
    {
        Holding.StorehouseKind => Perks.CostEffects(World, GuildId, CostKinds.EstablishStorehouse),
        Holding.SafehouseKind => Perks.CostEffects(World, GuildId, CostKinds.EstablishSafehouse),
        _ => Array.Empty<PerkEffect>(),
    };

    /// <summary>The gold <see cref="Start"/> charges for <paramref name="mission"/> now: its data cost after the held costScale perks, rounded down.</summary>
    public int CostOf(MissionDef mission) => DistrictPerkTable.ScaleCost(mission.Cost, CostPerks(mission));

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
    /// characters become Busy with the mission id and are in the mission's district from that moment (<see cref="MissionAgent.LocationDistrictId"/>).
    /// </summary>
    public StartResult Start(MissionDef mission, IReadOnlyList<MissionAgent> team, MissionDistrict district, GameDate today,
        MissionTarget? target = null, string? chosenDistrictId = null)
    {
        ArgumentNullException.ThrowIfNull(mission);
        ArgumentNullException.ThrowIfNull(team);
        ArgumentNullException.ThrowIfNull(district);
        if (Guild.IsDissolved) return Refuse("The guild is dissolved");
        if (World?.IsOver == true) return Refuse("The game is over");
        if (!mission.AllowsDistrict(district.Id, district.Type))
            return Refuse($"{mission.Name} cannot be run in a {district.Type} district");
        if (mission.NeedsTarget != null)
        {
            // The target must be one this guild may choose here: it needs the guild's intel in the district to be 5 (MissionTargets), and it is
            // never the guild's own holding or character. No target, an unknown one or an invalid one is refused with a reason.
            if (World == null || GuildId == null) return Refuse($"{mission.Name} needs a target and a world");
            var valid = MissionTargets.Valid(World, GuildId, mission, district.Id);
            if (valid.Count == 0) return Refuse(MissionTargets.NoTargetReason(World, GuildId, district.Id));
            if (target == null) return Refuse($"{mission.Name} needs a target");
            if (!valid.Any(t => t == target))
                return Refuse($"That is not a valid target for {mission.Name} here");
        }
        else if (target != null) return Refuse($"{mission.Name} takes no target");
        if (mission.ProducesHolding != null
            && (OwnHas(mission.ProducesHolding, district.Id)
                || _active.Any(a => a.Mission.ProducesHolding == mission.ProducesHolding && a.District.Id == district.Id)))
            return Refuse(MissionAvailability.AlreadyEstablished);
        if (mission.ProducesHolding != null && World != null && GuildId != null && World.HolderOf(district.Id)?.Id != GuildId)
            return Refuse(MissionAvailability.NeedControlHere);   // owner 2026-12-30: control of the district is needed to establish a holding
        // Bribe Officials and Launder the Evidence: only the guild that holds the district (owner: "Need control to do that").
        if (mission.RequiresHold && World != null && GuildId != null && World.HolderOf(district.Id)?.Id != GuildId)
            return Refuse(MissionAvailability.NeedControlHere);
        // Jailbreak: somebody must be imprisoned.
        if (MissionEffectRules.NeedsPrisoner(mission) && !MissionEffectRules.HasPrisoner(Guild))
            return Refuse(MissionEffectRules.NobodyToFree);
        // Steal Archive Records: the district to give intel in is chosen now (the dialog's picker; the rival planner draws one at random).
        if (MissionEffectRules.NeedsChosenDistrict(mission))
        {
            if (World != null && (chosenDistrictId == null || World.Map.Find(chosenDistrictId) == null)) return Refuse(MissionEffectRules.ChooseADistrict);
        }
        else if (chosenDistrictId != null) return Refuse($"{mission.Name} takes no chosen district");
        if (team.Select(t => t.Id).Distinct(StringComparer.Ordinal).Count() != team.Count)
            return Refuse("A character is assigned twice");
        var report = MissionCoverage.Evaluate(mission, team);
        if (!report.CanStart) return Refuse(string.Join("; ", report.Problems));
        int cost = CostOf(mission);   // the data cost after the costScale perks held at this moment (Warehouse and Potters' Rise halve the Establish costs)
        if (cost > Guild.Gold) return Refuse($"Not enough gold (need {cost})");

        Guild.Pay(cost);   // charged at the start, not refunded on failure (chosen, owner may change)
        var active = new ActiveMission(mission, district, team.ToList(), today, today.AddDays(mission.DurationDays), target, chosenDistrictId);
        foreach (var a in team)
        {
            a.Status = CharacterStatus.Busy(mission.Id);
            a.LocationDistrictId = district.Id;   // owner 2026-12-30: they move to a district when sent on a mission there (at once, no travel time; chosen)
        }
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
        if (Guild.IsDissolved || World?.IsOver == true) return Array.Empty<MissionResult>();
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
            if (Guild.IsDissolved || World?.IsOver == true) break;   // a death emptied the roster, or the game ended: nothing else resolves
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

    /// <summary>
    /// Resolves one finished mission. With a world, everything it does (a destroyed holding, a killed character, the actor's own death)
    /// is settled together at the end, so guilds that fall in the same result fall at the same instant (the player's first), and the
    /// result lists the guilds eliminated.
    /// </summary>
    MissionResult Resolve(ActiveMission m, GameDate today)
    {
        if (World == null) return ResolveCore(m, today);
        var fallenBefore = World.Guilds.Where(g => !g.IsStanding).Select(g => g.Id).ToHashSet(StringComparer.Ordinal);
        MissionResult res;
        using (World.BeginSettle()) res = ResolveCore(m, today);
        var fell = World.Guilds.Where(g => !g.IsStanding && !fallenBefore.Contains(g.Id)).ToList();
        if (fell.Count > 0)
            res = res with
            {
                EliminatedGuildIds = fell.Select(g => g.Id).ToList(),
                Summary = res.Summary + string.Concat(fell.Select(g => $" The {g.Name} guild is eliminated.")),
            };
        // The mission completed: every other guild with intel 2 or more in the district at this moment is told (and everyone is told of a failure).
        if (GuildId is { } actor) World.Notifier.MissionCompleted(actor, res);
        return res;
    }

    /// <summary>
    /// The success effect of a mission with a target (docs/features/mission-resolution.md). Root Out Enemy Holding destroys the holding
    /// (a Headquarters too); Call in Hit kills exactly the chosen character (no roll), wherever they are by then. A target that is already
    /// gone (the holding destroyed by someone else, the character killed or dropped, the guild eliminated) leaves the mission with no effect.
    /// When the target guild is the player's, a loss notice goes to the Events log (<see cref="WorldState.Events"/>).
    /// </summary>
    string? ApplyTargetEffect(ActiveMission m, GameDate today, out string? destroyed, out string? killed)
    {
        destroyed = killed = null;
        if (World == null || m.Mission.NeedsTarget == null || m.Target is not { } t) return null;
        var target = World.FindGuild(t.GuildId);
        if (target == null || !target.IsStanding) return "The target was already gone.";
        if (m.Mission.NeedsTarget == MissionDef.TargetHolding)
        {
            var h = target.Holdings.FirstOrDefault(x => x.Id == t.HoldingId);
            if (h == null) return "The target was already gone.";
            World.DestroyHolding(target.Id, h.Id);
            destroyed = h.Kind;
            if (target.IsPlayer && OwnRecord is { } thief)
                World.Events.Add(new EventEntry(today, $"The {thief.Name} destroyed your {h.Kind} in {DistrictName(m.District.Id)}.", m.District.Id, EventKind.HoldingLost,
                    $"Your {h.Kind} in {DistrictName(m.District.Id)} was destroyed"));
            return $"The {target.Name} guild's {h.Kind} is destroyed.";
        }
        var victim = target.State?.Find(t.CharacterId ?? "");
        if (victim == null) return "The target was already gone.";
        target.State!.RemoveCharacter(victim.Id);
        killed = victim.Name;
        if (target.IsPlayer && OwnRecord is { } killer)
            World.Events.Add(new EventEntry(today, $"The {killer.Name} killed {victim.Name} in {DistrictName(m.District.Id)}.", m.District.Id, EventKind.CharacterLost,
                $"{victim.Name} was killed by {killer.Name}"));
        return $"{victim.Name} of the {target.Name} guild is killed.";
    }

    MissionResult ResolveCore(ActiveMission m, GameDate today)
    {
        var mission = m.Mission;
        // Perks of the districts this guild holds NOW (control read at resolution, not stored): they join the chance as lines of the breakdown.
        var chancePerks = ChancePerks(mission, m.District);
        var perkEffects = new List<PerkEffect>(chancePerks);
        var breakdown = MissionChance.SuccessChance(mission, m.Team, m.District, chancePerks, StealthyTerms(mission, m.District));
        int chance = DebugForcedChance is { } fc ? Math.Clamp(fc, 0, 100) : breakdown.Total;   // DEBUG-ONLY override
        double roll = _rng.NextDouble() * 100;
        bool success = roll < chance;

        int gold = 0, controlLost = 0, controlGained = 0, score = 0, infamy = 0;
        bool safehouse = false;
        int safehouseBonus = 0;
        FailureOutcome? outcome = null;
        MissionAgent? victim = null;
        string? holdingAdded = null, targetEffect = null, destroyedHolding = null, killedCharacter = null, freedCharacter = null;
        var intelGrants = new List<IntelGrant>();
        if (success)
        {
            // Payout by district (card "payout by district"): rewardGold x the district type scale x the control scale, rounded down, for every guild.
            int control = World != null && GuildId is { } payId && World.Map.Find(m.District.Id) != null ? World.ControlOf(payId, m.District.Id) : 0;
            var payoutPerks = Perks.PayoutEffects(World, GuildId, mission.Id, m.District);
            gold = Payout.Apply(mission.RewardGold, mission.Id, m.District.Id, m.District.Type, control, DistrictPerkTable.PayoutFactor(payoutPerks));
            if (mission.RewardGold > 0) perkEffects.AddRange(payoutPerks);
            Guild.AddGold(gold);
            // A successful Gather Intel raises the acting guild's own intel in the district (the player's, or a rival's: rivals no
            // longer know the whole map, owner 2026-12-30).
            if (mission.Id == GatherIntelMissionId && GuildId is { } intelGuild && World?.Map.Find(m.District.Id) != null)
                World.RaiseIntel(intelGuild, m.District.Id, GatherIntelAmount, today);
            if (mission.ProducesHolding is { } kind && World != null && GuildId is { } me && World.Map.Find(m.District.Id) != null
                && !OwnHas(kind, m.District.Id))
            {
                World.AddHolding(me, new Holding(Holding.IdFor(me, kind, m.District.Id), kind, kind, m.District.Id));
                holdingAdded = kind;
            }
            if (mission.ControlGain > 0 && World != null && GuildId is { } gid && World.Map.Find(m.District.Id) != null)
            {
                var controlPerks = Perks.ControlEffects(World, GuildId, mission.Id, m.District);
                controlGained = World.ChangeControl(gid, m.District.Id, DistrictPerkTable.ControlGain(mission.ControlGain, controlPerks));
                perkEffects.AddRange(controlPerks);
            }
            targetEffect = ApplyTargetEffect(m, today, out destroyedHolding, out killedCharacter);
            infamy = ApplyEffects(m, today, intelGrants, out freedCharacter);   // the mission's effects list (card "Unique district missions"): the one place each effect is implemented
        }
        else
        {
            safehouse = OwnHas(Holding.SafehouseKind, m.District.Id);   // only this guild's own Safehouse counts
            score = _rng.Next(101);   // 0 to 100
            if (DebugForcedScore is { } fs) score = Math.Clamp(fs, 0, 100);   // DEBUG-ONLY override
            // The Safehouse adds 20 (owner), or the larger amount of a held safehouseBonus perk for this district; failure score perks add on top; capped at 100.
            var safehousePerk = safehouse ? Perks.SafehouseEffect(World, GuildId, m.District.Id) : null;
            safehouseBonus = safehouse ? (safehousePerk != null ? Math.Max(SafehouseScoreBonus, (int)safehousePerk.Value) : SafehouseScoreBonus) : 0;
            if (safehousePerk != null && safehouseBonus > SafehouseScoreBonus) perkEffects.Add(safehousePerk);
            var failurePerks = Perks.FailureEffects(World, GuildId, m.District);
            perkEffects.AddRange(failurePerks);
            score = Math.Min(100, score + safehouseBonus + DistrictPerkTable.Sum(failurePerks));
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
            if (outcome != FailureOutcome.CleanGetaway)   // every guild has infamy (owner 2026-12-30: "Rivals get wages and infamy"): +1 per failure but Clean Getaway, cap 10
            {
                int before = Guild.Infamy;
                infamy = Guild.ChangeInfamy(InfamyPerFailure) - before;
            }
        }

        DebugForcedChance = null;   // DEBUG-ONLY: the overrides last for one mission
        DebugForcedScore = null;
        var participants = new List<ParticipantResult>();
        ParticipantResult? affected = null;
        // Experience (owner 2027-01-01): on success the mission's points (required items only) are split equally among ALL participants,
        // extras included, each share rounded up to hundredths. A failure gives none.
        int points = ExperienceRules.MissionPoints(mission);
        // xpScale perks (card "Perk engine A", chosen): the points are scaled BEFORE the split, per participant: a character the perk applies to
        // (located in the perk's district, or anywhere) gets points x (1 + percent / 100) split among everyone, rounded up to hundredths.
        // Every participant's location is the mission's district (Start moves them there), so Big Hill's perk applies to missions run in Big Hill.
        decimal baseShare = success ? ExperienceRules.Share(points, m.Team.Count) : 0m;
        var xpSeen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var a in m.Team)
        {
            var before = a.Progress;
            decimal share = baseShare;
            if (success)
            {
                var xpPerks = Perks.XpEffects(World, GuildId, a.LocationDistrictId);
                if (xpPerks.Count > 0)
                {
                    share = ExperienceRules.Share(points, m.Team.Count, DistrictPerkTable.XpFactor(xpPerks));
                    foreach (var x in xpPerks) if (xpSeen.Add(x.DistrictId)) perkEffects.Add(x);
                }
            }
            a.Progress = before.RecordMission(success, share);
            var result = CharacterOutcome.Unharmed;
            GameDate? until = null;
            a.Status = CharacterStatus.Available;
            if (ReferenceEquals(a, victim))
            {
                if (outcome == FailureOutcome.CharacterCaptured)
                {
                    result = CharacterOutcome.Imprisoned;
                    // recoveryScale perks (card "Perk engine B", chosen): the days are scaled WHEN THE STATUS IS SET, by the perks held at that moment.
                    var jail = Perks.RecoveryEffects(World, GuildId, RecoveryStatuses.Imprisoned);
                    perkEffects.AddRange(jail);
                    until = today.AddDays(DistrictPerkTable.ScaleDays(_settings.ImprisonedDays, jail));
                    a.Status = CharacterStatus.Imprisoned(until.Value);
                    _recovering.Add(a);
                }
                else if (outcome == FailureOutcome.CharacterWounded)
                {
                    result = CharacterOutcome.Wounded;
                    var healing = Perks.RecoveryEffects(World, GuildId, RecoveryStatuses.Wounded);
                    perkEffects.AddRange(healing);
                    until = today.AddDays(DistrictPerkTable.ScaleDays(_settings.WoundedDays, healing));
                    a.Status = CharacterStatus.Wounded(until.Value);
                    _recovering.Add(a);
                }
                else
                {
                    result = CharacterOutcome.Killed;
                }
            }
            var pr = new ParticipantResult(a.Id, a.Name, result, a.Progress.PendingLevelUps > before.PendingLevelUps, until,
                share, a.Progress.Level - before.Level);
            if (ReferenceEquals(a, victim)) affected = pr;
            if (result != CharacterOutcome.Killed) participants.Add(pr);
        }

        var summary = Describe(mission, success, gold, outcome, controlLost, affected, holdingAdded, controlGained);
        if (targetEffect != null) summary += " " + targetEffect;
        if (success) summary += EffectSummary(intelGrants, freedCharacter, infamy);
        var res = new MissionResult(mission.Id, mission.Name, m.District.Id, today, success, chance, roll,
            gold, outcome, score, safehouse, controlLost, infamy, affected, participants, summary, holdingAdded, controlGained,
            m.Target?.GuildId, destroyedHolding, killedCharacter, null, success ? points : 0m, perkEffects, safehouseBonus,
            intelGrants.Count > 0 ? intelGrants : null, freedCharacter);
        // The death is applied last, after every other participant is freed: it may dissolve the guild (no characters left),
        // which drops every running mission and recovery (see Discard).
        if (victim != null && outcome == FailureOutcome.CharacterKilled)
        {
            _recovering.Remove(victim);
            Guild.RemoveCharacter(victim.Id);
        }
        return res;
    }

    /// <summary>
    /// The mission's <see cref="MissionDef.Effects"/> on a success, in list order (card "Unique district missions and Bribe Officials"; every kind is
    /// implemented here and nowhere else; the amounts are MOCK data). Gold and control are the mission's own fields, paid above. Returns the infamy
    /// actually changed (negative when lowered). <c>bonusXp</c> is part of <see cref="ExperienceRules.MissionPoints"/>, not applied here.
    /// </summary>
    int ApplyEffects(ActiveMission m, GameDate today, List<IntelGrant> intelGrants, out string? freed)
    {
        freed = null;
        int infamyChange = 0;
        foreach (var e in m.Mission.Effects)
        {
            switch (e.Kind)
            {
                case MissionEffectKinds.IntelHere:
                    GrantIntel(m.District.Id, e.Amount, today, intelGrants);
                    break;
                case MissionEffectKinds.IntelNeighbours:
                    if (World != null && GuildId is { } me)
                    {
                        // Chosen, owner may change: the neighbours still below the intel maximum, drawn at random without repeats (fewer if fewer exist).
                        var pool = World.Map.Neighbours(m.District.Id).Where(n => World.IntelOf(me, n) < World.Settings.IntelMax).ToList();
                        for (int i = 0; i < e.Count && pool.Count > 0; i++)
                        {
                            int k = _rng.Next(pool.Count);
                            GrantIntel(pool[k], e.Amount, today, intelGrants);
                            pool.RemoveAt(k);
                        }
                    }
                    break;
                case MissionEffectKinds.IntelChosen:
                    if (m.ChosenDistrictId != null) GrantIntel(m.ChosenDistrictId, e.Amount, today, intelGrants);
                    break;
                case MissionEffectKinds.FreePrisoner:
                    if (MissionEffectRules.PrisonerToFree(Guild) is { } prisoner)
                    {
                        prisoner.Agent.Status = CharacterStatus.Available;
                        _recovering.Remove(prisoner.Agent);
                        freed = prisoner.Name;
                    }
                    break;
                case MissionEffectKinds.InfamyDelta:
                    {
                        int before = Guild.Infamy;
                        infamyChange += Guild.ChangeInfamy(e.Amount) - before;   // stays within 0 and the maximum
                        break;
                    }
            }
        }
        return infamyChange;
    }

    void GrantIntel(string districtId, int amount, GameDate today, List<IntelGrant> grants)
    {
        if (World == null || GuildId is not { } me || World.Map.Find(districtId) == null) return;
        int before = World.IntelOf(me, districtId);
        int after = World.RaiseIntel(me, districtId, amount, today);
        grants.Add(new IntelGrant(districtId, after - before));
    }

    /// <summary>The sentences the effects add to the summary: intel, a freed prisoner, infamy lowered.</summary>
    string EffectSummary(IReadOnlyList<IntelGrant> intel, string? freed, int infamy)
    {
        var s = new System.Text.StringBuilder();
        foreach (var g in intel.Where(g => g.Amount > 0)) s.Append($" Intel +{g.Amount} in {DistrictName(g.DistrictId)}.");
        if (freed != null) s.Append($" {freed} is freed.");
        if (infamy < 0) s.Append($" Infamy {infamy}.");
        return s.ToString();
    }

    string DistrictName(string districtId) => World?.Map.Find(districtId)?.Name ?? districtId;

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
