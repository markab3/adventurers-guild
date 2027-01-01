using System;
using System.Collections.Generic;
using System.Globalization;
using AdventurersGuild.Core;
using AdventurersGuild.Mock;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild.Title;

/// <summary>
/// The New Game settings screen (docs/features/new-game.md): enemy guilds, map, starting gold, starting recruits and the seed,
/// exactly the owner-stated list. Title -> New Game -> this screen -> Start (generates the world from these values and the
/// seed shown, then enters the map) or Back (the title). All limits are MOCK (<see cref="NewGameSettings"/>).
/// A value out of range is clamped and a stone-style message says why. Start and Back are pinned below the
/// scrolling content; when the on-screen keyboard is up the whole screen shrinks above it, so Start stays reachable and the
/// focused field is scrolled into view. Chosen UI, owner may change.
/// </summary>
public partial class NewGameScreen : Control
{
    public const string Scene = "res://scenes/new_game_settings.tscn";

    NewGameContent _content = null!;
    int _enemies = NewGameSettings.DefaultEnemyGuildCount;
    string _mapId = "";
    int _gold = NewGameSettings.DefaultStartingGold;
    int _recruits = NewGameSettings.DefaultStartingRecruits;
    int _randomSeed;
    string _seedText = "";

    Label _enemiesValue = null!, _recruitsValue = null!, _seedLabel = null!, _message = null!;
    LineEdit _goldEdit = null!, _seedEdit = null!;
    Button _enemiesMinus = null!, _enemiesPlus = null!, _recruitsMinus = null!, _recruitsPlus = null!;
    ScrollContainer _scroll = null!;
    MarginContainer _frame = null!;
    readonly Dictionary<string, Button> _mapButtons = new();
    readonly ButtonGroup _mapGroup = new();
    bool _building = true;

    /// <summary>The settings as the screen shows them right now: always in range, with the seed that will be used.</summary>
    public NewGameSettings Settings => new NewGameSettings(_enemies, _mapId, _gold, _recruits, SeedInUse).Clamped(_content);

    /// <summary>Id of the map selected now (a method so a GDScript test can read it).</summary>
    public string SelectedMapId() => _mapId;

    /// <summary>The seed that will be used: the typed seed (digits as that number, other text hashed) or the random one shown.</summary>
    public int SeedInUse => SeedText.ToSeed(_seedText) ?? _randomSeed;

    /// <summary>The validation message showing now (empty when none).</summary>
    public string MessageText => _message.Text;

    public override void _Ready()
    {
        Theme = StoneTheme.Build();
        MockData.ReloadMaps();   // custom city files copied in since the last look appear in the list (docs/city-files.md)
        _content = MockData.NewGameContent;
        _mapId = _content.Maps.DefaultMapId;
        _randomSeed = NewGameSettings.RandomSeed();

        var bg = new ColorRect { Name = "Background", Color = new Color(0.2f, 0.18f, 0.15f), MouseFilter = MouseFilterEnum.Ignore };
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(bg);

        _frame = new MarginContainer { Name = "Frame" };
        _frame.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_frame);

        var column = new VBoxContainer { Name = "Column" };
        column.AddThemeConstantOverride("separation", 10);
        _frame.AddChild(column);

        var plaque = new PanelContainer { Name = "Plaque" };
        var heading = new Label
        {
            Name = "HeadingLabel", Text = "New Game", ThemeTypeVariation = "HeadingLabel",
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        heading.AddThemeFontSizeOverride("font_size", 26);
        plaque.AddChild(heading);
        column.AddChild(plaque);

        _scroll = new StoneScroll { Name = "Scroll", SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        column.AddChild(_scroll);
        var content = new VBoxContainer { Name = "Content", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        content.AddThemeConstantOverride("separation", 10);
        _scroll.AddChild(content);

        // Enemy guilds.
        var guilds = Section(content, "Enemy guilds");
        (_enemiesMinus, _enemiesValue, _enemiesPlus) = Stepper(guilds, "Enemies", () => SetEnemies(_enemies - 1), () => SetEnemies(_enemies + 1));

        // Map: a selectable list from the catalogue.
        var maps = Section(content, "Map");
        var mapList = new VBoxContainer { Name = "MapList" };
        mapList.AddThemeConstantOverride("separation", 4);
        maps.AddChild(mapList);
        int badIndex = 0;
        foreach (var info in _content.Maps.Maps)
        {
            if (!info.Selectable)
            {
                // A custom file that failed validation: greyed, not selectable, with the first problem as text.
                var bad = new VBoxContainer { Name = $"BadMap_{badIndex}" };
                bad.AddThemeConstantOverride("separation", 2);
                var grey = new Button
                {
                    Name = $"BadMapButton_{badIndex}", Text = info.Name + " (Custom)", Disabled = true,
                    CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight),
                };
                var why = new Label
                {
                    Name = $"BadMapProblem_{badIndex}", Text = $"{info.FileName}: {info.Problem}", ThemeTypeVariation = "HintLabel",
                    AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.7f),
                };
                bad.AddChild(grey);
                bad.AddChild(why);
                mapList.AddChild(bad);
                badIndex++;
                continue;
            }
            var b = new Button
            {
                Name = "Map_" + info.Id, Text = info.Custom ? info.Name + " (Custom)" : info.Name, ToggleMode = true, ButtonGroup = _mapGroup,
                CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight), ButtonPressed = info.Id == _mapId,
            };
            string id = info.Id;
            b.Pressed += () => SelectMap(id);
            mapList.AddChild(b);
            _mapButtons[info.Id] = b;
        }
        // Custom cities: where the files go, and the export of the built-in maps to start from (docs/city-files.md).
        maps.AddChild(Hint($"Custom cities: put city files (.json) in {MockData.CustomMapsFolderPath}"));
        var export = new Button { Name = "ExportMapsButton", Text = "Export maps", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        export.Pressed += ExportMaps;
        maps.AddChild(export);

        // Starting gold: a number entry.
        var gold = Section(content, "Starting gold");
        _goldEdit = new LineEdit
        {
            Name = "GoldEdit", Text = _gold.ToString(CultureInfo.InvariantCulture),
            VirtualKeyboardType = LineEdit.VirtualKeyboardTypeEnum.Number,
            CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight),
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SelectAllOnFocus = true,
        };
        _goldEdit.TextChanged += t => TypeGold(t, false);
        _goldEdit.TextSubmitted += t => TypeGold(t, true);
        _goldEdit.FocusExited += () => TypeGold(_goldEdit.Text, true);
        _goldEdit.FocusEntered += () => KeepVisible(_goldEdit);
        gold.AddChild(_goldEdit);

        // Starting recruits.
        var recruits = Section(content, "Starting recruits");
        (_recruitsMinus, _recruitsValue, _recruitsPlus) = Stepper(recruits, "Recruits", () => SetRecruits(_recruits - 1), () => SetRecruits(_recruits + 1));
        recruits.AddChild(Hint("For every guild, yours and each rival's."));

        // Seed.
        var seed = Section(content, "Seed");
        _seedEdit = new LineEdit
        {
            Name = "SeedEdit", PlaceholderText = "Type a seed, or leave blank",
            CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight), SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        _seedEdit.TextChanged += t => TypeSeed(t);
        _seedEdit.FocusEntered += () => KeepVisible(_seedEdit);
        seed.AddChild(_seedEdit);
        _seedLabel = new Label { Name = "SeedLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart };
        seed.AddChild(_seedLabel);
        var reroll = new Button { Name = "RerollButton", Text = "Reroll", CustomMinimumSize = new Vector2(0, StoneTheme.MinTouchHeight) };
        reroll.Pressed += Reroll;
        seed.AddChild(reroll);

        // Validation message, shown only while there is something to say.
        _message = new Label
        {
            Name = "MessageLabel", ThemeTypeVariation = "StatusWarnLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Visible = false,
        };
        _message.AddThemeFontSizeOverride("font_size", 13);
        content.AddChild(_message);
        content.AddChild(new Control { Name = "BottomGap", CustomMinimumSize = new Vector2(0, 8), MouseFilter = MouseFilterEnum.Pass });

        // Pinned bottom bar: Back and Start.
        var bar = new HBoxContainer { Name = "BottomBar" };
        bar.AddThemeConstantOverride("separation", 10);
        var back = new Button { Name = "BackButton", Text = "Back", CustomMinimumSize = new Vector2(0, 56), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        back.AddThemeFontSizeOverride("font_size", 20);
        back.Pressed += OnBack;
        var start = new Button { Name = "StartButton", Text = "Start", CustomMinimumSize = new Vector2(0, 56), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        start.AddThemeFontSizeOverride("font_size", 20);
        start.Pressed += OnStart;
        bar.AddChild(back);
        bar.AddChild(start);
        column.AddChild(bar);

        AddChild(StoneTheme.CreateGrainOverlay());
        _building = false;
        Refresh();
        ApplyInsets();
        GetViewport().SizeChanged += ApplyInsets;
    }

    public override void _ExitTree() => GetViewport().SizeChanged -= ApplyInsets;

    public override void _Process(double delta)
    {
        if (OS.HasFeature("android") || OS.HasFeature("ios")) ApplyInsets();   // the keyboard height changes without a resize
    }

    // ---- Actions (public so tests and the buttons share one path) ----

    /// <summary>Sets the enemy guild count; out of range moves to the nearest legal value and says why.</summary>
    public void SetEnemies(int value)
    {
        int max = NewGameSettings.MaxEnemiesFor(_content, _mapId);
        int min = NewGameSettings.MinEnemyGuilds;
        _enemies = Math.Clamp(value, min, max);
        Say(value > max ? $"Enemy guilds: at most {max} fit this map." : value < min ? $"Enemy guilds: at least {min}." : "");
        EnforcePortraits();
        Refresh();
    }

    /// <summary>Sets the starting recruits (every guild); out of range moves to the nearest legal value and says why.</summary>
    public void SetRecruits(int value)
    {
        _recruits = Math.Clamp(value, NewGameSettings.MinStartingRecruits, NewGameSettings.MaxStartingRecruits);
        Say(value > NewGameSettings.MaxStartingRecruits ? $"Starting recruits: at most {NewGameSettings.MaxStartingRecruits}."
            : value < NewGameSettings.MinStartingRecruits ? $"Starting recruits: at least {NewGameSettings.MinStartingRecruits}." : "");
        EnforcePortraits();
        Refresh();
    }

    /// <summary>Types into the gold box (<paramref name="commit"/>: also rewrites the box with the value in use). Out of range is clamped with a reason.</summary>
    public void TypeGold(string text, bool commit = true)
    {
        if (_building) return;
        string t = text.Replace(",", "").Trim();
        if (t.Length == 0)
        {
            if (commit)
            {
                Say("Starting gold: type a number from 0 to 10,000.");
                _goldEdit.Text = _gold.ToString(CultureInfo.InvariantCulture);
            }
            return;
        }
        bool negative = t.StartsWith('-') && t.Length > 1 && IsDigits(t[1..]);
        if (negative)
        {
            _gold = NewGameSettings.MinStartingGold;
            Say($"Starting gold: at least {NewGameSettings.MinStartingGold:N0}.");
        }
        else if (!IsDigits(t))
        {
            Say("Starting gold: numbers only, from 0 to 10,000.");
            if (commit) _goldEdit.Text = _gold.ToString(CultureInfo.InvariantCulture);
            return;
        }
        else if (!long.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out long v) || v > NewGameSettings.MaxStartingGold)
        {
            _gold = NewGameSettings.MaxStartingGold;
            Say($"Starting gold: at most {NewGameSettings.MaxStartingGold:N0}.");
        }
        else
        {
            _gold = (int)v;
            Say("");
        }
        // While typing, the box is only rewritten when what was typed is not the value in use (out of range).
        if (commit || t != _gold.ToString(CultureInfo.InvariantCulture)) _goldEdit.Text = _gold.ToString(CultureInfo.InvariantCulture);
        Refresh();
    }

    /// <summary>Selects a map from the catalogue (an unknown id is ignored).</summary>
    public void SelectMap(string id)
    {
        if (!_content.Maps.Contains(id)) return;
        _mapId = id;
        _mapButtons[id].ButtonPressed = true;
        SetEnemies(_enemies);   // a map with fewer districts may allow fewer enemies
    }

    /// <summary>
    /// "Export maps": writes the built-in map(s) as city files to <c>exports/&lt;id&gt;.json</c> in the custom maps folder and shows the full
    /// path(s) in the message, so the files can be copied off the device. The exports are not read back as maps.
    /// </summary>
    public void ExportMaps()
    {
        try
        {
            var paths = MockData.ExportBuiltInMaps();
            Say("Exported to " + string.Join(", ", paths));
        }
        catch (Exception e)
        {
            Say("Export failed: " + e.Message);
        }
        KeepVisible(_message);
    }

    /// <summary>Types into the seed box: blank uses the random seed shown, digits are that number, other text is hashed. The number shown updates at once.</summary>
    public void TypeSeed(string text)
    {
        _seedText = text;
        if (_seedEdit.Text != text) _seedEdit.Text = text;
        Refresh();
    }

    /// <summary>Draws a new random seed, clears the typed text so the new seed is the one used, and shows it.</summary>
    public void Reroll()
    {
        int old = _randomSeed;
        do { _randomSeed = NewGameSettings.RandomSeed(); } while (_randomSeed == old);
        _seedText = "";
        _seedEdit.Text = "";
        Refresh();
    }

    void OnBack() => GetTree().ChangeSceneToFile(TitleScreen.Scene);

    /// <summary>Start: the world is generated from these settings and the seed shown (in MissionPlay.Begin of the main scene).</summary>
    void OnStart()
    {
        TypeGold(_goldEdit.Text, true);
        MockData.PendingSettings = Settings;
        GetTree().ChangeSceneToFile(TitleScreen.MainScene);
    }

    // ---- Internals ----

    static bool IsDigits(string t)
    {
        if (t.Length == 0) return false;
        foreach (char c in t)
            if (c < '0' || c > '9') return false;
        return true;
    }

    // Every starting character and candidate needs a portrait: the recruits are lowered when guilds x recruits is too many.
    void EnforcePortraits()
    {
        var c = new NewGameSettings(_enemies, _mapId, _gold, _recruits, 0).Clamped(_content);
        if (c.StartingRecruits < _recruits)
        {
            _recruits = c.StartingRecruits;
            Say($"Starting recruits lowered to {_recruits}: there are only {_content.Pool.PortraitCount} portraits for every guild's characters.");
        }
    }

    void Say(string text)
    {
        if (_building) return;
        _message.Text = text;
        _message.Visible = text.Length > 0;
    }

    void Refresh()
    {
        if (_building) return;
        _enemiesValue.Text = _enemies.ToString(CultureInfo.InvariantCulture);
        _recruitsValue.Text = _recruits.ToString(CultureInfo.InvariantCulture);
        int maxEnemies = NewGameSettings.MaxEnemiesFor(_content, _mapId);
        // The buttons stay pressable at the limit on purpose: pressing says why it stops there.
        _enemiesMinus.Modulate = new Color(1, 1, 1, _enemies <= NewGameSettings.MinEnemyGuilds ? 0.5f : 1f);
        _enemiesPlus.Modulate = new Color(1, 1, 1, _enemies >= maxEnemies ? 0.5f : 1f);
        _recruitsMinus.Modulate = new Color(1, 1, 1, _recruits <= NewGameSettings.MinStartingRecruits ? 0.5f : 1f);
        _recruitsPlus.Modulate = new Color(1, 1, 1, _recruits >= NewGameSettings.MaxStartingRecruits ? 0.5f : 1f);
        _seedLabel.Text = $"Seed that will be used: {SeedInUse}";
    }

    void KeepVisible(Control field) => Callable.From(() => _scroll.EnsureControlVisible(field)).CallDeferred();

    static VBoxContainer Section(VBoxContainer parent, string title)
    {
        var panel = new PanelContainer { Name = title.Replace(' ', '_') + "Section", MouseFilter = MouseFilterEnum.Pass };
        var margin = new MarginContainer();
        foreach (var side in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride("margin_" + side, 8);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        box.AddChild(new Label { Text = title, ThemeTypeVariation = "HeadingLabel" });
        margin.AddChild(box);
        panel.AddChild(margin);
        parent.AddChild(panel);
        return box;
    }

    static Label Hint(string text) => new() { Text = text, ThemeTypeVariation = "HintLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart };

    static (Button, Label, Button) Stepper(VBoxContainer parent, string name, Action minus, Action plus)
    {
        var row = new HBoxContainer { Name = name + "Stepper" };
        row.AddThemeConstantOverride("separation", 8);
        var m = new Button { Name = name + "Minus", Text = "−", CustomMinimumSize = new Vector2(56, StoneTheme.MinTouchHeight) };
        var v = new Label { Name = name + "Value", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        v.AddThemeFontSizeOverride("font_size", 22);
        var p = new Button { Name = name + "Plus", Text = "+", CustomMinimumSize = new Vector2(56, StoneTheme.MinTouchHeight) };
        m.Pressed += minus;
        p.Pressed += plus;
        row.AddChild(m);
        row.AddChild(v);
        row.AddChild(p);
        parent.AddChild(row);
        return (m, v, p);
    }

    /// <summary>Keeps the screen clear of notches, system bars and the on-screen keyboard, so Start stays above the keyboard. No-op on desktop.</summary>
    void ApplyInsets()
    {
        if (_frame == null) return;
        var insets = SafeAreaInsets.None;
        float keyboard = 0;
        if (OS.HasFeature("android") || OS.HasFeature("ios"))
        {
            var screen = DisplayServer.ScreenGetSize();
            var area = DisplayServer.GetDisplaySafeArea();
            var view = GetViewportRect().Size;
            insets = SafeAreaInsets.Compute(screen.X, screen.Y, area.Position.X, area.Position.Y, area.Size.X, area.Size.Y, view.X, view.Y);
            if (screen.Y > 0) keyboard = DisplayServer.VirtualKeyboardGetHeight() * view.Y / screen.Y;
        }
        _frame.AddThemeConstantOverride("margin_left", 12 + Mathf.CeilToInt(insets.Left));
        _frame.AddThemeConstantOverride("margin_top", 12 + Mathf.CeilToInt(insets.Top));
        _frame.AddThemeConstantOverride("margin_right", 12 + Mathf.CeilToInt(insets.Right));
        _frame.AddThemeConstantOverride("margin_bottom", 12 + Mathf.Max(Mathf.CeilToInt(insets.Bottom), Mathf.CeilToInt(keyboard)));
    }
}
