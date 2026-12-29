using AdventurersGuild.Core;
using AdventurersGuild.Map;
using AdventurersGuild.Missions;
using AdventurersGuild.Mock;
using AdventurersGuild.Ui;
using Godot;

namespace AdventurersGuild;

/// <summary>
/// Root of the UI shell: thin status bar on top, switchable content area, bottom tab bar.
/// Values shown in the status bar come from <see cref="MockData"/> (MOCK) until game state exists.
/// </summary>
public partial class Main : Control
{
    Control[] _screens = System.Array.Empty<Control>();
    GameClock _clock = null!;
    Label _dateLabel = null!;

    public override void _Ready()
    {
        Theme = StoneTheme.Build();

        _screens = new[]
        {
            GetNode<Control>("%MapScreen"),
            GetNode<Control>("%GuildScreen"),
            GetNode<Control>("%HiresScreen"),
            GetNode<Control>("%HoldingsScreen"),
        };
        var tabs = new[]
        {
            GetNode<Button>("%MapTab"),
            GetNode<Button>("%GuildTab"),
            GetNode<Button>("%HiresTab"),
            GetNode<Button>("%HoldingsTab"),
        };
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].Toggled += on => { if (on) ShowScreen(index); };
        }
        ShowScreen(0);

        ShowMockStatus();

        // The game clock shares the time controls' speed. This scene is only entered through New Game
        // (title screen), so the clock starts ticking only after New Game. It ticks on every tab.
        _clock = new GameClock(GetNode<TimeControls>("%TimeControls").State);
        _dateLabel = GetNode<Label>("%DateLabel");
        _clock.DayAdvanced += _ => ShowDate();
        ShowDate();

        // New Game: a fresh mission session on this clock (roster restored, runner attached). Finished missions
        // show as result cards over the content area; mission gold rewards show in the status bar.
        MissionPlay.Begin(_clock);
        MissionPlay.Changed += ShowGold;
        GetNode<Control>("%Content").AddChild(new ResultToasts());

        // Grain goes last so it sits over every surface; it ignores input.
        AddChild(StoneTheme.CreateGrainOverlay());

        ApplySafeArea();
        GetViewport().SizeChanged += ApplySafeArea;
    }

    public override void _Process(double delta) => _clock.Tick(delta);

    /// <summary>The date shown top left, for example "20 January 1312".</summary>
    public string DateText => _dateLabel.Text;

    /// <summary>Selects the clock speed from code (Paused 0, Play 1, Double 2); the time buttons follow.</summary>
    public void SetSpeed(int speed) => _clock.Time.Set((TimeSpeed)speed);

    /// <summary>Advances the clock as <c>_Process</c> does, for tests (real seconds, clamped per tick).</summary>
    public void AdvanceClock(double realSeconds) => _clock.Tick(realSeconds);

    void ShowDate() => _dateLabel.Text = _clock.Date.ToString();

    public override void _ExitTree()
    {
        GetViewport().SizeChanged -= ApplySafeArea;
        MissionPlay.Changed -= ShowGold;
    }

    void ShowGold() => GetNode<Label>("%GoldLabel").Text = $"GOLD {MissionPlay.Gold:N0}";

    /// <summary>Shows exactly one of Map, Guild, Hires, Holdings (0..3).</summary>
    public void ShowScreen(int index)
    {
        for (int i = 0; i < _screens.Length; i++)
            _screens[i].Visible = i == index;
    }

    void ShowMockStatus()
    {
        GetNode<Label>("%GoldLabel").Text = $"GOLD {MockData.Gold:N0}";
        GetNode<Label>("%WagesLabel").Text = $"(-{MockData.WagesDue:N0})";

        var pips = GetNode<HBoxContainer>("%Pips");
        for (int i = 0; i < MockData.InfamyPipCount; i++)
        {
            var pip = new Panel
            {
                Name = $"Pip{i}",
                CustomMinimumSize = new Vector2(6, 14),
                MouseFilter = MouseFilterEnum.Ignore,
            };
            pip.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = i < MockData.InfamyPips ? new Color("d9772f") : StoneTheme.StoneDark,
                BorderColor = new Color("0d0b08"),
                BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
            });
            pips.AddChild(pip);
        }
    }

    /// <summary>Keeps the UI clear of notches and system bars on a phone. No-op on desktop.</summary>
    void ApplySafeArea()
    {
        var safe = GetNode<MarginContainer>("%Safe");
        var insets = SafeAreaInsets.None;
        if (OS.HasFeature("android") || OS.HasFeature("ios"))
        {
            var screen = DisplayServer.ScreenGetSize();
            var area = DisplayServer.GetDisplaySafeArea();
            var view = GetViewportRect().Size;
            insets = SafeAreaInsets.Compute(
                screen.X, screen.Y, area.Position.X, area.Position.Y, area.Size.X, area.Size.Y,
                view.X, view.Y);
        }
        safe.AddThemeConstantOverride("margin_left", Mathf.CeilToInt(insets.Left));
        safe.AddThemeConstantOverride("margin_top", Mathf.CeilToInt(insets.Top));
        safe.AddThemeConstantOverride("margin_right", Mathf.CeilToInt(insets.Right));
        safe.AddThemeConstantOverride("margin_bottom", Mathf.CeilToInt(insets.Bottom));
    }
}
