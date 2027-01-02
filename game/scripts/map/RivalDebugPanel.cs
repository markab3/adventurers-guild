using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AdventurersGuild.Core;
using AdventurersGuild.Missions;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Map;

// ---- DEBUG-ONLY (REMOVE): the rival view of the DEBUG panel (card "Rival debug view, month-end income card and simulation check") ----
// Debug builds only: MapScreen adds this inside its DEBUG panel when OS.IsDebugBuild() is true; it never exists in a release export.
// It is the ONLY place in the game that shows a rival's goal (owner 2026-12-30: "Goal is not revealed to the player"); the map,
// action pane, cards and messages never do. Remove it together with the other DEBUG controls (docs/spec/status.md).

/// <summary>
/// DEBUG-ONLY (REMOVE). Lists each rival with its goal, gold, characters, districts held and current missions; a button to fast-forward N
/// days with the clock at maximum speed; a button that turns the rivals off and on (default on); a button that makes a rival take the
/// selected district (to see on a phone what the map shows of a district a rival took).
/// </summary>
public partial class RivalDebugPanel : VBoxContainer
{
    /// <summary>Wall time one frame may spend fast-forwarding, in milliseconds (the rest of the frame stays for drawing).</summary>
    public const double FastForwardFrameBudgetMs = 8;

    Func<string?> _selected = () => null;
    Label _status = null!;
    Label _errors = null!;
    VBoxContainer _list = null!;
    LineEdit _days = null!;
    Button _toggle = null!;

    // Fast-forward state.
    int _targetDay;
    int _totalDays;
    TimeSpeed _speedBefore;
    bool _fastForwarding;

    /// <summary>True while a fast-forward is running (for tests).</summary>
    public bool FastForwarding => _fastForwarding;

    public RivalDebugPanel() => Name = "RivalDebug";

    /// <summary>Gives the panel the way to read the district selected on the map.</summary>
    public RivalDebugPanel WithSelection(Func<string?> selectedDistrict) { _selected = selectedDistrict; return this; }

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 4);
        AddChild(new Label { Name = "DebugRivalsHeader", Text = "DEBUG rivals (the player never sees this)", ThemeTypeVariation = "StatusWarnLabel" });

        _toggle = new Button { Name = "DebugRivalsToggle", ToggleMode = true, ButtonPressed = true, CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        _toggle.Toggled += on => SetRivalsOn(on);
        AddChild(_toggle);

        var ff = new HBoxContainer { Name = "DebugFastForwardRow" };
        ff.AddThemeConstantOverride("separation", 6);
        _days = new LineEdit
        {
            Name = "DebugFastForwardDays", Text = "30", PlaceholderText = "days",
            VirtualKeyboardType = LineEdit.VirtualKeyboardTypeEnum.Number,
            CustomMinimumSize = new Vector2(70, StoneTheme.MinTouchHeight),
        };
        var go = new Button { Name = "DebugFastForward", Text = "Fast-forward days at max speed", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        go.Pressed += () => { if (int.TryParse(_days.Text.Trim(), out int n)) StartFastForward(n); };
        ff.AddChild(_days);
        ff.AddChild(go);
        AddChild(ff);

        // Win and lose conditions (card "Victory and holdings-loss popovers, target picker, rival debug"): eliminate a chosen rival, force a win
        // (every rival falls at once), force the player's no-holdings loss. DEBUG-ONLY (REMOVE).
        _picker = new OptionButton { Name = "DebugRivalPicker", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        AddChild(_picker);
        var elim = new Button { Name = "DebugEliminateRival", Text = "Eliminate the chosen rival", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        elim.Pressed += () => DebugEliminate(SelectedRivalId());
        AddChild(elim);
        var win = new Button { Name = "DebugForceWin", Text = "Force a win (every rival falls)", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        win.Pressed += DebugForceWin;
        AddChild(win);
        var lose = new Button { Name = "DebugForceNoHoldings", Text = "Force the no-holdings loss", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        lose.Pressed += DebugForceNoHoldings;
        AddChild(lose);

        var take = new Button { Name = "DebugRivalTakes", Text = "A rival takes the selected district", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        take.Pressed += () => DebugRivalTakes(_selected());
        AddChild(take);

        var mine = new Button { Name = "DebugPlayerTakes", Text = "You take the selected district", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        mine.Pressed += () => DebugPlayerTakes(_selected());
        AddChild(mine);

        _status = new Label { Name = "DebugFastForwardStatus", ThemeTypeVariation = "StatusWarnLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        AddChild(_status);
        // Day handler failures (a handler that threw on a game day): count and the last error with its stack. Zero in a healthy game.
        _errors = new Label { Name = "DebugHandlerErrors", ThemeTypeVariation = "StatusWarnLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        AddChild(_errors);
        _list = new VBoxContainer { Name = "DebugRivalList" };
        _list.AddThemeConstantOverride("separation", 6);
        AddChild(_list);

        MissionPlay.Changed += OnChanged;
        MissionPlay.RivalsPlanned += OnChanged;
        MissionPlay.SessionBegan += OnSessionBegan;
        VisibilityChanged += Refresh;
        UpdateToggleText();
        Refresh();
    }

    public override void _ExitTree()
    {
        MissionPlay.Changed -= OnChanged;
        MissionPlay.RivalsPlanned -= OnChanged;
        MissionPlay.SessionBegan -= OnSessionBegan;
        VisibilityChanged -= Refresh;
    }

    void OnSessionBegan()
    {
        _fastForwarding = false;
        _toggle.SetPressedNoSignal(true);   // a new game always starts with the rivals on
        UpdateToggleText();
        _status.Text = "";
        Refresh();
    }

    void OnChanged()
    {
        if (IsVisibleInTree()) Refresh();   // the list is rebuilt only while the panel is open
    }

    // ---- the rivals on or off ----

    /// <summary>Turns the rivals on or off: off, they start no new missions (running ones finish). Default on; a new game turns them on.</summary>
    public void SetRivalsOn(bool on)
    {
        if (MissionPlay.Planner is { } p) p.Enabled = on;
        if (_toggle.ButtonPressed != on) _toggle.SetPressedNoSignal(on);
        UpdateToggleText();
        Refresh();
    }

    /// <summary>True when the rivals are on (for tests).</summary>
    public bool RivalsOn => MissionPlay.Planner?.Enabled ?? true;

    void UpdateToggleText() => _toggle.Text = _toggle.ButtonPressed ? "Rivals: ON (tap to turn off)" : "Rivals: OFF (tap to turn on)";

    // ---- fast-forward ----

    /// <summary>
    /// Starts a fast-forward of <paramref name="days"/> game days: the clock goes to its maximum speed and is ticked from
    /// <c>_Process</c> within <see cref="FastForwardFrameBudgetMs"/> per frame, so the app stays responsive; the speed before is restored
    /// at the end. The rivals' planning is finished inside each step, so the result is the same as playing the days normally.
    /// </summary>
    public void StartFastForward(int days)
    {
        if (days <= 0 || _fastForwarding) return;
        var clock = MissionPlay.Clock;
        _speedBefore = clock.Speed;
        clock.Time.Set(TimeSpeed.Double);
        if (clock.Speed != TimeSpeed.Double) { _status.Text = "Cannot fast-forward: the clock is locked (game over)."; return; }
        _totalDays = days;
        _targetDay = clock.Date.DaysSinceStart + days;
        _fastForwarding = true;
        _status.Text = $"Fast-forward: 0 of {days} days";
    }

    public override void _Process(double delta)
    {
        if (_fastForwarding) FastForwardStep(FastForwardFrameBudgetMs);
    }

    /// <summary>Runs fast-forward ticks for up to <paramref name="budgetMs"/> of wall time (at least one tick). Public so a test can step without frames.</summary>
    public void FastForwardStep(double budgetMs)
    {
        if (!_fastForwarding) return;
        var clock = MissionPlay.Clock;
        var sw = Stopwatch.StartNew();
        do
        {
            int remaining = _targetDay - clock.Date.DaysSinceStart;
            if (remaining <= 0 || clock.Speed != TimeSpeed.Double) { FinishFastForward(); return; }
            // 2x is two game days per real second: this many real seconds finish exactly the days still missing.
            double real = Math.Clamp((remaining - clock.DayFraction) / GameClock.Multiplier(TimeSpeed.Double), 0.001, GameClock.MaxTickRealSeconds);
            clock.Tick(real);
            MissionPlay.DrainRivals();
        } while (sw.Elapsed.TotalMilliseconds < budgetMs);
        int done = _totalDays - Math.Max(0, _targetDay - clock.Date.DaysSinceStart);
        _status.Text = $"Fast-forward: {done} of {_totalDays} days";
        if (clock.Date.DaysSinceStart >= _targetDay) FinishFastForward();
    }

    void FinishFastForward()
    {
        _fastForwarding = false;
        var clock = MissionPlay.Clock;
        clock.Time.Set(_speedBefore);   // refused when the game ended meanwhile (locked): stays Paused
        _status.Text = $"Fast-forward done: {_totalDays} days, now {clock.Date}";
        Refresh();
    }

    // ---- win and lose conditions ----

    OptionButton _picker = null!;

    string? SelectedRivalId() =>
        _picker.Selected >= 0 && _picker.Selected < _picker.ItemCount ? _picker.GetItemMetadata(_picker.Selected).AsString() : null;

    /// <summary>Selects a rival in the picker by guild id (for tests).</summary>
    public void SelectRival(string guildId)
    {
        for (int i = 0; i < _picker.ItemCount; i++)
            if (_picker.GetItemMetadata(i).AsString() == guildId) { _picker.Select(i); return; }
    }

    /// <summary>DEBUG-ONLY (REMOVE): eliminates a rival at once (its characters disbanded, holdings removed, control zeroed); when it was the last one standing the game is won.</summary>
    public void DebugEliminate(string? guildId)
    {
        var world = MissionPlay.World;
        var guild = world.FindGuild(guildId);
        if (guild == null || guild.IsPlayer || !guild.IsStanding) return;
        world.Eliminate(guild, EliminationCause.NoHoldings);
        MissionPlay.NotifyChanged();
    }

    /// <summary>DEBUG-ONLY (REMOVE): every rival still standing falls in the same instant, so the player wins (the victory popover).</summary>
    public void DebugForceWin()
    {
        var world = MissionPlay.World;
        using (world.BeginSettle())
            foreach (var r in world.Rivals.Where(r => r.IsStanding).ToList())
                world.Eliminate(r, EliminationCause.NoHoldings);
        MissionPlay.NotifyChanged();
    }

    /// <summary>DEBUG-ONLY (REMOVE): the player's guild loses its holdings and is eliminated (the no-holdings popover).</summary>
    public void DebugForceNoHoldings()
    {
        var world = MissionPlay.World;
        if (!world.Player.IsStanding) return;
        world.Eliminate(world.Player, EliminationCause.NoHoldings);
        MissionPlay.NotifyChanged();
    }

    // ---- DEBUG hooks the headless integration scripts drive (tests/integration/victory_and_targets.gd); no button, same removal as the panel ----

    /// <summary>The guild ids of the rivals, in guild list order.</summary>
    public string[] DebugRivalIds() => MissionPlay.World.Rivals.Select(r => r.Id).ToArray();

    /// <summary>The district of a guild's Headquarters ("" when it has none).</summary>
    public string DebugHeadquartersOf(string guildId) => MissionPlay.World.FindGuild(guildId)?.Headquarters?.DistrictId ?? "";

    /// <summary>Sets the player's intel in a district to a level 0 to 5 (the map and action pane follow).</summary>
    public void DebugSetPlayerIntel(string districtId, int level)
    {
        var world = MissionPlay.World;
        if (world.Map.Find(districtId) == null) return;
        world.SetIntel(world.Player.Id, districtId, Math.Clamp(level, 0, world.Settings.IntelMax));
        MissionPlay.NotifyChanged();
    }

    /// <summary>Gives every character of a guild a skill at level 1 or better (a random New Game roster may lack the skill a mission needs).</summary>
    public void DebugGrantSkill(string guildId, string skill, int level = 2)
    {
        var guild = MissionPlay.World.FindGuild(guildId);
        if (guild == null) return;
        foreach (var c in guild.Characters)
        {
            var p = c.Agent.Progress;
            var skills = p.SkillLevels.ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal);
            if (!skills.TryGetValue(skill, out int have) || have < level) skills[skill] = level;
            c.Agent.Progress = new CharacterProgression(p.Level, p.MissionsAttempted, p.MissionsSucceeded, p.ExperienceSinceLevelUp, p.PendingLevelUps, skills);
        }
        MissionPlay.NotifyChanged();
    }

    /// <summary>Adds a holding of a kind to a rival in a district (so a district has two targets).</summary>
    public void DebugAddRivalHolding(string guildId, string kind, string districtId)
    {
        var world = MissionPlay.World;
        var guild = world.FindGuild(guildId);
        if (guild == null || world.Map.Find(districtId) == null || guild.HasHolding(kind, districtId)) return;
        world.AddHolding(guildId, new Holding(Holding.IdFor(guildId, kind, districtId), kind, kind, districtId));
        MissionPlay.NotifyChanged();
    }

    /// <summary>
    /// Makes a rival run a target mission now (it gets intel 5 in the district and the skill the mission needs, an idle team, and a forced 100 chance): Root Out
    /// Enemy Holding against a holding of <paramref name="victimId"/> (the first of kind <paramref name="holdingKind"/> in the district, or any when ""), or Call in Hit
    /// against its first character located there. Returns whether the mission started. Turn the rivals off first so they do not use the characters.
    /// </summary>
    public bool DebugRivalAttacks(string attackerId, string missionId, string victimId, string districtId, string holdingKind = "")
    {
        var world = MissionPlay.World;
        var runner = MissionPlay.Planner?.RunnerOf(attackerId);
        var attacker = world.FindGuild(attackerId);
        var def = MissionPlay.Catalogue.Find(missionId);
        var district = world.Map.Find(districtId);
        if (runner == null || attacker == null || def == null || district == null) return false;
        world.SetIntel(attackerId, districtId, world.Settings.IntelMax);
        foreach (var req in def.Requirements) DebugGrantSkill(attackerId, req.Skill, req.MinLevel);
        var target = MissionTargets.Valid(world, attackerId, def, districtId).FirstOrDefault(t => t.GuildId == victimId
            && (holdingKind == "" || def.NeedsTarget != MissionDef.TargetHolding || world.FindGuild(victimId)!.Holdings.Any(h => h.Id == t.HoldingId && h.Kind == holdingKind)));
        if (target == null) return false;
        var team = attacker.Characters.Where(c => c.Agent.Status.IsAvailable).Take(Math.Max(def.TeamMin, 1)).Select(c => c.Agent).ToList();
        runner.DebugForcedChance = 100;
        var result = runner.Start(def, team, new MissionDistrict(districtId, district.DistrictType), MissionPlay.Today, target);
        MissionPlay.NotifyChanged();
        return result.Started;
    }

    /// <summary>
    /// DEBUG hook for the Events tests: a rival starts a mission that needs no target (its skills are granted, an idle team of the mission's minimum size,
    /// a forced success chance of 100 or 0) in a district; it completes after the mission's days like any other. Returns whether it started. Turn the rivals off first.
    /// </summary>
    public bool DebugRivalRuns(string attackerId, string missionId, string districtId, bool succeeds)
    {
        var world = MissionPlay.World;
        var runner = MissionPlay.Planner?.RunnerOf(attackerId);
        var attacker = world.FindGuild(attackerId);
        var def = MissionPlay.Catalogue.Find(missionId);
        var district = world.Map.Find(districtId);
        if (runner == null || attacker == null || def == null || district == null) return false;
        foreach (var req in def.Requirements) DebugGrantSkill(attackerId, req.Skill, req.MinLevel);
        var team = attacker.Characters.Where(c => c.Agent.Status.IsAvailable).Take(Math.Max(def.TeamMin, 1)).Select(c => c.Agent).ToList();
        runner.DebugForcedChance = succeeds ? 100 : 0;
        var result = runner.Start(def, team, new MissionDistrict(districtId, district.DistrictType), MissionPlay.Today);
        MissionPlay.NotifyChanged();
        return result.Started;
    }

    // ---- a rival takes a district ----

    /// <summary>
    /// DEBUG-ONLY (REMOVE): the first rival still in play takes all the control of a district (zero-sum, from every other guild, the
    /// player included), as if it had won it. Lets the map's "last known information" and "you lost it" rules be seen at once.
    /// </summary>
    public void DebugRivalTakes(string? districtId)
    {
        var world = MissionPlay.World;
        if (districtId == null || world.Map.Find(districtId) == null) return;
        var rival = world.Rivals.FirstOrDefault(r => !r.IsEliminated);
        if (rival == null) return;
        world.ChangeControl(rival.Id, districtId, world.Settings.ControlMax);
        MissionPlay.NotifyChanged();
    }

    /// <summary>The planner's own cost counters as text for the headless performance script: days handled, mean and worst runner day, worst frame of planning, and its frame budget.</summary>
    public string PlannerStats()
    {
        var p = MissionPlay.Planner;
        return p == null ? "no planner" : string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "days={0} runner_mean_us={1:F1} runner_worst_us={2:F1} planning_worst_frame_us={3:F1} frame_budget_us={4}",
            p.DaysHandled, p.MeanDayMicroseconds, p.MaxDayMicroseconds, p.MaxPumpMicroseconds, MissionPlay.RivalFrameBudgetMicroseconds);
    }

    /// <summary>Counters for the headless soak script (long_soak.gd) as key=value text: the date, the planner's days and started rival missions, the day handler failures, the world state, the player's gold and Headquarters district.</summary>
    public string SoakStats()
    {
        var clock = MissionPlay.Clock;
        var p = MissionPlay.Planner;
        var w = MissionPlay.World;
        int started = p == null ? 0 : w.Rivals.Sum(r => p.StartedBy(r.Id));
        return string.Format(System.Globalization.CultureInfo.InvariantCulture,
            "day={0} planner_days={1} rival_started={2} handler_failures={3} over={4} gold={5} hq={6} standing={7}",
            clock.Date.DaysSinceStart, p?.DaysHandled ?? 0, started, clock.HandlerFailures, w.IsOver ? 1 : 0, MissionPlay.Gold,
            w.Player.Headquarters?.DistrictId ?? "", w.StandingGuilds.Count());
    }

    /// <summary>DEBUG-ONLY (REMOVE): the player takes all the control of a district (zero-sum, from every rival), to try the month-end card with many income lines.</summary>
    public void DebugPlayerTakes(string? districtId)
    {
        var world = MissionPlay.World;
        if (districtId == null || world.Map.Find(districtId) == null) return;
        world.ChangeControl(world.Player.Id, districtId, world.Settings.ControlMax);
        MissionPlay.NotifyChanged();
    }

    // ---- the list ----

    /// <summary>The text of one rival's block: goal, gold, infamy (rivals have it like the player, owner 2026-12-30; no other effect yet), characters, districts held, current missions. DEBUG-ONLY: shows the hidden goal.</summary>
    public static string DescribeRival(WorldState world, GuildRecord rival)
    {
        var held = world.Districts.Where(d => world.HolderOf(d.Id)?.Id == rival.Id).Select(d => d.Name).ToList();
        var chars = rival.Characters.Select(c => $"{c.Name} ({c.Agent.Status.Kind})").ToList();
        var missions = MissionPlay.Planner?.RunnerOf(rival.Id)?.Active
            .Select(m => $"{m.Mission.Name} in {world.Map.Find(m.District.Id)?.Name ?? m.District.Id}, {m.Team.Count} char, until {m.FinishDate}").ToList()
            ?? new List<string>();
        string eliminated = rival.Elimination is { } why ? $"  ELIMINATED ({why})" : rival.IsEliminated ? "  ELIMINATED" : "";
        var holdings = rival.Holdings.Select(h => $"{h.Kind} in {world.Map.Find(h.DistrictId)?.Name ?? h.DistrictId}").ToList();
        int intel = world.Districts.Count(d => world.IntelOf(rival.Id, d.Id) > 0);
        return $"{rival.Name}: goal {rival.Goal}, gold {rival.Gold:N0}, infamy {rival.Infamy}{eliminated}\n"
            + $"  characters ({chars.Count}): {(chars.Count == 0 ? "none" : string.Join(", ", chars))}\n"
            + $"  holdings ({holdings.Count}): {(holdings.Count == 0 ? "none" : string.Join(", ", holdings))}\n"
            + $"  intel in {intel} districts\n"
            + $"  districts held ({held.Count}): {(held.Count == 0 ? "none" : string.Join(", ", held))}\n"
            + $"  missions ({missions.Count}): {(missions.Count == 0 ? "none" : string.Join("; ", missions))}";
    }

    /// <summary>Rebuilds the list from the world (one label per rival, named DebugRival_&lt;guild id&gt;).</summary>
    public void Refresh()
    {
        if (_list == null) return;
        var clock = MissionPlay.Clock;
        _errors.Text = clock.LastHandlerFailure is { } f
            ? $"Day handler errors: {clock.HandlerFailures}. Last on {f.Date}: {f.Error}"
            : "Day handler errors: 0";
        var world = MissionPlay.World;
        var rivals = world.Rivals.ToList();
        // Reuse labels when the rival set is unchanged so a daily refresh allocates little.
        var existing = _list.GetChildren().OfType<Label>().ToList();
        if (existing.Count != rivals.Count || !existing.Select(l => l.Name.ToString()).SequenceEqual(rivals.Select(r => "DebugRival_" + r.Id)))
        {
            foreach (var c in existing) { _list.RemoveChild(c); c.QueueFree(); }
            existing = rivals.Select(r =>
            {
                var l = new Label { Name = "DebugRival_" + r.Id, AutowrapMode = TextServer.AutowrapMode.WordSmart };
                _list.AddChild(l);
                return l;
            }).ToList();
        }
        for (int i = 0; i < rivals.Count; i++) existing[i].Text = DescribeRival(world, rivals[i]);
        // The picker of the elimination button follows the rival set (the choice is kept by guild id).
        string? keep = SelectedRivalId();
        bool same = _picker.ItemCount == rivals.Count;
        for (int i = 0; same && i < rivals.Count; i++) same = _picker.GetItemMetadata(i).AsString() == rivals[i].Id;
        if (!same)
        {
            _picker.Clear();
            foreach (var r in rivals) { _picker.AddItem(r.Name); _picker.SetItemMetadata(_picker.ItemCount - 1, r.Id); }
            if (keep != null) SelectRival(keep);
            else if (_picker.ItemCount > 0) _picker.Select(0);
        }
    }
}
// ---- END DEBUG-ONLY ----
