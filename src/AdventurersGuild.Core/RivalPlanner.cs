using System;
using System.Collections.Generic;
using System.Linq;

namespace AdventurersGuild.Core;

/// <summary>The strategy a rival plays: <see cref="Income"/> (maximum income) or <see cref="Domination"/> (eliminate other guilds, the default goal).</summary>
public enum RivalStrategy { Income, Domination }

/// <summary>A mission a rival started (for tests and the simulation tool; never shown to the player). <paramref name="Target"/> is set for Root Out Enemy Holding and Call in Hit.</summary>
public sealed record RivalMissionStarted(string GuildId, MissionDef Mission, string DistrictId, IReadOnlyList<string> TeamIds, GameDate On, bool ControlMission,
    MissionTarget? Target = null);

/// <summary>
/// The computer player (docs/features/rival-ai.md). Once per game day each standing rival guild, in world guild order, looks at its
/// Available characters and starts missions with them so that none stays idle when anything legal can be started. It uses the SAME rules
/// as the player: the same <see cref="MissionRunner"/> (one per rival, own gold, roster and holdings), the same coverage, district
/// availability, <c>minControl</c> and <c>minIntel</c> locks, costs, team size (<see cref="MissionDef.TeamMin"/> up to
/// <see cref="MissionDef.TeamMax"/>), durations, chances and failure outcomes.
/// <para><b>Knowledge.</b> Owner 2026-12-30: "Rivals get wages and infamy and should not know the whole map." The planner reads ONLY the acting
/// guild's own knowledge: its intel per district (<see cref="WorldState.IntelOf(string,string)"/>), what that intel shows
/// (<see cref="WorldState.IntelViewOf"/>: the controlling guild from level 1 as the last-known snapshot, the other guilds' holdings and characters
/// at level 5 only), the notices it received (<see cref="RivalOperationNotifier"/>) and its own territory, holdings and characters. A district where its
/// intel is 0 and that it neither holds nor has a holding in is UNKNOWN: it never starts anything there but Gather Intel. It targets a holding
/// or a character only where its intel is 5 and the target is in its view.</para>
/// <para><b>Strategies (chosen, owner may change).</b> Goal Domination (the default of every rival: "they should aggressively try to knock
/// everyone else out") plays the DOMINATION strategy: each day it tries to keep every available character busy with, in order, (1) Root Out
/// Enemy Holding on a known holding of the weakest known guild, (2) Call in Hit on a known character of the weakest known guild, (3) Gather
/// Intel in the districts it knows least about, leads (where it learned another guild is) first and then the nearest to its Headquarters,
/// (4) control missions (Patrol, Bribe Guards): first to hold its own territory, then to take known districts, (5) any other legal mission
/// in a known district. Weakest = fewest holdings it knows, then fewest characters it knows, then guild order (the player included). A mission
/// it cannot cover (missing skill or team size) is skipped; extras beyond the team minimum are added only to characters who would otherwise be idle.
/// Goal Income (and Territory and Influence, a placeholder) plays the INCOME strategy: "computer player attempts to control territories for the
/// maximum income": known districts ranked by income per control still needed, control missions, then Gather Intel, then any legal mission.</para>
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
    readonly MissionDef? _gatherIntel, _rootOut, _callInHit;
    readonly List<MissionDef> _lowerInfamy = new();         // missions whose success lowers infamy (Bribe Officials, Launder the Evidence), catalogue order: run by LowerInfamy only

    readonly HashSet<string> _controlMissionIds = new(StringComparer.Ordinal);

    sealed class Rival
    {
        public Rival(GuildRecord guild, MissionRunner runner) { Guild = guild; Runner = runner; }
        public GuildRecord Guild { get; }
        public MissionRunner Runner { get; }
        public int Started, Refused;
    }

    sealed record Plan(MissionDef Mission, District District, List<MissionAgent> Team, bool Control, MissionTarget? Target = null);
    /// <param name="Contested">Another guild is seen running a control mission there (only visible at intel 5). Contested districts rank after all others: under the
    /// zero-sum contest, guilds pushing the same district only take control from each other and none reaches the threshold (found with the
    /// simulation tool). Chosen, owner may change.</param>
    /// <param name="Own">The guild holds the district: Domination raises control there first, to hold its territory.</param>
    readonly record struct Candidate(District District, int Income, int Need, int Tie, bool Contested, bool Own);

    /// <summary>How far above the territory threshold Domination keeps the control of a district it holds (chosen, MOCK: 20 control). It raises control only below that, so a held district is defended without absorbing every idle character.</summary>
    public const int HoldMargin = 20;

    /// <summary>A Domination rival is "poor" while its gold is below this many months of its wages (chosen, MOCK: 2); it then earns first (<see cref="Earn"/>).</summary>
    public const int PoorMonths = 2;

    /// <summary>Raised for each mission a rival starts. For tests and tools only: rival activity is never reported to the player.</summary>
    public event Action<RivalMissionStarted>? MissionStarted;

    /// <summary>Raised for each mission a rival finishes, with the rival's guild id. For tests and tools only.</summary>
    public event Action<string, MissionResult>? MissionFinished;

    /// <param name="rng">The seeded Random for every rival decision and every rival mission roll (shared; fixed order).</param>
    /// <param name="controlPlayer">SIMULATION ONLY: the planner also plays the PLAYER's guild with <see cref="PlayerStrategy"/> (a bot standing in for a human, to measure whether the game can be won). The game never sets it.</param>
    public RivalPlanner(WorldState world, MissionCatalogue catalogue, DistrictIncomeTable income, Random rng, bool controlPlayer = false)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
        _income = income ?? throw new ArgumentNullException(nameof(income));
        _rng = rng ?? throw new ArgumentNullException(nameof(rng));
        foreach (var g in world.Guilds)
        {
            if ((g.IsPlayer && !controlPlayer) || g.State == null) continue;
            var runner = new MissionRunner(catalogue.Settings, rng, g.State, world, g.Id);
            string id = g.Id;
            runner.MissionFinished += r => MissionFinished?.Invoke(id, r);
            _rivals.Add(new Rival(g, runner));
        }
        int order = 0;
        var ranked = new List<(MissionDef m, int order)>();
        foreach (var m in catalogue.Missions)
        {
            if (m.LockedReason == null && m.ProducesHolding == null)
            {
                if (m.Id == MissionRunner.GatherIntelMissionId) _gatherIntel = m;
                if (m.NeedsTarget == MissionDef.TargetHolding) _rootOut = m;
                if (m.NeedsTarget == MissionDef.TargetCharacter) _callInHit = m;
            }
            if (m.ControlGain > 0) _controlMissionIds.Add(m.Id);
            // Establish missions are not started by rivals in this version (docs/features/rival-ai.md); locked missions never. Missions that need a
            // target (Root Out Enemy Holding, Call in Hit) are started only by the Domination strategy, with a target from the guild's own view.
            if (m.ProducesHolding != null || m.LockedReason != null || m.NeedsTarget != null) continue;
            var districts = world.Districts.Where(d => m.AllowsDistrict(d.Id, d.DistrictType)).ToList();
            if (districts.Count == 0) continue;
            _allowed[m.Id] = districts;
            // Bribe Officials and Launder the Evidence are never filler: the LowerInfamy step runs them when the guild's infamy is high (chosen, owner may change).
            if (LowersInfamy(m)) { _lowerInfamy.Add(m); continue; }
            ranked.Add((m, order++));
        }
        _controlMissions.AddRange(ranked.Where(x => x.m.ControlGain > 0)
            .OrderByDescending(x => x.m.ControlGain).ThenBy(x => x.m.TeamMin).ThenBy(x => x.order).Select(x => x.m));
        _fillerMissions.AddRange(ranked.Where(x => x.m.ControlGain == 0)
            .OrderByDescending(x => x.m.RewardGold).ThenBy(x => x.order).Select(x => x.m));
    }

    /// <summary>The strategy a goal plays: Domination plays <see cref="RivalStrategy.Domination"/>; every other goal (and none) plays Income (Territory and Influence are placeholders).</summary>
    public static RivalStrategy StrategyFor(RivalGoal? goal) => goal == RivalGoal.Domination ? RivalStrategy.Domination : RivalStrategy.Income;

    /// <summary>SIMULATION ONLY: the strategy of the player's guild when the planner was built with <c>controlPlayer</c>.</summary>
    public RivalStrategy PlayerStrategy { get; set; } = RivalStrategy.Domination;

    RivalStrategy StrategyOf(Rival r) => r.Guild.IsPlayer ? PlayerStrategy : StrategyFor(r.Guild.Goal);

    /// <summary>
    /// What the guild knows of the district at ITS OWN intel level there (<see cref="WorldState.IntelViewOf"/>): the controlling guild
    /// from level 1 and, at level 5 only, the other guilds' holdings, characters and running missions. The planner reads nothing else about other guilds.
    /// </summary>
    public IntelView IntelFor(string guildId, string districtId) => _world.IntelViewOf(guildId, districtId);

    /// <summary>The rival operation notices and failure messages the rival has received, oldest first, at most <see cref="RivalOperationNotifier.FeedCapacity"/> (an information feed, never shown to the player).</summary>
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

    static bool Acts(Rival r) => r.Guild.IsStanding && !r.Guild.IsEliminated && !r.Guild.State!.IsDissolved;

    /// <summary>
    /// One game day: first every rival runner is brought up to <paramref name="today"/> (recoveries, finished missions resolve through
    /// the shared runner and resolution), then every standing rival plans, in world guild order.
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
                    if (Acts(r)) _queue.Enqueue((r, today));
            }
            else
                foreach (var r in _rivals)
                {
                    if (!Acts(r)) continue;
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
    /// (a second day arriving first drains the queue), the rivals' month end drains it before paying (<see cref="RivalMonthEnd"/>), and planning reads
    /// nothing else that other handlers change meanwhile (non-Establish missions cost nothing). A test compares both modes over 365 days. Default false: tests and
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
            if (Acts(rival)) PlanDay(rival, day);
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

    // Per-plan knowledge of the acting guild (rebuilt at the start of each plan; reused buffers).
    GuildRecord _me = null!;
    int _gold;
    District? _home;
    District? _preferred;
    readonly List<(District d, IntelView v)> _views = new();                       // districts where the guild's intel is 5: what it sees there
    readonly Dictionary<string, (int holdings, int characters)> _seen = new(StringComparer.Ordinal);   // per other guild: what the guild sees of it in those views
    readonly HashSet<string> _leads = new(StringComparer.Ordinal);                  // districts where it learned another guild is
    readonly HashSet<string> _hqSeen = new(StringComparer.Ordinal);                 // districts where it sees another guild's headquarters
    readonly HashSet<string> _targetedHoldings = new(StringComparer.Ordinal);       // holdings one of its missions (running or planned) already targets
    readonly HashSet<string> _targetedCharacters = new(StringComparer.Ordinal);

    void PlanDay(Rival r, GameDate today)
    {
        if (_world.IsOver) return;   // the game ended earlier today (an earlier rival's mission result): nothing more starts
        var guild = r.Guild;
        _avail.Clear();
        var roster = guild.Characters;
        for (int i = 0; i < roster.Count; i++)
            if (roster[i].Agent.Status.IsAvailable) _avail.Add(roster[i].Agent);
        if (_avail.Count == 0) return;

        _plans.Clear();
        _me = guild;
        _gold = guild.Gold;
        _preferred = null;
        Observe(r);
        LowerInfamy(r);   // before any strategy: a guild with high infamy pays to bring it down first (chosen, owner may change)

        if (StrategyOf(r) == RivalStrategy.Domination)
        {
            // The Income strategy is Domination's fallback for earning (rival-ai.md interpretation 33): when the guild cannot cover PoorMonths months of
            // wages, characters first take missions that pay gold, then the Domination steps go on with whoever is left.
            if (guild.State!.Gold < guild.State.TotalMonthlyWages * PoorMonths) Earn();
            RootOut();
            CallInHit();
            Explore(r);
            ControlMissions(r, own: true);
            Earn();   // gold missions keep characters busy too: before taking more districts
            ControlMissions(r, own: false);
        }
        else
        {
            ControlMissions(r, own: false);
            Explore(r);
        }
        Filler();
        Extras();

        // Start everything through the shared runner.
        foreach (var p in _plans)
        {
            string? chosen = MissionEffectRules.NeedsChosenDistrict(p.Mission) ? ChooseDistrict(guild.Id) : null;   // Steal Archive Records: the rival picks a district at random
            var result = r.Runner.Start(p.Mission, p.Team, new MissionDistrict(p.District.Id, p.District.DistrictType), today, p.Target, chosen);
            if (!result.Started) { r.Refused++; continue; }
            r.Started++;
            MissionStarted?.Invoke(new RivalMissionStarted(guild.Id, p.Mission, p.District.Id, p.Team.Select(a => a.Id).ToList(), today, p.Control, p.Target));
        }
    }

    // ---- what the guild knows ----

    /// <summary>Rebuilds the acting guild's knowledge: its level 5 views, what they show of each other guild, the leads and the targets already in hand. Reads only the guild's own knowledge.</summary>
    void Observe(Rival r)
    {
        var guild = r.Guild;
        _views.Clear(); _seen.Clear(); _leads.Clear(); _hqSeen.Clear(); _targetedHoldings.Clear(); _targetedCharacters.Clear();
        string? homeId = guild.State?.HomeDistrictId ?? guild.Headquarters?.DistrictId ?? guild.Holdings.FirstOrDefault()?.DistrictId;
        _home = homeId == null ? null : _world.Map.Find(homeId);
        foreach (var d in _world.Districts)
        {
            int intel = _world.IntelOf(guild.Id, d.Id);
            if (intel >= _world.Settings.IntelToKnowOwner
                && WorldState.VisibleDistrictInfo(_world, guild.Id, d) is DistrictVisibility.Known { OwnerGuildId: { } owner } && owner != guild.Id)
                _leads.Add(d.Id);   // level 1: the last-known controlling guild
            if (intel < IntelLevel.Everything) continue;
            var view = _world.IntelViewOf(guild.Id, d.Id);
            _views.Add((d, view));
            foreach (var h in view.Holdings)
            {
                _seen.TryGetValue(h.GuildId, out var s);
                _seen[h.GuildId] = (s.holdings + 1, s.characters);
                if (h.Holding.Kind == Holding.HeadquartersKind) _hqSeen.Add(d.Id);
                _leads.Add(d.Id);
            }
            foreach (var c in view.Characters)
            {
                _seen.TryGetValue(c.GuildId, out var s);
                _seen[c.GuildId] = (s.holdings, s.characters + 1);
                _leads.Add(d.Id);
            }
        }
        // Notices that name a guild (level 4 and 5 notices, and every failure message) say where that guild is active.
        foreach (var e in _world.Notifier.FeedOf(guild.Id))
            if (e.GuildId != null && e.GuildId != guild.Id) _leads.Add(e.DistrictId);
        foreach (var a in r.Runner.Active)
        {
            if (a.Target?.HoldingId is { } hid) _targetedHoldings.Add(hid);
            if (a.Target?.CharacterId is { } cid) _targetedCharacters.Add(cid);
        }
    }

    /// <summary>True when the guild knows the district: its own territory or holding, or intel 1 or more (the owner and last-known snapshot rule).</summary>
    bool Knows(District d) => _world.IntelOf(_me.Id, d.Id) >= _world.Settings.IntelToKnowOwner || IsOwn(d);

    bool IsOwn(District d)
    {
        if (_world.HolderOf(d.Id)?.Id == _me.Id) return true;
        foreach (var h in _me.Holdings)
            if (h.DistrictId == d.Id) return true;
        return false;
    }

    /// <summary>Weakness rank of a guild among those the acting guild has seen: fewest holdings it saw, then fewest characters, then guild list order. Lower is weaker.</summary>
    (int holdings, int characters, int order) Weakness(string guildId)
    {
        _seen.TryGetValue(guildId, out var s);
        int order = 0;
        foreach (var g in _world.Guilds) { if (g.Id == guildId) break; order++; }
        return (s.holdings, s.characters, order);
    }

    double DistanceFromHome(District d)
    {
        if (_home == null) return 0;
        double dx = d.Label.X - _home.Label.X, dy = d.Label.Y - _home.Label.Y;
        return dx * dx + dy * dy;
    }

    // ---- Domination steps ----

    /// <summary>(1) Root Out Enemy Holding on a known holding of the weakest known guild: holdings seen at intel 5, weakest guild first, nearest to home first.</summary>
    void RootOut()
    {
        var m = _rootOut;
        if (m == null || _avail.Count == 0 || _views.Count == 0) return;
        var found = new List<(string guildId, District d, Holding h)>();
        foreach (var (d, v) in _views)
            foreach (var h in v.Holdings)
                if (!_targetedHoldings.Contains(h.Holding.Id)) found.Add((h.GuildId, d, h.Holding));
        foreach (var t in found.OrderBy(x => Weakness(x.guildId)).ThenBy(x => DistanceFromHome(x.d)).ThenBy(x => x.h.Id, StringComparer.Ordinal))
        {
            if (_avail.Count == 0) break;
            if (!Allowed(m, t.d) || !Unlocked(m, t.d) || m.Cost > _gold) continue;
            if (!FormTeam(m)) break;   // nobody can cover it today: the same team would be needed for every holding
            _plans.Add(new Plan(m, t.d, new List<MissionAgent>(_team), false, new MissionTarget(t.guildId, t.h.Id)));
            foreach (var a in _team) _avail.Remove(a);
            _gold -= m.Cost;
            _targetedHoldings.Add(t.h.Id);
        }
    }

    /// <summary>(2) Call in Hit on a known character of the weakest known guild: characters seen at intel 5 located in the district.</summary>
    void CallInHit()
    {
        var m = _callInHit;
        if (m == null || _avail.Count == 0 || _views.Count == 0) return;
        var found = new List<(string guildId, District d, VisibleCharacter c)>();
        foreach (var (d, v) in _views)
            foreach (var c in v.Characters)
                if (!_targetedCharacters.Contains(c.CharacterId)) found.Add((c.GuildId, d, c));
        foreach (var t in found.OrderBy(x => Weakness(x.guildId)).ThenBy(x => DistanceFromHome(x.d)).ThenBy(x => x.c.CharacterId, StringComparer.Ordinal))
        {
            if (_avail.Count == 0) break;
            if (!Allowed(m, t.d) || !Unlocked(m, t.d) || m.Cost > _gold) continue;
            if (!FormTeam(m)) break;
            _plans.Add(new Plan(m, t.d, new List<MissionAgent>(_team), false, new MissionTarget(t.guildId, null, t.c.CharacterId)));
            foreach (var a in _team) _avail.Remove(a);
            _gold -= m.Cost;
            _targetedCharacters.Add(t.c.CharacterId);
        }
    }

    /// <summary>Earning fallback: missions that pay gold, biggest reward first, in districts the guild knows, while characters can cover them.</summary>
    void Earn()
    {
        foreach (var m in _fillerMissions)
        {
            if (m.RewardGold <= 0) break;   // the filler list is sorted by reward, biggest first
            while (_avail.Count > 0 && m.Cost <= _gold && FormTeam(m))
            {
                var district = PickDistrict(m, null);
                if (district == null) break;
                _plans.Add(new Plan(m, district, new List<MissionAgent>(_team), false));
                foreach (var a in _team) _avail.Remove(a);
                _gold -= m.Cost;
            }
        }
    }

    // ---- lowering infamy ----

    /// <summary>
    /// A rival runs Bribe Officials or Launder the Evidence when its infamy is at least <see cref="LowerInfamyAt"/> (MOCK 3,
    /// <c>rival_settings.json</c> <c>lowerInfamyAt</c>; chosen, owner may change) and it has the mission's gold. The planner's own hook of the card
    /// "Unique district missions and Bribe Officials": first in the day's planning, before any strategy. At most one such mission runs at a time
    /// per guild (chosen). It needs a district where the guild HOLDS the district and knows it, and a team that covers the requirements.
    /// </summary>
    void LowerInfamy(Rival r)
    {
        if (_lowerInfamy.Count == 0 || _avail.Count == 0 || r.Guild.Infamy < LowerInfamyAt) return;
        foreach (var a in r.Runner.Active) if (LowersInfamy(a.Mission)) return;
        foreach (var m in _lowerInfamy)
        {
            if (r.Runner.CostOf(m) > _gold || !_allowed.TryGetValue(m.Id, out var districts)) continue;
            foreach (var d in districts)
            {
                if (!Knows(d) || !Unlocked(m, d)) continue;
                if (!FormTeam(m)) break;   // nobody can cover it today
                _plans.Add(new Plan(m, d, new List<MissionAgent>(_team), false));
                foreach (var a in _team) _avail.Remove(a);
                _gold -= r.Runner.CostOf(m);
                return;
            }
        }
    }

    /// <summary>The infamy a rival needs before it runs a mission that lowers it (<c>rival_settings.json</c>; chosen 3).</summary>
    public int LowerInfamyAt { get; set; } = RivalSettings.Default.LowerInfamyAt;

    /// <summary>True when a success of the mission lowers infamy (an infamyDelta effect below 0): Bribe Officials, Launder the Evidence.</summary>
    static bool LowersInfamy(MissionDef m) => m.Effects.Any(e => e.Kind == MissionEffectKinds.InfamyDelta && e.Amount < 0);

    /// <summary>The district a rival gives intel in for a mission that lets the guild choose: a random one among those where its intel is below the maximum, else any.</summary>
    string ChooseDistrict(string guildId)
    {
        var open = _world.Districts.Where(d => _world.IntelOf(guildId, d.Id) < _world.Settings.IntelMax).ToList();
        var pool = open.Count > 0 ? open : _world.Districts;
        return pool[_rng.Next(pool.Count)].Id;
    }

    // ---- shared steps ----

    /// <summary>
    /// Gather Intel in the districts the guild knows least about: leads first (a district where it learned another guild is), then the lowest
    /// intel, then nearest to its Headquarters; never its own districts nor one already at intel 5 counting the Gather Intel missions on their way.
    /// </summary>
    void Explore(Rival r)
    {
        var m = _gatherIntel;
        if (m == null || _avail.Count == 0 || !_allowed.ContainsKey(m.Id)) return;
        var candidates = new List<(District d, int intel, bool lead, double dist)>();
        foreach (var d in _world.Districts)
        {
            if (IsOwn(d) || !Allowed(m, d)) continue;
            int intel = _world.IntelOf(_me.Id, d.Id);
            if (intel >= _world.Settings.IntelMax) continue;
            candidates.Add((d, intel, _leads.Contains(d.Id), DistanceFromHome(d)));
        }
        foreach (var c in candidates.OrderBy(x => x.lead ? 0 : 1).ThenBy(x => x.intel).ThenBy(x => x.dist).ThenBy(x => x.d.Id, StringComparer.Ordinal))
        {
            if (_avail.Count == 0) break;
            if (!Unlocked(m, c.d) || m.Cost > _gold) continue;
            int onTheWay = CountGather(r, c.d.Id);
            while (_avail.Count > 0 && c.intel + onTheWay < _world.Settings.IntelMax)
            {
                if (!FormTeam(m)) return;
                _plans.Add(new Plan(m, c.d, new List<MissionAgent>(_team), false));
                foreach (var a in _team) _avail.Remove(a);
                _gold -= m.Cost;
                onTheWay++;
            }
        }
    }

    int CountGather(Rival r, string districtId)
    {
        int n = 0;
        foreach (var a in r.Runner.Active)
            if (a.Mission.Id == MissionRunner.GatherIntelMissionId && a.District.Id == districtId) n++;
        foreach (var p in _plans)
            if (p.Mission.Id == MissionRunner.GatherIntelMissionId && p.District.Id == districtId) n++;
        return n;
    }

    /// <summary>
    /// Control-raising missions: known districts the guild does not hold, ranked by income per control still needed, and for Domination its own held
    /// districts first (to hold its territory), lowest control first. Biggest gain first, while the gain on its way is below what is needed.
    /// </summary>
    void ControlMissions(Rival r, bool own)
    {
        if (_avail.Count == 0) return;
        BuildTargets(_me, _world.Settings.ControlThreshold, own);
        if (!own && _targets.Count > 0 && StrategyOf(r) == RivalStrategy.Income) _preferred = _targets[0].District;
        foreach (var t in _targets)
        {
            if (_avail.Count == 0) break;
            int need = t.Need;
            int committed = CommittedGain(r, t.District.Id);
            foreach (var m in _controlMissions)
            {
                while (_avail.Count > 0 && committed < need && Allowed(m, t.District) && Unlocked(m, t.District)
                       && m.Cost <= _gold && FormTeam(m))
                {
                    _plans.Add(new Plan(m, t.District, new List<MissionAgent>(_team), true));
                    foreach (var a in _team) _avail.Remove(a);
                    _gold -= m.Cost;
                    committed += m.ControlGain;
                }
                if (_avail.Count == 0 || committed >= need) break;
            }
        }
    }

    /// <summary>Anyone still idle gets any other legal mission (filler) in a district the guild knows, so no character is idle while something can be started.</summary>
    void Filler()
    {
        while (_avail.Count > 0)
        {
            Plan? filler = null;
            foreach (var m in _fillerMissions)
            {
                if (m.Cost > _gold || !FormTeam(m)) continue;
                var district = PickDistrict(m, _preferred);
                if (district == null) continue;
                filler = new Plan(m, district, new List<MissionAgent>(_team), false);
                break;
            }
            // Control missions are also fine as filler anywhere known (they still help later) when nothing else fits.
            if (filler == null)
            {
                foreach (var m in _controlMissions)
                {
                    if (m.Cost > _gold || !FormTeam(m)) continue;
                    var district = PickDistrict(m, null);
                    if (district == null) continue;
                    filler = new Plan(m, district, new List<MissionAgent>(_team), true);
                    break;
                }
            }
            if (filler == null) break;
            _plans.Add(filler);
            foreach (var a in filler.Team) _avail.Remove(a);
            _gold -= filler.Mission.Cost;
        }
    }

    /// <summary>Characters who can start nothing are added as extras (raising the chance) where a planned mission has room. One extra per mission in turn, so the help is spread rather than piled on one team.</summary>
    void Extras()
    {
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
    }

    /// <summary>Fills <see cref="_targets"/> with the guild's candidate districts, best first (ties in seeded random order). Only districts the guild knows; never one where it sees another guild's headquarters.</summary>
    void BuildTargets(GuildRecord guild, int threshold, bool heldOnly)
    {
        _targets.Clear();
        foreach (var d in _world.Districts)
        {
            // Worth of a district as a target: the monthly gold it pays (only the Docks now), at least 1, so every known district is a candidate
            // and the gold-paying ones rank first (the income table no longer pays gold for holding; card "payout by district").
            int gold = Math.Max(1, _income.For(d));
            if (!Knows(d)) continue;
            bool held = _world.HolderOf(d.Id)?.Id == guild.Id;
            if (held != heldOnly) continue;   // own: the districts it holds (to hold them); otherwise the districts it does not hold
            if (!held && _hqSeen.Contains(d.Id)) continue;
            int own = _world.ControlOf(guild.Id, d.Id);
            int need = held ? Math.Min(_world.Settings.ControlMax, threshold + HoldMargin) - own : Math.Max(1, threshold - own);
            if (need <= 0) continue;
            _targets.Add(new Candidate(d, gold, need, _rng.Next(), SeenControlMission(d.Id), held));
        }
        // Own territory first (lowest control first), then not contested, then income / need descending (exact, by cross-multiplication),
        // then the random tie-break and the district id: a total order, so the result is deterministic.
        _targets.Sort((a, b) =>
        {
            if (a.Own != b.Own) return a.Own ? -1 : 1;
            if (a.Own)
            {
                int oc = _world.ControlOf(guild.Id, a.District.Id).CompareTo(_world.ControlOf(guild.Id, b.District.Id));
                if (oc != 0) return oc;
            }
            if (a.Contested != b.Contested) return a.Contested ? 1 : -1;
            long l = (long)a.Income * b.Need, rr = (long)b.Income * a.Need;
            int c = rr.CompareTo(l);
            if (c != 0) return c;
            c = a.Tie.CompareTo(b.Tie);
            return c != 0 ? c : string.CompareOrdinal(a.District.Id, b.District.Id);
        });
    }

    /// <summary>True when the guild SEES (intel 5 there) another guild's control mission running in the district.</summary>
    bool SeenControlMission(string districtId)
    {
        foreach (var (d, v) in _views)
        {
            if (d.Id != districtId) continue;
            foreach (var m in v.Missions)
                if (_controlMissionIds.Contains(m.MissionId)) return true;
        }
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

    /// <summary>The mission's locks for the acting guild: its own control reaches <see cref="MissionDef.MinControl"/> and its own intel there reaches <see cref="MissionDef.MinIntel"/>.</summary>
    bool Unlocked(MissionDef m, District d) =>
        m.LockedReason == null && _world.ControlOf(_me.Id, d.Id) >= m.MinControl && _world.IntelOf(_me.Id, d.Id) >= m.MinIntel
        && (!m.RequiresHold || _world.HolderOf(d.Id)?.Id == _me.Id)                                  // Bribe Officials, Launder the Evidence: only where the guild holds the district
        && (!MissionEffectRules.NeedsPrisoner(m) || (_me.State != null && MissionEffectRules.HasPrisoner(_me.State)));   // Jailbreak: somebody must be imprisoned

    /// <summary>A control mission never goes to a district where the guild SEES another guild's headquarters (rival-ai.md interpretation 9; it can only see it at intel 5).</summary>
    bool SeenHeadquartersOf(MissionDef m, District d) => m.ControlGain > 0 && _hqSeen.Contains(d.Id);

    /// <summary>A random district the guild KNOWS where the mission is allowed and unlocked, the preferred one when it qualifies; null when none.</summary>
    District? PickDistrict(MissionDef m, District? preferred)
    {
        if (preferred != null && Allowed(m, preferred) && Unlocked(m, preferred) && Knows(preferred) && !SeenHeadquartersOf(m, preferred)) return preferred;
        if (!_allowed.TryGetValue(m.Id, out var list)) return null;
        District? pick = null;
        int seen = 0;
        foreach (var d in list)
        {
            if (!Knows(d) || !Unlocked(m, d) || SeenHeadquartersOf(m, d)) continue;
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
