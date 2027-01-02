using System;
using System.Collections.Generic;
using System.Linq;
using AdventurersGuild.Core;
using AdventurersGuild.Missions;
using AdventurersGuild.Mock;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Map;

/// <summary>
/// Glue for the Map tab: loads the district file, turns MOCK state into display data for the
/// renderer, builds the legend strip and fills the action pane when a district is tapped.
/// </summary>
public partial class MapScreen : Control
{
    MapView _view = null!;
    ActionPaneView _pane = null!;
    string? _shownId;

    public override void _Ready()
    {
        _view = GetNode<MapView>("%MapArea");
        _pane = GetNode<ActionPaneView>("%ActionContent");

        var json = Godot.FileAccess.GetFileAsString(MockData.DistrictFile);
        if (string.IsNullOrEmpty(json))
        {
            GD.PushError($"City map: cannot read {MockData.DistrictFile}");
            return;
        }
        CityMap map;
        try
        {
            map = CityMap.FromJson(json);
        }
        catch (FormatException e)
        {
            GD.PushError(e.Message);
            return;
        }

        var display = BuildDisplay(map);
        _view.Configure(map, display);
        FocusStart();
        _view.DistrictSelected += OnDistrictSelected;
        _pane.MissionChosen += OnMissionChosen;
        MissionPlay.Finished += OnMissionFinished;
        MissionPlay.Changed += OnSessionChanged;
        MissionPlay.SessionBegan += OnSessionBegan;
        BuildLegend(GetNode<Container>("%LegendRow"));
        if (OS.IsDebugBuild()) AddDebugPanel();   // DEBUG-ONLY, remove with the debug panel
    }

    public override void _ExitTree()
    {
        if (_view != null) _view.DistrictSelected -= OnDistrictSelected;
        if (_pane != null) _pane.MissionChosen -= OnMissionChosen;
        MissionPlay.Finished -= OnMissionFinished;
        MissionPlay.Changed -= OnSessionChanged;
        MissionPlay.SessionBegan -= OnSessionBegan;
    }

    /// <summary>
    /// Start at zoom 1 (MOCK choice) centred on the player's starting territory (chosen, owner may change), so the player sees where
    /// they are; the rest of the city is mostly unknown.
    /// </summary>
    void FocusStart()
    {
        if (_view.Map == null) return;
        var world = MissionPlay.World;
        var home = world.Player.Territories.Count > 0 ? _view.Map.Find(world.Player.Territories[0]) : null;
        home ??= world.Player.Headquarters is { } hq ? _view.Map.Find(hq.DistrictId) : null;
        if (home != null) _view.FocusMap(new Vector2((float)home.Label.X, (float)home.Label.Y), 1.0);
    }

    /// <summary>A new game began: redraw from the new world, focus on its starting territory and clear the district panel.</summary>
    void OnSessionBegan()
    {
        // The world's city may be another map than the one shown (a New Game on a custom city): switch to it.
        var worldMap = MissionPlay.World.Map;
        if (_view.Map == null || _view.Map.Id != worldMap.Id)
        {
            _view.Configure(worldMap, BuildDisplay(worldMap));
            _shownId = null;
        }
        _view.UpdateDisplay(BuildDisplay(_view.Map!));
        FocusStart();
        _shownId = null;
        _pane.ShowOverview();
        UpdateDebug();
    }

    /// <summary>Opens the assignment dialog over the safe-area container (or the topmost control).</summary>
    void OnMissionChosen(string mission, string districtName) => OpenMissionDialog(mission, _shownId);

    /// <summary>
    /// Opens the assignment dialog for a mission in a district, as tapping the mission in the district's list does.
    /// Also lets a test open a mission that no district lists in the MOCK data (availability stays MOCK; this adds none).
    /// </summary>
    public void OpenMissionDialog(string mission, string? districtId)
    {
        var def = MissionPlay.Find(mission);
        var district = districtId == null ? null : _view.Map?.Find(districtId);
        if (def == null || district == null)
        {
            GD.PushError($"Mission '{mission}' has no definition in the mission catalogue, or no district is selected.");
            return;
        }
        Control host = Owner?.GetNodeOrNull<Control>("%Safe") ?? TopControl();
        MissionDialog.Open(host, def, district.Id, district.Name, district.DistrictType);
    }

    /// <summary>A mission lost control in a district: redraw the map and, when that district is open, its panel (MOCK control values).</summary>
    void OnMissionFinished(MissionResult result)
    {
        UpdateDebugRolls();   // DEBUG-ONLY: the forced values last for one mission
        if (_view.Map == null || (result.ControlLost <= 0 && !result.Success)) return;   // control lost, or a success that may have raised intel
        _view.UpdateDisplay(BuildDisplay(_view.Map));
        if (_shownId == result.DistrictId) OnDistrictSelected(result.DistrictId);
    }

    /// <summary>
    /// The session changed (a new game began, a day passed): redraw the map from the world. The scene's children are ready
    /// before <see cref="MissionPlay.Begin"/> runs, so the first draw may be of the previous world.
    /// </summary>
    void OnSessionChanged()
    {
        // Until SessionBegan swaps the map, a New Game on another city leaves the old map here: the world cannot describe its districts.
        if (_view.Map == null || _view.Map.Id != MissionPlay.World.Map.Id) return;
        _view.UpdateDisplay(BuildDisplay(_view.Map));
        // Rivals change who holds districts and move: when what the player may see of the open district changed (its holder, control, intel, rival contents or the
        // "last known" date), its panel is shown again; otherwise it is left alone (no scroll jump, no dialog disturbed).
        if (_shownId != null && _view.Map.Find(_shownId) is { } open && _shownSig != ActionPaneView.Signature(MissionPlay.ViewOf(open)))
            OnDistrictSelected(_shownId);
    }

    string _shownSig = "";

    Control TopControl()
    {
        Control top = this;
        while (top.GetParent() is Control p) top = p;
        return top;
    }

    void OnDistrictSelected(string id)
    {
        var d = _view.Map?.Find(id);
        if (d == null) return;
        var view = MissionPlay.ViewOf(d);
        _shownId = id;
        _shownSig = ActionPaneView.Signature(view);
        _pane.ShowDistrict(d, view);
    }

    static Dictionary<string, DistrictDisplay> BuildDisplay(CityMap map)
    {
        var result = new Dictionary<string, DistrictDisplay>();
        var world = MissionPlay.World;
        foreach (var d in map.Districts)
        {
            var v = MissionPlay.ViewOf(d);
            // The intel rule decides what is drawn: Unknown until you own the district or have intel there.
            if (v.Visibility is not DistrictVisibility.Known k)
            {
                result[d.Id] = new DistrictDisplay(DisplayOwner.Unknown, Colors.Black, 0, MockData.ControlMax, false, null, v.IsHeadquarters,
                    v.Holdings.Any(h => h.Kind == Holding.StorehouseKind), v.Holdings.Any(h => h.Kind == Holding.SafehouseKind));
                continue;
            }
            var guild = world.FindGuild(k.OwnerGuildId);
            var (owner, color) = guild switch
            {
                { IsPlayer: true } => (DisplayOwner.You, new Color(guild.ColorId)),
                not null => (DisplayOwner.Rival, new Color(guild.ColorId)),
                _ => (DisplayOwner.Neutral, Colors.Transparent),
            };
            string? age = k.AgeDays > 0 ? new GameDate(world.Today.DaysSinceStart - k.AgeDays).ToString() : null;
            result[d.Id] = new DistrictDisplay(
                owner, color, k.Control, MockData.ControlMax,
                owner == DisplayOwner.You && k.Control >= MockData.ControlThreshold,
                age, v.IsHeadquarters,
                v.Holdings.Any(h => h.Kind == Holding.StorehouseKind), v.Holdings.Any(h => h.Kind == Holding.SafehouseKind));
        }
        return result;
    }

    // ---- DEBUG-ONLY (REMOVE: debug panel for the New Game seed and intel; see docs/features/new-game.md) ----
    // Debug builds only (OS.IsDebugBuild); never shown in a release export. A collapsed "DEBUG" toggle under the action pane opens
    // the seed of the running game, a field and buttons to start a new game with a typed or fixed seed, and a button that sets
    // intel to 1 in the selected district.

    /// <summary>The fixed seed of the DEBUG "fixed seed" button (MOCK, same as the legacy world seed).</summary>
    public const int DebugFixedSeed = MockData.WorldSeed;

    VBoxContainer? _debugBody;
    Label? _debugSeed;
    LineEdit? _debugInput;

    void AddDebugPanel()
    {
        var host = _pane.GetParent()?.GetParent() as Container;   // PaneBox
        if (host == null) return;
        var box = new VBoxContainer { Name = "DebugPanel" };
        var toggle = new Button { Name = "DebugToggle", Text = "DEBUG ▸", ToggleMode = true, CustomMinimumSize = new Vector2(0, 28) };
        toggle.AddThemeColorOverride("font_color", StoneTheme.Warn);
        box.AddChild(toggle);
        _debugBody = new VBoxContainer { Name = "DebugBody", Visible = false };
        _debugBody.AddThemeConstantOverride("separation", 4);
        _debugSeed = new Label { Name = "DebugSeedLabel", ThemeTypeVariation = "StatusWarnLabel" };
        _debugBody.AddChild(_debugSeed);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 6);
        _debugInput = new LineEdit
        {
            Name = "DebugSeedInput",
            PlaceholderText = "seed",
            VirtualKeyboardType = LineEdit.VirtualKeyboardTypeEnum.Number,
            CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        var start = new Button { Name = "DebugNewGameSeed", Text = "New game", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        start.Pressed += () => { if (int.TryParse(_debugInput.Text.Trim(), out int s)) DebugNewGame(s); };
        var fixedSeed = new Button { Name = "DebugNewGameFixed", Text = $"Seed {DebugFixedSeed}", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        fixedSeed.Pressed += () => DebugNewGame(DebugFixedSeed);
        row.AddChild(_debugInput);
        row.AddChild(start);
        row.AddChild(fixedSeed);
        _debugBody.AddChild(row);
        var intel = new Button { Name = "DebugIntelOne", Text = "Set intel to 1 in the selected district", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        intel.Pressed += () => DebugSetIntel(_shownId);
        _debugBody.AddChild(intel);
        // DEBUG-ONLY (REMOVE): set the player's intel in the selected district to 0 to 5, to see what each level shows (card "Events screen, intel panes by level").
        _debugBody.AddChild(new Label { Name = "DebugIntelLabel", Text = "DEBUG intel in the selected district:", ThemeTypeVariation = "StatusWarnLabel" });
        var levels = new HBoxContainer { Name = "DebugIntelRow" };
        levels.AddThemeConstantOverride("separation", 4);
        for (int level = 0; level <= MockData.IntelPipCount; level++)
        {
            int l = level;
            var b = new Button { Name = "DebugIntel" + level, Text = level.ToString(), CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            b.Pressed += () => DebugSetIntelLevel(_shownId, l);
            levels.AddChild(b);
        }
        _debugBody.AddChild(levels);
        AddDebugRollControls(_debugBody);
        _debugBody.AddChild(new RivalDebugPanel().WithSelection(() => _shownId));   // DEBUG-ONLY (REMOVE): rivals, fast-forward, rivals on/off
        // Look of the map: the coastal city (default) or the flat placeholder renderer kept for comparison.
        var flat = new Button { Name = "DebugFlatMap", Text = "Flat map renderer", ToggleMode = true, CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        flat.Toggled += on => _view.UseFlatRenderer(on);
        _debugBody.AddChild(flat);
        box.AddChild(_debugBody);
        toggle.Toggled += on => { _debugBody.Visible = on; toggle.Text = on ? "DEBUG ▾" : "DEBUG ▸"; };
        host.AddChild(box);
        UpdateDebug();
    }

    // DEBUG-ONLY (REMOVE with the debug panel): force the success chance (0 or 100) and the failure score of the NEXT mission to
    // resolve, so every outcome can be tried on a phone. Backed by MissionRunner.DebugForcedChance / DebugForcedScore (Core).
    Label? _debugRolls;
    LineEdit? _debugScoreInput;

    void AddDebugRollControls(VBoxContainer body)
    {
        _debugRolls = new Label { Name = "DebugRollsLabel", ThemeTypeVariation = "StatusWarnLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        body.AddChild(_debugRolls);
        var chance = new HBoxContainer { Name = "DebugChanceRow" };
        chance.AddThemeConstantOverride("separation", 6);
        foreach (var (name, text, value) in new (string, string, int)[] { ("DebugChance0", "Chance 0", 0), ("DebugChance100", "Chance 100", 100), ("DebugChanceClear", "Chance auto", -1) })
        {
            var b = new Button { Name = name, Text = text, CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            int v = value;
            b.Pressed += () => DebugForceChance(v);
            chance.AddChild(b);
        }
        body.AddChild(chance);
        var score = new HBoxContainer { Name = "DebugScoreRow" };
        score.AddThemeConstantOverride("separation", 6);
        _debugScoreInput = new LineEdit
        {
            Name = "DebugScoreInput",
            PlaceholderText = "score 0-100",
            VirtualKeyboardType = LineEdit.VirtualKeyboardTypeEnum.Number,
            CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        var set = new Button { Name = "DebugScoreSet", Text = "Force score", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        set.Pressed += () => { if (int.TryParse(_debugScoreInput.Text.Trim(), out int s)) DebugForceScore(s); };
        var clear = new Button { Name = "DebugScoreClear", Text = "Score auto", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        clear.Pressed += () => DebugForceScore(-1);
        score.AddChild(_debugScoreInput);
        score.AddChild(set);
        score.AddChild(clear);
        body.AddChild(score);
        var holdings = new HBoxContainer { Name = "DebugHoldingRow" };
        holdings.AddThemeConstantOverride("separation", 6);
        foreach (var (name, kind) in new[] { ("DebugAddStorehouse", Holding.StorehouseKind), ("DebugAddSafehouse", Holding.SafehouseKind) })
        {
            var b = new Button { Name = name, Text = $"Give {kind} here", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            string k = kind;
            b.Pressed += () => DebugAddHolding(k, _shownId);
            holdings.AddChild(b);
        }
        body.AddChild(holdings);
        UpdateDebugRolls();
    }

    /// <summary>
    /// DEBUG-ONLY (REMOVE): gives the player a Storehouse or Safehouse in a district without running the Establish mission (the MOCK
    /// roster has nobody with Streetwise, which Establish Safehouse needs), so the Safehouse bonus can be seen on a phone.
    /// Does nothing when the player already has that kind there.
    /// </summary>
    public void DebugAddHolding(string kind, string? districtId)
    {
        if (districtId == null || _view.Map?.Find(districtId) == null) return;
        var world = MissionPlay.World;
        if (world.Player.HasHolding(kind, districtId)) return;
        world.AddHolding(world.Player.Id, new Holding(Holding.IdFor(world.Player.Id, kind, districtId), kind, kind, districtId));
        _view.UpdateDisplay(BuildDisplay(_view.Map));
        if (_shownId == districtId) OnDistrictSelected(districtId);
    }

    /// <summary>
    /// DEBUG-ONLY (REMOVE): the player loses the Headquarters but stays standing (a Safehouse is added in its district first), so the
    /// Headquarters income (80 gold a month, docs/features/guild-assets.md) stops and a month end can drop the whole roster for pay.
    /// Does nothing without a Headquarters.
    /// </summary>
    public void DebugLoseHeadquarters()
    {
        var world = MissionPlay.World;
        var hq = world.Player.Headquarters;
        if (hq == null) return;
        if (!world.Player.HasHolding(Holding.SafehouseKind, hq.DistrictId))
            world.AddHolding(world.Player.Id, new Holding(Holding.IdFor(world.Player.Id, Holding.SafehouseKind, hq.DistrictId), Holding.SafehouseKind, Holding.SafehouseKind, hq.DistrictId));
        world.DestroyHolding(world.Player.Id, hq.Id);
        if (_view.Map != null) _view.UpdateDisplay(BuildDisplay(_view.Map));
        MissionPlay.NotifyChanged();
    }

    /// <summary>DEBUG-ONLY (REMOVE): sets the success chance (0 or 100, or any 0 to 100) of the next mission to resolve; a negative value clears it.</summary>
    public void DebugForceChance(int chance)
    {
        MissionPlay.Runner.DebugForcedChance = chance < 0 ? null : chance;
        UpdateDebugRolls();
    }

    /// <summary>DEBUG-ONLY (REMOVE): sets the failure score (0 to 100, before the Safehouse bonus) of the next mission to resolve; a negative value clears it.</summary>
    public void DebugForceScore(int score)
    {
        MissionPlay.Runner.DebugForcedScore = score < 0 ? null : score;
        UpdateDebugRolls();
    }

    void UpdateDebugRolls()
    {
        if (_debugRolls == null) return;
        var r = MissionPlay.Runner;
        _debugRolls.Text = "DEBUG next mission: chance " + (r.DebugForcedChance?.ToString() ?? "auto") + ", failure score " + (r.DebugForcedScore?.ToString() ?? "random");
    }

    void UpdateDebug()
    {
        UpdateDebugRolls();
        if (_debugSeed == null) return;
        _debugSeed.Text = $"DEBUG: New Game seed {MissionPlay.World.Seed}" + (MissionPlay.Generated ? "" : " (legacy MOCK start)");
        if (_debugInput != null && _debugInput.Text == "") _debugInput.Text = MissionPlay.World.Seed.ToString();
    }

    /// <summary>DEBUG-ONLY (REMOVE): starts a new game with this seed by reloading the main scene (the same path as New Game).</summary>
    public void DebugNewGame(int seed)
    {
        MockData.PendingSeed = seed;
        GetTree().ChangeSceneToFile(Title.TitleScreen.MainScene);
    }

    /// <summary>DEBUG-ONLY (REMOVE): like <see cref="DebugNewGame"/> with this starting gold and this many starting characters per guild, for scripts written for a larger start.</summary>
    public void DebugNewGameWith(int seed, int gold, int recruits)
    {
        MockData.PendingSettings = MockData.DefaultSettings(seed) with { StartingGold = gold, StartingRecruits = recruits };
        GetTree().ChangeSceneToFile(Title.TitleScreen.MainScene);
    }

    /// <summary>DEBUG-ONLY (REMOVE): sets the player's control in a district (0 to the maximum, zero-sum) and redraws; the headless perk test holds a district with it.</summary>
    public void DebugSetControl(string? districtId, int control)
    {
        if (districtId == null || !OS.IsDebugBuild()) return;
        var world = MissionPlay.World;
        int own = world.ControlOf(world.Player.Id, districtId);
        world.ChangeControl(world.Player.Id, districtId, Math.Clamp(control, 0, world.Settings.ControlMax) - own);   // zero-sum: a rival's control there drops when the player's rises
        MissionPlay.NotifyChanged();   // the screens that show a perk's price (wages, fees) re-read it, as a finished mission would make them
        if (_view.Map == null) return;
        _view.UpdateDisplay(BuildDisplay(_view.Map));
        if (_shownId == districtId) OnDistrictSelected(districtId);
    }

    /// <summary>DEBUG-ONLY (REMOVE): sets the player's infamy (0 to 10) directly; the headless stealthy-mission test reads the chance line at several values.</summary>
    public void DebugSetInfamy(int infamy)
    {
        if (!OS.IsDebugBuild()) return;
        var guild = MissionPlay.Runner.Guild;
        guild.ChangeInfamy(Math.Clamp(infamy, 0, GuildState.InfamyMax) - guild.Infamy);
    }

    /// <summary>DEBUG-ONLY (REMOVE): sets the player's intel to 1 in a district (takes the snapshot) and redraws.</summary>
    public void DebugSetIntel(string? districtId)
    {
        if (districtId == null) return;
        var world = MissionPlay.World;
        if (world.IntelOf(districtId) < 1) world.RaiseIntel(districtId, 1 - world.IntelOf(districtId), MissionPlay.Today);
        if (_view.Map == null) return;
        _view.UpdateDisplay(BuildDisplay(_view.Map));
        if (_shownId == districtId) OnDistrictSelected(districtId);
    }

    /// <summary>
    /// DEBUG-ONLY (REMOVE): sets the player's intel in a district to a level 0 to 5 and redraws. Going up goes through RaiseIntel (so the owner snapshot
    /// is taken, as a Gather Intel would); going down just sets the level (nothing lowers intel in the game yet).
    /// </summary>
    public void DebugSetIntelLevel(string? districtId, int level)
    {
        if (districtId == null || _view.Map == null) return;
        var world = MissionPlay.World;
        level = Mathf.Clamp(level, 0, world.Settings.IntelMax);
        int now = world.IntelOf(districtId);
        if (level > now) world.RaiseIntel(districtId, level - now, MissionPlay.Today);
        else world.SetIntel(districtId, level);
        _view.UpdateDisplay(BuildDisplay(_view.Map));
        OnDistrictSelected(districtId);
    }
    // ---- END DEBUG-ONLY ----

    /// <summary>
    /// Selects a district and centres the map on it (the Events screen: a tap on an entry), keeping the zoom. The action pane shows the district.
    /// Does nothing for an unknown id.
    /// </summary>
    public void ShowDistrict(string districtId)
    {
        var d = _view.Map?.Find(districtId);
        if (d == null) return;
        _view.FocusMap(new Vector2((float)d.Label.X, (float)d.Label.Y), _view.ZoomScale);
        _view.Select(districtId);
    }

    static void BuildLegend(Container row)
    {
        AddEntry(row, "You", new Color(MockData.PlayerColor));
        foreach (var r in MockData.Rivals)
            AddEntry(row, r.Name, new Color(r.ColorId));
        var hint = new Label { Text = "hatched: old report" };
        hint.AddThemeFontSizeOverride("font_size", 11);
        hint.AddThemeColorOverride("font_color", new Color(0.85f, 0.8f, 0.69f, 0.7f));
        row.AddChild(hint);
    }

    static void AddEntry(Container row, string text, Color color)
    {
        var item = new HBoxContainer { Name = "Legend_" + text.Replace(' ', '_') };
        item.AddThemeConstantOverride("separation", 3);
        var swatch = new Panel { CustomMinimumSize = new Vector2(10, 10), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        swatch.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = color,
            BorderColor = Colors.Black,
            BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
        });
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 11);
        item.AddChild(swatch);
        item.AddChild(label);
        row.AddChild(item);
    }
}
