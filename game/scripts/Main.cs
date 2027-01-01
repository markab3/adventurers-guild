using AdventurersGuild.Core;
using AdventurersGuild.Lists;
using AdventurersGuild.Map;
using AdventurersGuild.Missions;
using AdventurersGuild.Mock;
using AdventurersGuild.Title;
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
            GetNode<Control>("%EventsScreen"),
        };
        var tabs = new[]
        {
            GetNode<Button>("%MapTab"),
            GetNode<Button>("%GuildTab"),
            GetNode<Button>("%HiresTab"),
            GetNode<Button>("%HoldingsTab"),
            GetNode<Button>("%EventsTab"),
        };
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].Toggled += on => { if (on) ShowScreen(index); };
        }
        ShowScreen(0);

        // Events: the tab shows a badge with the number of entries not yet seen; a tap on an entry of the Events screen shows the map on that district.
        _eventsTab = GetNode<Button>("%EventsTab");
        _eventsTab.AddChild(MakeBadge());
        MissionPlay.EventAdded += OnEventAdded;
        MissionPlay.SessionBegan += OnSessionBegan;
        GetNode<EventsScreen>("%EventsScreen").DistrictChosen += id => OnNoticeTapped(id, false);
        GetNode<EventToasts>("%EventToasts").Tapped += id => OnNoticeTapped(id, true);

        ShowMockStatus();

        // The game clock shares the time controls' speed. This scene is only entered through New Game
        // (title screen), so the clock starts ticking only after New Game. It ticks on every tab.
        _clock = new GameClock(GetNode<TimeControls>("%TimeControls").State);
        _dateLabel = GetNode<Label>("%DateLabel");
        // A failing day handler must be loud: the Godot output (error with stack) and the DEBUG panel (count and last error); the other handlers still run.
        _clock.HandlerFailed += (date, handler, e) =>
        {
            GD.PrintErr($"ERROR: a day handler ({handler.Method.DeclaringType?.Name}.{handler.Method.Name}) failed on {date}: {e}");
            GD.PushError($"Day handler failed on {date}: {e.GetType().Name}: {e.Message}\n{e.StackTrace}");
        };
        _clock.DayAdvanced += _ => ShowDate();
        ShowDate();

        // New Game: a fresh mission session on this clock (roster restored, runner attached). Finished missions
        // show as result cards over the content area; mission gold rewards show in the status bar.
        MissionPlay.Begin(_clock);
        MissionPlay.Changed += ShowGold;
        ShowGold();   // Begin made a fresh guild after the first ShowGold: a second game must not show the last game's gold

        // Game over: the guild dissolves when its last character is gone (docs/features/victory-and-rivals.md). The clock is
        // paused and locked at once; the popover waits until any month-end or mission result card has been dismissed.
        // ResultToasts (a child, ready before this node) subscribed to MonthPaid first, so its card exists when the handler runs.
        _toasts = GetNode<ResultToasts>("%ResultToasts");
        _guild = MockData.Guild;
        _guild.Dissolved += OnDissolved;
        MissionPlay.GameEnded += OnGameEnded;
        _guild.Changed += ShowInfamy;
        ShowInfamy();
        MissionPlay.MonthPaid += OnMonthPaid;
        _toasts.Cleared += TryShowPopover;

        // Auto pause (owner 2027-01-01): the clock stops while a result, month-end or loss card waits and returns to its speed after the last is dismissed.
        _autoPause = new AutoPause(_clock.Time);
        _toasts.PopupShown += () => { if (_autoPauseOn) _autoPause.PopupShown(); };
        _toasts.PopupDismissed += () => { if (_autoPauseOn) _autoPause.PopupDismissed(); };

        // Grain goes last so it sits over every surface; it ignores input.
        AddChild(StoneTheme.CreateGrainOverlay());

        ApplySafeArea();
        GetViewport().SizeChanged += ApplySafeArea;
    }

    // ---- Events tab badge and map jump ----
    Button _eventsTab = null!;
    PanelContainer _badge = null!;
    Label _badgeText = null!;
    int _unread;

    /// <summary>Events not yet seen: added while another screen was showing, cleared when the Events screen is shown (shown on the tab as a badge).</summary>
    public int UnreadEvents() => _unread;

    /// <summary>The text of the badge on the Events tab ("" when it is hidden).</summary>
    public string EventsBadgeText() => _badge.Visible ? _badgeText.Text : "";

    PanelContainer MakeBadge()
    {
        _badge = new PanelContainer { Name = "EventsBadge", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        _badge.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("d9772f"),
            BorderColor = new Color("0d0b08"),
            BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
            CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8, CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
            ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 0, ContentMarginBottom = 0,
        });
        _badgeText = new Label { Name = "BadgeText", MouseFilter = MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Center };
        _badgeText.AddThemeFontSizeOverride("font_size", 11);
        _badgeText.AddThemeColorOverride("font_color", new Color("1b1308"));
        _badge.AddChild(_badgeText);
        _badge.SetAnchorsPreset(LayoutPreset.TopRight);
        _badge.GrowHorizontal = GrowDirection.Begin;
        _badge.OffsetTop = 2;
        _badge.OffsetRight = -2;
        return _badge;
    }

    void ShowBadge()
    {
        _badge.Visible = _unread > 0;
        _badgeText.Text = _unread > 99 ? "99+" : _unread.ToString();
    }

    void OnEventAdded(EventEntry _)
    {
        if (GetNode<Control>("%EventsScreen").Visible) return;   // already on the screen: read
        _unread++;
        ShowBadge();
    }

    void OnSessionBegan()
    {
        _unread = 0;
        ShowBadge();
    }

    /// <summary>
    /// A tap on a notice, a toast or an Events entry (owner 2027-01-01: "Don't pause for rivals but when you tap a notification about a rival operation it
    /// should pause and select the district"; details chosen, owner may change: docs/features/game-clock.md "Notice tap"). <see cref="NoticeTap"/> decides.
    /// The pause is a manual one, the same as pressing Pause, so no auto pause restores the speed.
    /// </summary>
    void OnNoticeTapped(string districtId, bool fromToast)
    {
        var mapScreen = GetNode<MapScreen>("%MapScreen");
        var d = NoticeTap.Decide(_dissolved, PopoverShowing, districtId, mapScreen.Visible);
        if (!d.Act) return;
        if (fromToast && d.Dismiss) GetNode<EventToasts>("%EventToasts").DismissCurrent();
        if (d.Pause) _clock.Time.Set(TimeSpeed.Paused);
        if (d.ShowMap) GetNode<Button>("%MapTab").ButtonPressed = true;   // shows the map
        if (d.DistrictId != null) mapScreen.ShowDistrict(d.DistrictId);
    }

    AutoPause _autoPause = null!;
    bool _autoPauseOn = true;

    /// <summary>
    /// Switches the auto pause off or on, for the headless scripts only (the player has no such setting). Scripts about other features run the
    /// clock for months with result and month-end cards left undismissed; they switch it off right after the scene is made. Call it before any card shows.
    /// </summary>
    public void SetAutoPause(bool on)
    {
        _autoPauseOn = on;
        if (!on) _autoPause.Reset();
    }

    /// <summary>Popups (result, month-end and loss cards) that hold the clock paused and are not yet dismissed (for tests).</summary>
    public int AutoPausePending() => _autoPause.Pending;

    /// <summary>True while the clock is held paused by a popup, and the player has not chosen a speed since (for tests).</summary>
    public bool AutoPauseHolding() => _autoPause.Holding;

    GuildState _guild = null!;
    ResultToasts _toasts = null!;
    DissolvedPopover? _popover;
    bool _dissolved;

    /// <summary>True while the game-over popover is showing (for tests).</summary>
    public bool PopoverShowing => _popover != null && IsInstanceValid(_popover);

    /// <summary>True once the guild has dissolved (game over), whether or not the popover has appeared yet.</summary>
    public bool GameOver => _dissolved;

    string _popoverText = DissolvedPopover.Message;
    string _popoverName = DissolvedPopover.DissolvedName;

    void OnDissolved()
    {
        // The guild was eliminated through the world (Core WorldState.Eliminate): no characters keeps the owner's sentence, no holdings
        // has its own chosen text and popover.
        if (MissionPlay.World.Player.Elimination == EliminationCause.NoHoldings)
        {
            _popoverText = DissolvedPopover.NoHoldingsMessage;
            _popoverName = DissolvedPopover.NoHoldingsName;
        }
        EndGame();
    }

    /// <summary>The player won (every rival guild fell): the victory popover, same stone panel, chosen text, one OK back to the title.</summary>
    void OnGameEnded(GameOutcome outcome)
    {
        if (outcome != GameOutcome.Won) return;   // a loss arrives through the guild's Dissolved event
        _popoverText = DissolvedPopover.VictoryMessage;
        _popoverName = DissolvedPopover.VictoryName;
        EndGame();
    }

    void EndGame()
    {
        _dissolved = true;
        _clock.Time.Lock();   // forced to Paused; the time buttons no longer change anything
        // Android back does nothing while the game is over (chosen, owner may change). Restored when the scene leaves the tree.
        GetTree().QuitOnGoBack = false;
        // Not shown yet when a month-end card is about to appear (it is queued right after this event): look again next idle.
        Callable.From(TryShowPopover).CallDeferred();
    }

    void OnMonthPaid(MonthEndResult _) => TryShowPopover();

    /// <summary>Shows the popover once the guild is dissolved and no result card is showing or queued.</summary>
    void TryShowPopover()
    {
        if (!_dissolved || PopoverShowing || !_toasts.IsClear) return;
        _popover = new DissolvedPopover { Text = _popoverText, PopoverName = _popoverName };
        _popover.Confirmed += () => GetTree().ChangeSceneToFile(TitleScreen.Scene);   // the title; New Game starts fresh
        AddChild(_popover);   // last child: over the content, the tab bar and the grain
    }

    public override void _Process(double delta)
    {
        // The rivals' planning for a game day is spread over frames (budget in MissionPlay); the clock waits until it is done,
        // so the results are the same as planning inside the clock event.
        MissionPlay.PumpRivals();
        if (MissionPlay.RivalsPending) return;
        _clock.Tick(delta);
    }

    /// <summary>The date shown top left, for example "20 January 1312".</summary>
    public string DateText => _dateLabel.Text;

    /// <summary>Selects the clock speed from code (Paused 0, Play 1, Double 2); the time buttons follow.</summary>
    public void SetSpeed(int speed) => _clock.Time.Set((TimeSpeed)speed);

    /// <summary>Advances the clock as <c>_Process</c> does, for tests (real seconds, clamped per tick).</summary>
    public void AdvanceClock(double realSeconds)
    {
        _clock.Tick(realSeconds);
        MissionPlay.DrainRivals();   // tests do not wait for frames: the day's rival planning is finished before the call returns
    }

    void ShowDate() => _dateLabel.Text = _clock.Date.ToString();

    public override void _ExitTree()
    {
        GetViewport().SizeChanged -= ApplySafeArea;
        MissionPlay.Changed -= ShowGold;
        MissionPlay.EventAdded -= OnEventAdded;
        MissionPlay.SessionBegan -= OnSessionBegan;
        MissionPlay.MonthPaid -= OnMonthPaid;
        _guild.Dissolved -= OnDissolved;
        MissionPlay.GameEnded -= OnGameEnded;
        _guild.Changed -= ShowInfamy;
        if (_dissolved) GetTree().QuitOnGoBack = true;
        MissionPlay.End();
    }

    void ShowGold()
    {
        GetNode<Label>("%GoldLabel").Text = $"GOLD {MissionPlay.Gold:N0}";
        GetNode<Label>("%WagesLabel").Text = $"(-{MockData.Guild.TotalMonthlyWages:N0})";
    }

    /// <summary>Shows exactly one of Map, Guild, Hires, Holdings, Events (0..4). Showing Events marks every event as seen.</summary>
    public void ShowScreen(int index)
    {
        for (int i = 0; i < _screens.Length; i++)
            _screens[i].Visible = i == index;
        if (index == EventsIndex && _unread > 0)
        {
            _unread = 0;
            ShowBadge();
        }
    }

    const int EventsIndex = 4;

    void ShowMockStatus()
    {
        ShowGold();

        var pips = GetNode<HBoxContainer>("%Pips");
        for (int i = 0; i < MockData.InfamyPipCount; i++)
        {
            var pip = new Panel
            {
                Name = $"Pip{i}",
                CustomMinimumSize = new Vector2(4, 14),
                MouseFilter = MouseFilterEnum.Ignore,
            };
            pip.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = StoneTheme.StoneDark,
                BorderColor = new Color("0d0b08"),
                BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
            });
            pips.AddChild(pip);
        }
    }

    /// <summary>Lights as many infamy pips as the live guild's infamy (0 at New Game: none lit).</summary>
    void ShowInfamy()
    {
        int infamy = MockData.Guild.Infamy;
        var pips = GetNode<HBoxContainer>("%Pips");
        for (int i = 0; i < pips.GetChildCount(); i++)
        {
            var pip = (Panel)pips.GetChild(i);
            var box = (StyleBoxFlat)pip.GetThemeStylebox("panel");
            box.BgColor = i < infamy ? new Color("d9772f") : StoneTheme.StoneDark;
            pip.SetMeta("on", i < infamy);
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
