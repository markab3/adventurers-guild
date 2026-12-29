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

    static MonthEnd? _monthEnd;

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
        MockData.ResetCharacters();
        _runner = new MissionRunner(Catalogue.Settings, new Random(MockData.MissionSeed), MockData.Guild);
        _runner.MissionFinished += r => Finished?.Invoke(r);
        _runner.MissionCancelled += _ => Changed?.Invoke();
        _runner.Attach(clock);
        // Month end after the runner, so missions finishing on the first of a month are resolved before wages are paid.
        _monthEnd = new MonthEnd(MockData.Guild, new Random(MockData.MonthEndSeed), clock.Date, _runner);
        _monthEnd.MonthPaid += r => MonthPaid?.Invoke(r);
        _monthEnd.Attach(clock);
        MockData.Guild.Changed += () => Changed?.Invoke();   // gold or roster changed (hire, reward, wages)
        clock.DayAdvanced += _ => Changed?.Invoke();

        var jory = MockData.Characters.First(c => c.Id == MockData.StartWoundedCharacterId).Agent;
        jory.Status = CharacterStatus.Wounded(clock.Date.AddDays(MockData.StartWoundedDays));
        _runner.Track(jory);

        var sela = MockData.Characters.First(c => c.Id == MockData.StartMissionCharacterId).Agent;
        var def = Catalogue.Get(MockData.StartMissionId);
        _districtNames[MockData.StartMissionDistrictId] = "Noble Quarter";
        _runner.Start(def, new[] { sela }, new MissionDistrict(MockData.StartMissionDistrictId, "Noble"), clock.Date);
        Changed?.Invoke();   // views built before the session began (the scene's children) pick it up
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
    }

    /// <summary>The mission with this name, or null when the MOCK catalogue has none.</summary>
    public static MissionDef? Find(string missionName) => Catalogue.FindByName(missionName);

    /// <summary>Display name of a district the session has seen (falls back to the id).</summary>
    public static string DistrictName(string districtId) =>
        _districtNames.TryGetValue(districtId, out var n) ? n : districtId;

    /// <summary>
    /// Starts a mission from the dialog: <paramref name="team"/> are the MOCK characters in the order picked.
    /// The characters become Busy; <see cref="Changed"/> is raised. Returns the runner's result (a refusal carries the reason).
    /// </summary>
    public static StartResult Start(MissionDef mission, IReadOnlyList<MockData.Character> team,
        string districtId, string districtName, string districtType)
    {
        _districtNames[districtId] = districtName;
        var district = new MissionDistrict(districtId, districtType);
        var result = _runner.Start(mission, team.Select(c => c.Agent).ToList(), district, _clock.Date);
        if (result.Started) Changed?.Invoke();
        return result;
    }

    /// <summary>The mission a character is currently on, or null.</summary>
    public static ActiveMission? ActiveFor(MockData.Character c) =>
        _runner.Active.FirstOrDefault(m => m.Team.Any(a => a.Id == c.Id));

    /// <summary>"Busy: Burglary in Noble Quarter", "Wounded, 24 days left", "Imprisoned, 10 days left", or "Idle" when available.</summary>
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
    /// District control after missions: the MOCK control value minus control lost through failed missions (never below 0).
    /// Only the control number changes; owner, intel and the rest stay MOCK.
    /// </summary>
    public static MockData.DistrictState StateFor(string districtId)
    {
        var s = MockData.StateFor(districtId);
        int lost = _runner.ControlLost(districtId);
        return lost == 0 ? s : s with { Control = Math.Max(0, s.Control - lost) };
    }

    /// <summary>The gold shown in the status bar: the Core guild state's gold (MOCK start, hire fees, rewards, month-end wages).</summary>
    public static int Gold => MockData.Guild.Gold;
}
