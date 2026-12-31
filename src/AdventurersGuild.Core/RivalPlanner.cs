using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>The strategy a rival plays. Only <see cref="Income"/> exists.</summary>
public enum RivalStrategy { Income }

/// <summary>A mission a rival started (for tests and the simulation tool; never shown to the player).</summary>
public sealed record RivalMissionStarted(string GuildId, MissionDef Mission, string DistrictId, IReadOnlyList<string> TeamIds, GameDate On, bool ControlMission);

/// <summary>
/// The computer player (card "Computer player", docs/features/rival-ai.md). Once per game day each non-eliminated rival guild, in
/// world guild order, looks at its Available characters and starts missions with them so that none stays idle when anything legal
/// can be started. It uses the SAME rules as the player: the same <see cref="MissionRunner"/> (one per rival, own gold, roster and
/// holdings), the same coverage, district availability, <c>minControl</c> locks, costs, team size (<see cref="MissionDef.TeamMin"/>
/// up to <see cref="MissionDef.TeamMax"/>), durations, chances and failure outcomes.
/// <para><b>Strategy (chosen, owner may change).</b> Only the INCOME strategy exists: "computer player attempts to control
/// territories for the maximum income" (owner 2026-12-30). A rival whose goal is Territory, Domination or Influence also plays it
/// (PLACEHOLDER until those goals are designed; see <see cref="StrategyFor"/>). The goal is read only here and in tests/debug.</para>
/// <para><b>Algorithm per rival per day</b> (nothing happens when no character is Available, the usual case):
/// (1) rank every district the rival does not hold, other than another guild's headquarters, by monthly income divided by the control
/// still needed to hold it (threshold minus own control, at least 1), districts with no income left out, ties broken by the seeded
/// Random; (2) walk that ranking and give control-raising missions (<see cref="MissionDef.ControlGain"/> above 0: Bribe Guards, Patrol,
/// Blackmail, Assassinate Official, whichever are unlocked, allowed in the district and coverable, biggest gain first) to the best
/// district, while the gain already under way plus planned there is below the control still needed; (3) every character still idle gets
/// any other legal mission (filler: gold reward first), in a random allowed district, preferring the target district; (4) only a
/// character who can start nothing is added as an extra to a mission planned the same day that has room. Rivals know the whole map
/// (intel is treated as maxed), have no infamy, and never start Establish missions in this version.</para>
/// <para>Randomness: ONE injected <see cref="Random"/> is shared by the planner and the rivals' runners, consumed in a fixed order, so a
/// world with the same seed and the same player actions plays out identically. Cost: on a day where no rival character is Available the
/// work is one pass over the rosters; the planning allocates only when something starts.</para>
/// <para>Hook: <see cref="Attach"/> subscribes to <see cref="GameClock.DayAdvanced"/>. The clock raises it once per game day, in
/// order; one <see cref="GameClock.Tick"/> accepts at most <see cref="GameClock.MaxTickRealSeconds"/> real seconds, so at 2x it runs at most
/// 2 game days of rival planning.</para>
/// </summary>
public sealed class RivalPlanner
{
    readonly WorldState _world;
    readonly MissionCatalogue _catalogue;
    readonly DistrictIncomeTable _income;
    readonly Random _rng;
    readonly List<Rival> _rivals = new();

    // Reusable buffers: planning allocates nothing on a day when no character is available.
    readonly List<MissionAgent> _avail = new();
    readonly List<MissionAgent> _team = new();
    readonly List<Plan> _plans = new();
    readonly List<Candidate> _targets = new();

    // Every (mission, district) pair the mission's district rules allow, computed once: the catalogue and the map never change.
    readonly List<MissionDef> _controlMissions = new();    // ControlGain > 0, biggest gain first, then smaller teams, then catalogue order
    readonly List<MissionDef> _fillerMissions = new();     // everything else usable, gold reward first, then catalogue order
    readonly Dictionary<string, List<District>> _allowed = new(StringComparer.Ordinal);   // mission id -> districts that allow it

    sealed class Rival
    {
        public Rival(GuildRecord guild, MissionRunner runner) { Guild = guild; Runner = runner; }
        public GuildRecord Guild { get; }
        public MissionRunner Runner { get; }
        public int Started, Refused;
    }

    sealed record Plan(MissionDef Mission, District District, List<MissionAgent> Team, bool Control);
    /// <param name="Contested">Another rival already runs a control mission there. Contested districts rank after all others: under the
    /// zero-sum contest, rivals pushing the same district only take control from each other and none reaches the threshold (found with the
    /// simulation tool). Chosen, owner may change.</param>
    readonly record struct Candidate(District District, int Income, int Need, int Tie, bool Contested);

    /// <summary>Raised for each mission a rival starts. For tests and tools only: rival activity is never reported to the player.</summary>
    public event Action<RivalMissionStarted>? MissionStarted;

    /// <summary>Raised for each mission a rival finishes, with the rival's guild id. For tests and tools only.</summary>
    public event Action<string, MissionResult>? MissionFinished;

    /// <param name="rng">The seeded Random for every rival decision and every rival mission roll (shared; fixed order).</param>
    public RivalPlanner(WorldState world, MissionCatalogue catalogue, DistrictIncomeTable income, Random rng)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
        _income = income ?? throw new ArgumentNullException(nameof(income));
        _rng = rng ?? throw new ArgumentNullException(nameof(rng));
        foreach (var g in world.Guilds)
        {
            if (g.IsPlayer || g.State == null) continue;
            var runner = new MissionRunner(catalogue.Settings, rng, g.State, world, g.Id);
            string id = g.Id;
            runner.MissionFinished += r => MissionFinished?.Invoke(id, r);
            _rivals.Add(new Rival(g, runner));
        }
        int order = 0;
        var ranked = new List<(MissionDef m, int order)>();
        foreach (var m in catalogue.Missions)
        {
            // Establish missions are not started by rivals in this version (docs/features/rival-ai.md); locked missions never.
            // Missions that need a target (Root Out Enemy Holding, Call in Hit) are not planned yet: the Domination strategy is a later card
            // (they need intel 5 in the district and a target in the guild's IntelView, see IntelFor).
            if (m.ProducesHolding != null || m.LockedReason != null || m.NeedsTarget != null) continue;
            var districts = world.Districts.Where(d => m.AllowsDistrict(d.Id, d.DistrictType)).ToList();
            if (districts.Count == 0) continue;
            _allowed[m.Id] = districts;
            ranked.Add((m, order++));
        }
        _controlMissions.AddRange(ranked.Where(x => x.m.ControlGain > 0)
            .OrderByDescending(x => x.m.ControlGain).ThenBy(x => x.m.TeamMin).ThenBy(x => x.order).Select(x => x.m));
        _fillerMissions.AddRange(ranked.Where(x => x.m.ControlGain == 0)
            .OrderByDescending(x => x.m.RewardGold).ThenBy(x => x.order).Select(x => x.m));
    }

    /// <summary>The strategy a goal plays. EVERY goal plays Income for now (placeholder, owner: "Just implement income for now").</summary>
    public static RivalStrategy StrategyFor(RivalGoal? goal) => RivalStrategy.Income;

    /// <summary>
    /// Hook for the planner: what the guild knows of the district at ITS OWN intel level there (<see cref="WorldState.IntelViewOf"/>): the controlling guild
    /// from level 1, notices from level 2 and, at level 5 only, the other guilds' holdings, characters and running missions. A rival sees the player's
    /// holdings and characters only where its own intel is 5. The current plan does not read it yet (Root Out and Call in Hit are not planned, the Domination
    /// strategy is a later card); the later planner card builds on it.
    /// </summary>
    public IntelView IntelFor(string guildId, string districtId) => _world.IntelViewOf(guildId, districtId);

    /// <summary>
    /// Hook for the planner: the rival operation notices and failure messages the rival has received, oldest first, at most
    /// <see cref="RivalOperationNotifier.FeedCapacity"/> (an information feed, never shown to the player).
    /// </summary>
    public IReadOnlyList<RivalOperationEvent> NoticesFor(string guildId) => _world.Notifier.FeedOf(guildId);

    /// <summary>The runner of a rival (null for the player or an unknown id).</summary>
    public MissionRunner? RunnerOf(string guildId) => _rivals.FirstOrDefault(r => r.Guild.Id == guildId)?.Runner;

    /// <summary>Missions a rival started so far.</summary>
    public int StartedBy(string guildId) => _rivals.FirstOrDefault(r => r.Guild.Id == guildId)?.Started ?? 0;

    /// <summary>Starts the planner refused although planning said they were legal (always 0; a test asserts it).</summary>
    public int RefusedTotal => _rivals.Sum(r => r.Refused);

    /// <summary>
    /// When false the rivals start no new missions (DEBUG panel toggle, default true); missions already running still finish and
    /// recoveries still happen, so switching it back on resumes a consistent world. Income is still paid to holders at month end.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Game days handled by <see cref="OnDayAdvanced"/> and the wall time they took (runner advance plus planning), in ticks of <see cref="System.Diagnostics.Stopwatch"/>. For measurement only; no decision reads them.</summary>
    public long DaysHandled { get; private set; }
    public long TotalElapsedTicks { get; private set; }
    public long MaxDayElapsedTicks { get; private set; }

    /// <summary>Mean cost of one handled game day, in microseconds (0 before the first day).</summary>
    public double MeanDayMicroseconds => DaysHandled == 0 ? 0 : TotalElapsedTicks * 1e6 / System.Diagnostics.Stopwatch.Frequency / DaysHandled;

    /// <summary>Cost of the most expensive handled game day so far, in microseconds.</summary>
    public double MaxDayMicroseconds => MaxDayElapsedTicks * 1e6 / System.Diagnostics.Stopwatch.Frequency;

    /// <summary>Subscribes <see cref="OnDayAdvanced"/> to the clock.</summary>
    public void Attach(GameClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        clock.DayAdvanced += OnDayAdvanced;
    }

    /// <summary>
    /// One game day: first every rival runner is brought up to <paramref name="today"/> (recoveries, finished missions resolve through
    /// the shared runner and resolution), then every non-eliminated rival plans, in world guild order.
    /// </summary>
    public void OnDayAdvanced(GameDate today)
    {
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        if (_world.IsOver) { _queue.Clear(); return; }   // the game ended: the rivals do nothing more
        if (_queue.Count > 0) RunQueued(long.MaxValue);   // a second day arrived before the pump finished the first: finish it now, in order
        foreach (var r in _rivals) r.Runner.Advance(today);
        if (Enabled)
        {
            if (SpreadPlanning)
            {
                foreach (var r in _rivals)
                    if (!r.Guild.IsEliminated && !r.Guild.State!.IsDissolved) _queue.Enqueue((r, today));
            }
            else
                foreach (var r in _rivals)
                {
                    if (r.Guild.IsEliminated || r.Guild.State!.IsDissolved) continue;
                    PlanDay(r, today);
                }
        }
        Account(System.Diagnostics.Stopwatch.GetTimestamp() - start);
    }

    void Account(long took)
    {
        DaysHandled++;
        TotalElapsedTicks += took;
        if (took > MaxDayElapsedTicks) MaxDayElapsedTicks = took;
    }

    // ---- spreading the work over frames ----

    readonly Queue<(Rival rival, GameDate day)> _queue = new();

    /// <summary>
    /// When true (the game sets it), <see cref="OnDayAdvanced"/> brings the rivals' runners up to the day at once (cheap) but only QUEUES
    /// each rival's planning for the day; <see cref="Pump"/> runs the queue within a time budget per frame. Results do not change: the
    /// queue is worked in the same order with the same Random, a day's planning always finishes before the next day's runners advance
    /// (a second day arriving first drains the queue), and planning reads nothing that other handlers change meanwhile (non-Establish
    /// missions cost nothing, so the month-end gold does not matter). A test compares both modes over 365 days. Default false: tests and
    /// tools plan inside the clock event.
    /// </summary>
    public bool SpreadPlanning { get; set; }

    /// <summary>Rival plannings for a day that are still queued (0 unless <see cref="SpreadPlanning"/>). The game does not tick the clock while this is above 0.</summary>
    public int PendingPlans => _queue.Count;

    /// <summary>Plans queued by <see cref="OnDayAdvanced"/> until about <paramref name="budgetMicroseconds"/> of wall time is used (a rival's plan is never cut in half, so at least one runs). Returns how many ran.</summary>
    public int Pump(double budgetMicroseconds) => Timed((long)(budgetMicroseconds * System.Diagnostics.Stopwatch.Frequency / 1e6));

    /// <summary>Runs everything queued now.</summary>
    public int Drain() => Timed(long.MaxValue);

    int Timed(long budgetTicks)
    {
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        int ran = RunQueued(budgetTicks);
        if (ran > 0) TotalElapsedTicks += System.Diagnostics.Stopwatch.GetTimestamp() - start;
        return ran;
    }

    int RunQueued(long budgetTicks)
    {
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        int ran = 0;
        while (_queue.Count > 0)
        {
            if (_world.IsOver) { _queue.Clear(); break; }
            var (rival, day) = _queue.Dequeue();
            ran++;
            if (!rival.Guild.IsEliminated && !rival.Guild.State!.IsDissolved) PlanDay(rival, day);
            if (budgetTicks != long.MaxValue && System.Diagnostics.Stopwatch.GetTimestamp() - start >= budgetTicks) break;
        }
        long took = System.Diagnostics.Stopwatch.GetTimestamp() - start;
        if (ran > 0 && took > MaxPumpElapsedTicks) MaxPumpElapsedTicks = took;
        return ran;
    }

    /// <summary>Cost of the most expensive run of queued plans so far (one <see cref="Pump"/> or <see cref="Drain"/> call, or the drain of a late day), in microseconds: the per-frame planner cost in spread mode.</summary>
    public double MaxPumpMicroseconds => MaxPumpElapsedTicks * 1e6 / System.Diagnostics.Stopwatch.Frequency;
    public long MaxPumpElapsedTicks { get; private set; }

    // ---- planning ----

    void PlanDay(Rival r, GameDate today)
    {
        var guild = r.Guild;
        _avail.Clear();
        var roster = guild.Characters;
        for (int i = 0; i < roster.Count; i++)
            if (roster[i].Agent.Status.IsAvailable) _avail.Add(roster[i].Agent);
        if (_avail.Count == 0) return;

        _plans.Clear();
        int gold = guild.Gold;
        int threshold = _world.Settings.ControlThreshold;

        // 1. Targets: districts not held, ranked by income / control still needed.
        BuildTargets(guild, threshold);

        // 2. Control missions in the best districts first.
        District? best = _targets.Count > 0 ? _targets[0].District : null;
        foreach (var t in _targets)
        {
            if (_avail.Count == 0) break;
            int need = t.Need;
            int committed = CommittedGain(r, t.District.Id);
            int own = _world.ControlOf(guild.Id, t.District.Id);
            foreach (var m in _controlMissions)
            {
                while (_avail.Count > 0 && committed < need && Allowed(m, t.District) && Unlocked(m, own)
                       && m.Cost <= gold && FormTeam(m))
                {
                    _plans.Add(new Plan(m, t.District, new List<MissionAgent>(_team), true));
                    foreach (var a in _team) _avail.Remove(a);
                    gold -= m.Cost;
                    committed += m.ControlGain;
                }
                if (_avail.Count == 0 || committed >= need) break;
            }
        }

        // 3. Anyone still idle gets any other legal mission (filler), so no character is idle while something can be started.
        while (_avail.Count > 0)
        {
            Plan? filler = null;
            foreach (var m in _fillerMissions)
            {
                if (m.Cost > gold || !FormTeam(m)) continue;
                var district = PickDistrict(guild, m, best);
                if (district == null) continue;
                filler = new Plan(m, district, new List<MissionAgent>(_team), false);
                break;
            }
            // Control missions are also fine as filler anywhere (they still help later) when nothing else fits.
            if (filler == null)
            {
                foreach (var m in _controlMissions)
                {
                    if (m.Cost > gold || !FormTeam(m)) continue;
                    var district = PickDistrict(guild, m, null);
                    if (district == null) continue;
                    filler = new Plan(m, district, new List<MissionAgent>(_team), true);
                    break;
                }
            }
            if (filler == null) break;
            _plans.Add(filler);
            foreach (var a in filler.Team) _avail.Remove(a);
            gold -= filler.Mission.Cost;
        }

        // 4. Characters who can start nothing are added as extras (raising the chance) where a planned mission has room.
        // One extra per mission in turn (control missions came first), so the help is spread rather than piled on one team.
        bool added = true;
        while (_avail.Count > 0 && added)
        {
            added = false;
            for (int i = 0; i < _plans.Count && _avail.Count > 0; i++)
            {
                var p = _plans[i];
                if (p.Team.Count >= p.Mission.TeamMax) continue;
                p.Team.Add(_avail[0]);
                _avail.RemoveAt(0);
                added = true;
            }
        }

        // 5. Start everything through the shared runner.
        foreach (var p in _plans)
        {
            var result = r.Runner.Start(p.Mission, p.Team, new MissionDistrict(p.District.Id, p.District.DistrictType), today);
            if (!result.Started) { r.Refused++; continue; }
            r.Started++;
            MissionStarted?.Invoke(new RivalMissionStarted(guild.Id, p.Mission, p.District.Id, p.Team.Select(a => a.Id).ToList(), today, p.Control));
        }
    }

    /// <summary>Fills <see cref="_targets"/> with the rival's candidate districts, best score first (ties in seeded random order).</summary>
    void BuildTargets(GuildRecord guild, int threshold)
    {
        _targets.Clear();
        foreach (var d in _world.Districts)
        {
            int gold = _income.For(d);
            if (gold <= 0) continue;
            if (_world.HolderOf(d.Id)?.Id == guild.Id) continue;
            if (IsOtherHeadquarters(guild, d.Id)) continue;
            int need = Math.Max(1, threshold - _world.ControlOf(guild.Id, d.Id));
            _targets.Add(new Candidate(d, gold, need, _rng.Next(), OtherRivalRunsControlMission(guild, d.Id)));
        }
        // Not contested first (see Candidate.Contested), then income / need descending (exact, by cross-multiplication), then the random tie-break.
        _targets.Sort((a, b) =>
        {
            if (a.Contested != b.Contested) return a.Contested ? 1 : -1;
            long l = (long)a.Income * b.Need, rr = (long)b.Income * a.Need;
            int c = rr.CompareTo(l);
            return c != 0 ? c : a.Tie.CompareTo(b.Tie);
        });
    }

    /// <summary>True when another rival has a control-raising mission running in the district (rivals see each other's work; chosen).</summary>
    bool OtherRivalRunsControlMission(GuildRecord guild, string districtId)
    {
        foreach (var other in _rivals)
        {
            if (other.Guild.Id == guild.Id) continue;
            var active = other.Runner.Active;
            for (int i = 0; i < active.Count; i++)
                if (active[i].Mission.ControlGain > 0 && active[i].District.Id == districtId) return true;
        }
        return false;
    }

    bool IsOtherHeadquarters(GuildRecord guild, string districtId)
    {
        foreach (var g in _world.Guilds)
            if (g.Id != guild.Id && g.Headquarters?.DistrictId == districtId) return true;
        return false;
    }

    /// <summary>Control gain already on its way in a district from this rival's running control missions.</summary>
    static int CommittedGain(Rival r, string districtId)
    {
        int sum = 0;
        var active = r.Runner.Active;
        for (int i = 0; i < active.Count; i++)
            if (active[i].District.Id == districtId) sum += active[i].Mission.ControlGain;
        return sum;
    }

    static bool Allowed(MissionDef m, District d) => m.AllowsDistrict(d.Id, d.DistrictType);

    /// <summary>The mission's control lock for this guild: its own control reaches <see cref="MissionDef.MinControl"/>; intel is maxed for rivals.</summary>
    static bool Unlocked(MissionDef m, int ownControl) => m.LockedReason == null && ownControl >= m.MinControl;

    /// <summary>A random district where the mission is allowed and unlocked for the guild, the preferred one when it qualifies; null when none.</summary>
    District? PickDistrict(GuildRecord guild, MissionDef m, District? preferred)
    {
        if (preferred != null && Allowed(m, preferred) && Unlocked(m, _world.ControlOf(guild.Id, preferred.Id))) return preferred;
        if (!_allowed.TryGetValue(m.Id, out var list)) return null;
        District? pick = null;
        int seen = 0;
        foreach (var d in list)
        {
            if (!Unlocked(m, _world.ControlOf(guild.Id, d.Id))) continue;
            seen++;
            if (_rng.Next(seen) == 0) pick = d;   // reservoir sampling: uniform, no allocation
        }
        return pick;
    }

    /// <summary>
    /// Builds into <see cref="_team"/> a team from <see cref="_avail"/> that covers every requirement of the mission with at least
    /// <see cref="MissionDef.TeamMin"/> and at most <see cref="MissionDef.TeamMax"/> characters (extras are added later, only when idle).
    /// Greedy: repeatedly the available character covering the most uncovered requirements (earlier roster first on a tie), then padding
    /// to the minimum in roster order. False when it cannot be done.
    /// </summary>
    bool FormTeam(MissionDef m)
    {
        _team.Clear();
        if (_avail.Count < m.TeamMin) return false;
        var reqs = m.Requirements;
        while (true)
        {
            SkillRequirement? first = null;
            for (int i = 0; i < reqs.Count && first == null; i++)
                if (!Covered(reqs[i])) first = reqs[i];
            if (first == null) break;
            MissionAgent? pick = null;
            int bestCount = 0;
            foreach (var a in _avail)
            {
                if (_team.Contains(a) || a.SkillLevel(first.Skill) < first.MinLevel) continue;
                int count = 0;
                for (int i = 0; i < reqs.Count; i++)
                    if (!Covered(reqs[i]) && a.SkillLevel(reqs[i].Skill) >= reqs[i].MinLevel) count++;
                if (count > bestCount) { bestCount = count; pick = a; }
            }
            if (pick == null) return false;
            _team.Add(pick);
        }
        foreach (var a in _avail)
        {
            if (_team.Count >= m.TeamMin) break;
            if (!_team.Contains(a)) _team.Add(a);
        }
        return _team.Count >= m.TeamMin && _team.Count <= m.TeamMax;
    }

    bool Covered(SkillRequirement req)
    {
        foreach (var a in _team)
            if (a.SkillLevel(req.Skill) >= req.MinLevel) return true;
        return false;
    }
}
