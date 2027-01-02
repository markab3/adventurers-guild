using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using AdventurersGuild.Mock;

namespace AdventurersGuild.Missions;

/// <summary>
/// The running game's mission session: the Core <see cref="MissionRunner"/> wired to the Core <see cref="GameClock"/>,
/// the MOCK roster and the MOCK catalogue. A static holder (like <see cref="MockData"/>) because the UI is thin glue
/// and no game-state object exists yet; <see cref="Begin"/> starts a fresh session (the main scene calls it on New Game).
/// No rules live here: durations, chances, rewards and consequences all come from Core and MOCK data.
/// </summary>
public static class MissionPlay
{
    static GameClock _clock = new();
    static MissionRunner _runner = new(MissionCatalogue.Default.Settings, new Random(MockData.MissionSeed), MockData.Guild);
    static readonly Dictionary<string, string> _districtNames = new(StringComparer.Ordinal);
    static readonly Dictionary<string, MissionDistrict> _districts = new(StringComparer.Ordinal);

    public static MissionCatalogue Catalogue => MissionCatalogue.Default;
    public static GameClock Clock => _clock;
    public static MissionRunner Runner => _runner;
    public static GameDate Today => _clock.Date;

    /// <summary>Raised when anything the UI shows may have changed: a day passed, a mission started or finished.</summary>
    public static event Action? Changed;

    /// <summary>Raised for each mission as it finishes (after the characters' status is updated), before <see cref="Changed"/>.</summary>
    public static event Action<MissionResult>? Finished;

    /// <summary>Raised after each month-end pay (the result card is a separate card).</summary>
    public static event Action<MonthEndResult>? MonthPaid;

    static GameState? _game;

    /// <summary>The win and lose state of the running game (null before <see cref="Begin"/>).</summary>
    public static GameState? Game => _game;

    /// <summary>Raised once when the game ends: Won (every rival fell) or Lost (the player's guild was eliminated, its Dissolved event comes first).</summary>
    public static event Action<GameOutcome>? GameEnded;

    /// <summary>Raised when a rival's mission destroyed one of the player's holdings or killed one of the player's characters (the stone loss card).</summary>
    public static event Action<EventEntry>? LossNotice;

    /// <summary>Raised for every entry the Events log takes (a rival operation notice, a rival failure message or a loss notice): the toast and the Events tab badge listen.</summary>
    public static event Action<EventEntry>? EventAdded;

    static MonthEnd? _monthEnd;
    static RivalPlanner? _rivalPlanner;
    const int RivalSeedMask = 0x52495641;   // keeps the rivals' random stream apart from the world's own seed
    const int RivalMonthSeedMask = 0x5257414D;   // the rivals' month-end drops: their own stream, so the player's drops never depend on rivals
    static bool _generated;

    /// <summary>Raised once at the end of <see cref="Begin"/>: a new world is in place (the map re-centres on the starting territory).</summary>
    public static event Action? SessionBegan;

    /// <summary>True when the running game came from New Game (a seed), false for the legacy MOCK game.</summary>
    public static bool Generated => _generated;

    /// <summary>
    /// Starts a new session on <paramref name="clock"/>: the MOCK roster is restored, the runner is created with the
    /// MOCK seed and attached to the clock, and the two MOCK starting situations are set up (Sela on a mission,
    /// Jory wounded). Subscribers of the static events must unsubscribe when they leave the tree.
    /// </summary>
    public static void Begin(GameClock clock)
    {
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _districtNames.Clear();
        _districts.Clear();
        _portraits.Clear();
        // New Game (title screen, DEBUG panel) leaves a fresh seed: the world, the four starting characters and the hire list are
        // generated from it. Without one (tests, a scene run from the editor) the legacy MOCK game starts.
        _generated = MockData.PendingSeed is not null || MockData.PendingSettings is not null;
        if (MockData.PendingSettings is { } settings)
        {
            MockData.PendingSettings = null;
            MockData.PendingSeed = null;
            _world = MockData.StartGenerated(settings).World;
        }
        else if (MockData.PendingSeed is { } seed)
        {
            MockData.PendingSeed = null;
            _world = MockData.StartGenerated(seed).World;
        }
        else
        {
            MockData.ResetCharacters();
            // The world's player guild IS the live MOCK guild: otherwise rivals kill characters nobody sees and the world ends (Lost) while the screens run on (F-1).
            _world = MockData.GenerateWorld(MockData.WorldSeed, MockData.Guild).World;
        }
        _world.Attach(clock);   // refreshes the intel snapshots on each day
        // The win and lose conditions (Core GameState): one guild standing wins, the player's elimination loses. The UI listens to GameEnded.
        _game = new GameState(_world);
        _game.Ended += o => GameEnded?.Invoke(o);
        // The player is told of the losses a rival's missions cause (a holding destroyed, a character killed); the owner has not asked for
        // this (chosen, owner may change). Nothing a rival does to another rival ever reaches the player's log, so nothing of it is reported.
        _world.Events.Added += e =>
        {
            EventAdded?.Invoke(e);
            if (e.Kind is EventKind.HoldingLost or EventKind.CharacterLost && e.CardText != null) LossNotice?.Invoke(e);
        };
        _runner = new MissionRunner(Catalogue.Settings, new Random(MockData.MissionSeed), MockData.Guild, _world);
        _runner.MissionFinished += r => Finished?.Invoke(r);
        _runner.MissionCancelled += _ => Changed?.Invoke();
        _runner.Attach(clock);
        // The computer player: every rival plays on each game day (Core RivalPlanner, Income strategy). No UI, no reports to the player.
        // Seeded from the world seed, so the same seed and the same player actions give the same game.
        _rivalPlanner = new RivalPlanner(_world, Catalogue, DistrictIncomeTable.Default, new Random(_world.Seed ^ RivalSeedMask));
        _rivalPlanner.SpreadPlanning = true;   // the frame loop pumps the planning within RivalFrameBudgetMicroseconds (same results, tested)
        _rivalPlanner.Attach(clock);
        // Month end after the runner, so missions finishing on the first of a month are resolved before wages are paid.
        // The rivals pay wages and hire at month end, right after the player (owner 2026-12-30: "Rivals get wages and infamy"); their own random stream.
        var rivalMonth = new RivalMonthEnd(_world, MockData.NewGameContent.Rivals, MockData.HirePool, DistrictRewardTable.Default,
            new Random(_world.Seed ^ RivalMonthSeedMask), _rivalPlanner);
        _monthEnd = new MonthEnd(MockData.Guild, new Random(MockData.MonthEndSeed), clock.Date, _runner, _world, DistrictRewardTable.Default, DistrictIncomeTable.Default, rivalMonth, HoldingIncomeTable.Default);
        _monthEnd.MonthPaid += r =>
        {
            MockData.RegenerateHires(r);   // the hire list changes every month: 3 base candidates plus the Slums' extras
            Changed?.Invoke();
            MonthPaid?.Invoke(r);
        };
        _monthEnd.Attach(clock);
        MockData.Guild.Changed += () => Changed?.Invoke();   // gold or roster changed (hire, reward, wages)
        clock.DayAdvanced += _ => Changed?.Invoke();

        if (!_generated)
        {
            // Legacy MOCK starting situations; a generated game starts with every character idle.
            var jory = MockData.Characters.First(c => c.Id == MockData.StartWoundedCharacterId).Agent;
            jory.Status = CharacterStatus.Wounded(clock.Date.AddDays(MockData.StartWoundedDays));
            _runner.Track(jory);

            var sela = MockData.Characters.First(c => c.Id == MockData.StartMissionCharacterId).Agent;
            var def = Catalogue.Get(MockData.StartMissionId);
            _districtNames[MockData.StartMissionDistrictId] = "Pearl";
            Remember(MockData.Characters.Where(c => c.Id == sela.Id));
            _runner.Start(def, new[] { sela }, new MissionDistrict(MockData.StartMissionDistrictId, "Noble"), clock.Date);
        }
        Changed?.Invoke();   // views built before the session began (the scene's children) pick it up
        SessionBegan?.Invoke();
    }

    /// <summary>
    /// Ends the session when the main scene leaves the tree: drops the session's clock and runner (and with them the
    /// handlers attached to the scene's clock) so nothing static keeps the scene's objects alive at shutdown.
    /// </summary>
    public static void End()
    {
        _clock = new GameClock();
        _runner = new MissionRunner(Catalogue.Settings, new Random(MockData.MissionSeed), MockData.Guild);
        _districtNames.Clear();
        _districts.Clear();
        _world = null;
        _game = null;
        _rivalPlanner = null;
    }

    /// <summary>
    /// Wall time the rivals' planning may use in one frame, in microseconds (chosen: 2 ms, an eighth of a 60 Hz frame). The planner's
    /// worst whole day with 5 rivals measured about 4 to 5 ms in a headless release run, so a bad day is spread over several frames;
    /// a single rival's plan is never cut in half, so a frame can exceed the budget by that one plan.
    /// </summary>
    public const double RivalFrameBudgetMicroseconds = 2000;

    /// <summary>The computer player of the running game (null before <see cref="Begin"/>). DEBUG panel and tests only.</summary>
    public static RivalPlanner? Planner => _rivalPlanner;

    /// <summary>True while a game day's rival planning is still queued; the main loop then does not tick the clock this frame.</summary>
    public static bool RivalsPending => _rivalPlanner is { PendingPlans: > 0 };

    /// <summary>Runs queued rival planning for up to <see cref="RivalFrameBudgetMicroseconds"/> (called once per frame by the main loop).</summary>
    public static void PumpRivals() => Planned(_rivalPlanner?.Pump(RivalFrameBudgetMicroseconds) ?? 0);

    /// <summary>Finishes all queued rival planning now (tests, the DEBUG fast-forward).</summary>
    public static void DrainRivals() => Planned(_rivalPlanner?.Drain() ?? 0);

    /// <summary>Raised when the rivals have planned (missions started) for a game day. Only the DEBUG panel listens; the player's screens never react to rival activity.</summary>
    public static event Action? RivalsPlanned;

    static void Planned(int ran)
    {
        if (ran > 0 && !RivalsPending) RivalsPlanned?.Invoke();
    }

    /// <summary>Tells the UI something changed (the DEBUG panel changed the world).</summary>
    public static void NotifyChanged() => Changed?.Invoke();

    /// <summary>The mission with this name, or null when the MOCK catalogue has none.</summary>
    public static MissionDef? Find(string missionName) => Catalogue.FindByName(missionName);

    /// <summary>Display name of a district the session has seen (falls back to the id).</summary>
    public static string DistrictName(string districtId) =>
        _districtNames.TryGetValue(districtId, out var n) ? n : _world?.Map.Find(districtId)?.Name ?? districtId;

    /// <summary>The name of the district a character is in, or null when the character has no location. Shown on the Guild screen ("In Docks") and in the mission dialog.</summary>
    public static string? LocationOf(MockData.Character c) =>
        c.Agent.LocationDistrictId is { } id ? DistrictName(id) : null;

    /// <summary>
    /// Starts a mission from the dialog: <paramref name="team"/> are the MOCK characters in the order picked.
    /// The characters become Busy; <see cref="Changed"/> is raised. Returns the runner's result (a refusal carries the reason).
    /// </summary>
    public static StartResult Start(MissionDef mission, IReadOnlyList<MockData.Character> team,
        string districtId, string districtName, string districtType, MissionTarget? target = null, string? chosenDistrictId = null)
    {
        _districtNames[districtId] = districtName;
        var district = new MissionDistrict(districtId, districtType);
        Remember(team);
        // A mission that needs a target is started with the one the dialog's picker chose (Root Out Enemy Holding, Call in Hit);
        // the runner checks it is one of the valid targets. With none chosen it is refused here with a reason.
        if (mission.NeedsTarget != null && target == null)
        {
            var valid = MissionTargets.Valid(World, World.Player.Id, mission, districtId);
            return new StartResult(false, valid.Count == 0 ? MissionTargets.NoTargetReason(World, World.Player.Id, districtId) : "Choose a target", null);
        }
        var result = _runner.Start(mission, team.Select(c => c.Agent).ToList(), district, _clock.Date, target, chosenDistrictId);
        if (result.Started) Changed?.Invoke();
        return result;
    }

    // A killed character leaves the roster before the result card is built; the card still shows the portrait, so the portraits
    // of everyone sent on a mission are remembered here.
    static readonly Dictionary<string, int> _portraits = new(StringComparer.Ordinal);

    static void Remember(IEnumerable<MockData.Character> team)
    {
        foreach (var c in team) _portraits[c.Id] = c.PortraitId;
    }

    /// <summary>Portrait id of a character who is on, or was sent on, a mission (also after they were killed); 1 when unknown.</summary>
    public static int PortraitOf(string characterId) =>
        MockData.Characters.FirstOrDefault(c => c.Id == characterId)?.PortraitId
        ?? (_portraits.TryGetValue(characterId, out var p) ? p : 1);

    /// <summary>The mission a character is currently on, or null.</summary>
    public static ActiveMission? ActiveFor(MockData.Character c) =>
        _runner.Active.FirstOrDefault(m => m.Team.Any(a => a.Id == c.Id));

    /// <summary>"Busy: Burglary in Noble Quarter", "Wounded, 24 days left", "Imprisoned, 50 days left", or "Idle" when available.</summary>
    public static string StatusText(MockData.Character c)
    {
        var st = c.Agent.Status;
        switch (st.Kind)
        {
            case StatusKind.Busy:
                var active = ActiveFor(c);
                string name = active?.Mission.Name ?? Catalogue.Find(st.MissionId ?? "")?.Name ?? "a mission";
                return active == null ? $"Busy: {name}" : $"Busy: {name} in {DistrictName(active.District.Id)}";
            case StatusKind.Wounded:
                return $"Wounded, {Left(st)}";
            case StatusKind.Imprisoned:
                return $"Imprisoned, {Left(st)}";
            default:
                return "Idle";
        }
    }

    static string Left(CharacterStatus st) =>
        st.Until is { } until ? $"{MissionProgress.Days(MissionProgress.DaysUntil(until, Today))} left" : "time unknown";

    /// <summary>
    /// What the map and action pane show of a district: what the player may see of it (Visibility, the intel
    /// rule), the player's own control and intel there, the headquarters marker, the MOCK bonus text and the mission list
    /// derived from the catalogue. Built from the <see cref="World"/>; holds no rules.
    /// </summary>
    public sealed record DistrictView(
        District District, DistrictVisibility Visibility, int PlayerControl, int Intel, bool IsHeadquarters,
        string Bonus, IReadOnlyList<MissionOffer> Missions, IReadOnlyList<Holding> Holdings, IntelView Know);

    public static DistrictView ViewOf(District district)
    {
        var w = World;
        bool hq = w.Player.Headquarters?.DistrictId == district.Id;
        // Target missions are listed locked "Need intel 5 here" / "No target here" by Core (MissionAvailability); the dialog's picker lists the targets.
        var offers = MissionAvailability.For(Catalogue, w, district);
        return new DistrictView(district, WorldState.VisibleDistrictInfo(w, district),
            w.ControlOf(w.Player.Id, district.Id), w.IntelOf(district.Id), hq,
            MockData.BonusFor(district), offers,
            w.Player.Holdings.Where(h => h.DistrictId == district.Id).ToList(), w.IntelViewOf(w.Player.Id, district.Id));
    }

    static WorldState? _world;

    /// <summary>
    /// The world of the running game: districts, guilds, control, intel and snapshots (Core <see cref="WorldState"/>).
    /// Generated from the MOCK seed until the New Game wiring card draws a fresh seed; <see cref="Begin"/> regenerates it.
    /// </summary>
    public static WorldState World => _world ??= MockData.GenerateWorld(MockData.LegacySettings(MockData.WorldSeed)).World;

    /// <summary>The gold shown in the status bar: the Core guild state's gold (MOCK start, hire fees, rewards, month-end wages).</summary>
    public static int Gold => MockData.Guild.Gold;
}
